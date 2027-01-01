using System;
using System.Collections;
using System.Collections.Generic;
using Lysogenic.Audio;
using Lysogenic.Body;
using Lysogenic.Immune;
using Lysogenic.Progression;
using UnityEngine;

namespace Lysogenic.Infection
{
    /// <summary>
    /// A cell the virus can scan and infect. Its receptor socket sits on the surface and turns slowly; while you
    /// dock it swings back and forth and jolts on every heartbeat.
    ///
    /// Once you're in, the cell starts the interferon alarm. Hide (go quiet) before it fires and the alarm is
    /// cancelled: the cell sleeps with you in it and can be woken later. Burst and it pops into copies of you,
    /// with a louder, wider alarm. Either way the alarm shields healthy neighbours, who pass it one ring further.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class HostCell : MonoBehaviour, IScannable, IRingHolder
    {
        public enum CellState
        {
            Healthy,
            /// <summary>Warned by the alarm: can't be entered until the shield drops.</summary>
            Shielded,
            /// <summary>The player is inside, choosing hide or burst.</summary>
            Occupied,
            /// <summary>Infected and quiet. Can be woken (burst) at any time.</summary>
            Sleeping,
            /// <summary>Burst into copies. Nothing left.</summary>
            Burst,
            /// <summary>Destroyed by a T cell: no copies, no way back in.</summary>
            Cleared,
        }

        private static readonly List<HostCell> All = new();

        /// <summary>A cell burst open and released this many copies.</summary>
        public static event Action<HostCell, int> BurstOpen;
        /// <summary>The virus got into a cell (the player or copies), with this spike.</summary>
        public static event Action<HostCell, ReceptorShape> Taken;
        /// <summary>A cell sent out the interferon alarm (the first cell of a warning, not each one it reaches).</summary>
        public static event Action<HostCell> AlarmRaised;
        /// <summary>An alarm reached a healthy cell: the one that warned it, and the one warned.</summary>
        public static event System.Action<HostCell, HostCell> Warned;

        [SerializeField] private CellType type;
        [Tooltip("A golden jackpot cell (18.2): three rings, a lock that fills only on breaths in, a bonus, and it doesn't count towards taking a zone.")]
        [SerializeField] private bool jackpot;
        [Tooltip("On the surface, forward pointing out of the cell.")]
        [SerializeField] private Transform receptor;
        [SerializeField] private Transform socket;
        [SerializeField] private Transform key;
        [Tooltip("Where the virus is held while docking: beside the socket, so the camera can see both.")]
        [SerializeField] private Transform dockPoint;
        [SerializeField] private Renderer body;
        [SerializeField] private Renderer socketRenderer;
        [SerializeField] private GameObject shield;
        [SerializeField] private Material infectedBody;
        [SerializeField] private Material infectedSocket;
        [SerializeField] private Material burstBody;

        [Header("Drift")]
        [Tooltip("Turns around world up, degrees per second, so the receptor sweeps round. 0 for cells in a wall.")]
        [SerializeField] private float spinSpeed;
        [SerializeField] private float bobHeight;
        [SerializeField] private float bobSpeed = 0.45f;

        [Header("Interferon alarm")]
        [Tooltip("Seconds after you get in before the cell warns its neighbours. Hide before then and it never does.")]
        [SerializeField] private float alarmDelay = 3.5f;
        [SerializeField] private float warnRadius = 12f;
        [SerializeField] private float hopDelay = 1.5f;
        [SerializeField] private int maxHops = 1;
        [SerializeField] private float shieldTime = 18f;

        [Header("Burst")]
        [SerializeField] private int copiesOnBurst = 4;
        [Tooltip("Seconds after a burst before the alarm goes out: the window for copies to race it.")]
        [SerializeField] private float burstAlarmDelay = 2.5f;
        [Tooltip("A burst is louder: its alarm reaches this much further and one ring deeper.")]
        [SerializeField] private float burstRadiusScale = 1.3f;

        private Rigidbody rb;
        private Vector3 home;
        private Quaternion homeRotation;
        private Vector3 bodyScale, shieldScale;
        private float seed, idleAngle, dockBase, dockTime, kick, punch, shock;
        private float shieldUntil, warnAt;
        private Coroutine pendingWarning;
        private BodyRhythm hooked;

        public static IReadOnlyList<HostCell> Cells => All;

        public static int InfectedCount
        {
            get
            {
                int n = 0;
                foreach (HostCell c in All) if (c.IsTaken && !c.IsJackpot) n++;
                return n;
            }
        }

        public CellType Type => type;
        public Zone Zone { get; private set; }
        public CellState State { get; private set; }
        /// <summary>Occupied, sleeping or burst: the virus got this one.</summary>
        public bool IsTaken => State == CellState.Occupied || State == CellState.Sleeping || State == CellState.Burst;
        /// <summary>The spike that opened this cell. T cells hunt cells opened by spikes the body has learned.</summary>
        public ReceptorShape InfectedWith { get; private set; }
        /// <summary>Copies got in, not you: leaving it asleep wasn't your choice (31.3).</summary>
        public bool TakenBySwarm { get; private set; }
        /// <summary>Gone for good: burst or cleared. Not a respawn point, can't be entered.</summary>
        public bool IsGone => State == CellState.Burst || State == CellState.Cleared;
        public bool IsBeingDocked { get; private set; }
        /// <summary>A lung cell: its receptor ring opens on every breath in (18.1).</summary>
        public bool Breathes => Ring != null;
        /// <summary>Its receptor ring, if it has one.</summary>
        public BreathRing Ring
        {
            get
            {
                if (!ringLooked) { ring = GetComponentInChildren<BreathRing>(true); ringLooked = true; }
                return ring;
            }
        }
        /// <summary>Its ring is open wide right now: docking is easier, faster and quieter.</summary>
        public bool IsOpenWide => Breathes && InhaleMath.IsOpen(InhaleMath.CurrentOpenness());
        /// <summary>A stomach cell's receptor above the acid, m (negative under it); endless for any other cell.</summary>
        public float AboveAcid => type != null && type.loosenedByAcid && World.AcidTide.Current != null
            ? receptor.position.y - World.AcidTide.Current.Level : float.PositiveInfinity;
        /// <summary>Covered by the stomach's acid: clamped shut (26.2).</summary>
        public bool IsUnderAcid => AboveAcid < 0f;
        /// <summary>A kidney cell (29.2): it goes by your size as well as your spike.</summary>
        public bool GoesBySize => type != null && type.opensTo != World.Size.Usual;
        /// <summary>The size a kidney cell wants right now.</summary>
        public World.Size WantsSize => TurnedSize ? World.BodySize.After(type.opensTo) : type.opensTo;
        /// <summary>Kidney cells: the docking going on now has got as far as the other size.</summary>
        public bool TurnedSize { get; set; }
        /// <summary>A neuron (30.2): you copy its firing pattern to get in.</summary>
        public bool Fires => type != null && !string.IsNullOrEmpty(type.firing);
        /// <summary>A neuron's lock while you're docked with it, or null.</summary>
        public FiringLock Firing { get; set; }
        /// <summary>When it last fired a spike at you.</summary>
        public float FiredAt { get; set; } = -10f;
        private BreathRing ring;
        private bool ringLooked;

        /// <summary>A golden jackpot cell (18.2): a bonus, not counted towards taking its zone, and only you can get in.</summary>
        public bool IsJackpot => jackpot;
        /// <summary>Jackpot: rings lit by the docking going on now, 0 to 3.</summary>
        public int RingsLit { get; set; }
        /// <summary>Jackpot: 0..1 towards the next ring, this breath in.</summary>
        public float RingProgress { get; set; }

        /// <summary>Its rings show while it's healthy (or shielded).</summary>
        public bool ShowsRings => State == CellState.Healthy || State == CellState.Shielded;

        /// <summary>The builder: make this a jackpot cell.</summary>
        public void MakeJackpot() => jackpot = true;
        public float SocketAngle { get; private set; }
        public float ShieldTimeLeft => State == CellState.Shielded ? Mathf.Max(0f, shieldUntil - Time.time) : 0f;
        /// <summary>Seconds until this cell's alarm goes out, or -1 if none is pending.</summary>
        public float WarningTimeLeft => pendingWarning != null ? Mathf.Max(0f, warnAt - Time.time) : -1f;
        public int CopiesOnBurst => copiesOnBurst + Genome.ExtraCopies;
        public int VirionsNeeded => type != null ? Mathf.Max(1, type.virionsNeeded - Genome.FewerVirions) : 1;
        public Transform Receptor => receptor;
        public Transform DockPoint => dockPoint;
        public Vector3 ExitPoint => receptor.position + receptor.forward * 1.4f;

        public string ScanName => type != null ? type.displayName : name;
        public EncyclopediaEntry Entry => type != null ? type.entry : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            All.Clear();
            BurstOpen = null;
            Taken = null;
            Warned = null;
        }

        public void Configure(CellType cellType, Transform receptorPoint, Transform socketPart, Transform keyPart, Transform dock,
            Renderer bodyRenderer, Renderer socketPartRenderer, GameObject shieldObject, Material infectedBodyMat, Material infectedSocketMat,
            Material burstBodyMat, float spin, float bob)
        {
            type = cellType;
            receptor = receptorPoint;
            socket = socketPart;
            key = keyPart;
            dockPoint = dock;
            body = bodyRenderer;
            socketRenderer = socketPartRenderer;
            shield = shieldObject;
            infectedBody = infectedBodyMat;
            infectedSocket = infectedSocketMat;
            burstBody = burstBodyMat;
            spinSpeed = spin;
            bobHeight = bob;
        }

        /// <summary>The cell whose receptor is nearest <paramref name="position"/>, within <paramref name="reach"/>.</summary>
        public static HostCell Nearest(Vector3 position, float reach)
        {
            HostCell best = null;
            float bestSq = reach * reach;
            foreach (HostCell c in All)
            {
                float sq = (c.receptor.position - position).sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; best = c; }
            }
            return best;
        }

        public static int CountWithReceptor(ReceptorShape shape)
        {
            int n = 0;
            foreach (HostCell c in All) if (c.type != null && c.type.receptor == shape) n++;
            return n;
        }

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            home = transform.position;
            homeRotation = transform.rotation;
            bodyScale = body != null ? body.transform.localScale : Vector3.one;
            shieldScale = shield != null ? shield.transform.localScale : Vector3.one;
            seed = UnityEngine.Random.value * 100f;
            idleAngle = UnityEngine.Random.Range(0f, 360f);
            Zone = GetComponentInParent<Zone>();
            if (type != null) Encyclopedia.Register(type.entry);
            if (key != null) key.gameObject.SetActive(false);
            if (shield != null) shield.SetActive(false);
        }

        private void OnEnable() => All.Add(this);

        private void OnDisable()
        {
            All.Remove(this);
            if (hooked != null) hooked.Beat -= OnBeat;
            hooked = null;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (hooked == null && BodyRhythm.Current != null)
            {
                hooked = BodyRhythm.Current;
                hooked.Beat += OnBeat;
            }

            if (State == CellState.Shielded && Time.time >= shieldUntil)
            {
                State = CellState.Healthy;
                if (shield != null) shield.SetActive(false);
            }

            if (IsBeingDocked)
            {
                dockTime += dt;
                kick *= Mathf.Exp(-3f * dt);
                float a = type.wobbleAmplitude, w = type.wobbleSpeed;
                SocketAngle = dockBase + a * Mathf.Sin(w * dockTime) + 0.5f * a * Mathf.Sin(2.3f * w * dockTime + 1f) + kick;
            }
            else if (!IsTaken)
            {
                idleAngle += 12f * dt;
                SocketAngle = idleAngle;
            }
            if (socket != null) socket.localRotation = Quaternion.Euler(0f, 0f, SocketAngle);

            // Breathe a little with the lungs, bulge when something gets in, and shrivel to a husk after a burst.
            punch = Mathf.MoveTowards(punch, 0f, dt * 3f);
            float breath = BodyRhythm.SampleCurrent(RhythmChannel.BreathFullness, seed % 0.2f);
            float husk = State == CellState.Burst ? 0.55f : State == CellState.Cleared ? 0.4f : 1f;
            if (body != null)
                body.transform.localScale = bodyScale * (husk * (1f + 0.04f * breath) + 0.16f * Mathf.Sin(punch * Mathf.PI));

            // The burst's shock ring: the shield bubble flashes outward once.
            if (shock > 0f && shield != null)
            {
                shock = Mathf.MoveTowards(shock, 0f, dt * 2.5f);
                shield.transform.localScale = shieldScale * Mathf.Lerp(2.4f, 0.8f, shock);
                if (shock <= 0f)
                {
                    shield.SetActive(State == CellState.Shielded);
                    shield.transform.localScale = shieldScale;
                }
            }
        }

        private void FixedUpdate()
        {
            if (spinSpeed == 0f && bobHeight == 0f) return;
            float t = Time.time;
            rb.MovePosition(home + Vector3.up * (bobHeight * Mathf.Sin(t * bobSpeed + seed)));
            rb.MoveRotation(Quaternion.Euler(0f, spinSpeed * t, 0f) * homeRotation);
        }

        private void OnBeat()
        {
            if (IsBeingDocked) kick += (UnityEngine.Random.value < 0.5f ? -1f : 1f) * type.beatKick;
        }

        public void BeginDock()
        {
            IsBeingDocked = true;
            dockTime = 0f;
            kick = 0f;
            dockBase = SocketAngle;
            if (key != null) key.gameObject.SetActive(true);
        }

        public void SetKeyAngle(float degrees)
        {
            if (key != null) key.localRotation = Quaternion.Euler(0f, 0f, degrees);
        }

        public void EndDock()
        {
            IsBeingDocked = false;
            RingsLit = 0;
            RingProgress = 0f;
            TurnedSize = false;
            Firing = null;
            idleAngle = SocketAngle;
            if (key != null) key.gameObject.SetActive(false);
        }

        /// <summary>The player got in. The alarm clock starts: hide or burst before it runs out.</summary>
        public void Infect(ReceptorShape spike = ReceptorShape.Wedge)
        {
            if (IsTaken || State == CellState.Cleared) return;
            InfectedWith = spike;
            TakenBySwarm = false;
            TakeOver(CellState.Occupied);
            Taken?.Invoke(this, spike);
            float delay = alarmDelay * Genome.AlarmDelay;
            warnAt = Time.time + delay;
            pendingWarning = StartCoroutine(Alarm(delay, 0, warnRadius, maxHops, true));
        }

        /// <summary>The player slips out quietly. Before the alarm fires, that cancels it.</summary>
        public void Hide()
        {
            if (State != CellState.Occupied) return;
            CancelWarning();
            State = CellState.Sleeping;
        }

        /// <summary>Copies of the virus got in. They hide straight away: quiet.</summary>
        public bool InfectBySwarm(ReceptorShape spike = ReceptorShape.Wedge)
        {
            // A jackpot only opens to the breathing trick (18.2): copies can't take one.
            if (State != CellState.Healthy || jackpot) return false;
            InfectedWith = spike;
            TakenBySwarm = true;
            TakeOver(CellState.Sleeping);
            Taken?.Invoke(this, spike);
            return true;
        }

        /// <summary>A T cell destroys an infected cell (sleeping, or with you inside). Quiet, and nothing comes out.</summary>
        public bool ClearOut()
        {
            if (State != CellState.Occupied && State != CellState.Sleeping) return false;
            CancelWarning();
            State = CellState.Cleared;
            punch = 1f;
            if (shield != null) shield.SetActive(false);
            if (body != null && burstBody != null) body.sharedMaterial = burstBody;
            if (socketRenderer != null) socketRenderer.enabled = false;
            Sound.PlayNear(Sfx.Reject, transform.position, 0.3f, 25f);
            return true;
        }

        /// <summary>Pop the cell (with the player inside, or a sleeping one woken from outside) into copies. Loud.</summary>
        public bool Burst()
        {
            if (State != CellState.Occupied && State != CellState.Sleeping) return false;
            CancelWarning();
            State = CellState.Burst;
            punch = 1f;
            shock = 1f;
            if (shield != null) shield.SetActive(true);
            if (body != null && burstBody != null) body.sharedMaterial = burstBody;
            if (socketRenderer != null) socketRenderer.enabled = false;
            Sound.PlayNear(Sfx.Burst, transform.position, 0.8f);
            NoiseEvents.Emit(transform.position, (NoiseEvents.Burst.radius * Genome.BurstReach, NoiseEvents.Burst.alert * Genome.BurstAlert));
            BurstOpen?.Invoke(this, CopiesOnBurst);
            StartCoroutine(Alarm(burstAlarmDelay, 0, warnRadius * burstRadiusScale, maxHops + 1, false));
            return true;
        }

        /// <summary>The cell caught you: it shields itself and warns its neighbours straight away.</summary>
        public void Reject()
        {
            RaiseShield();
            NoiseEvents.Emit(transform.position, NoiseEvents.Rejected);
            StartCoroutine(Alarm(0.2f, 0, warnRadius, maxHops, false));
        }

        /// <summary>
        /// Put a loaded cell back the way the save had it, with no sounds, alarms or events. A cell you were inside
        /// comes back sleeping; a shield has worn off.
        /// </summary>
        public void Restore(CellState saved, ReceptorShape spike, bool bySwarm = false)
        {
            CancelWarning();
            InfectedWith = spike;
            TakenBySwarm = bySwarm;
            switch (saved)
            {
                case CellState.Occupied:
                case CellState.Sleeping:
                    TakeOver(CellState.Sleeping);
                    break;
                case CellState.Burst:
                case CellState.Cleared:
                    State = saved;
                    if (shield != null) shield.SetActive(false);
                    if (body != null && burstBody != null) body.sharedMaterial = burstBody;
                    if (socketRenderer != null) socketRenderer.enabled = false;
                    break;
            }
            punch = 0f;
            shock = 0f;
        }

        private void TakeOver(CellState newState)
        {
            State = newState;
            punch = 1f;
            if (shield != null) shield.SetActive(false);
            if (body != null && infectedBody != null) body.sharedMaterial = infectedBody;
            if (socketRenderer != null && infectedSocket != null) socketRenderer.sharedMaterial = infectedSocket;
        }

        private void CancelWarning()
        {
            if (pendingWarning != null) StopCoroutine(pendingWarning);
            pendingWarning = null;
        }

        private void RaiseShield()
        {
            if (IsTaken || State == CellState.Cleared) return;
            State = CellState.Shielded;
            shieldUntil = Time.time + shieldTime;
            if (shield != null) shield.SetActive(true);
        }

        private IEnumerator Alarm(float delay, int hop, float radius, int hops, bool isPendingWarning)
        {
            yield return new WaitForSeconds(delay);
            if (isPendingWarning) pendingWarning = null;
            Sound.PlayNear(Sfx.Alarm, transform.position, hop == 0 ? 0.55f : 0.35f);
            if (hop == 0)
            {
                NoiseEvents.Emit(transform.position, NoiseEvents.CellAlarm);
                AlarmRaised?.Invoke(this);
            }
            float r2 = radius * radius;
            foreach (HostCell other in All)
            {
                if (other == this || other.IsTaken || other.State == CellState.Cleared) continue;
                if ((other.transform.position - transform.position).sqrMagnitude > r2) continue;
                bool wasHealthy = other.State == CellState.Healthy;
                if (wasHealthy) Warned?.Invoke(this, other);
                other.RaiseShield();
                if (wasHealthy && hop < hops) other.StartCoroutine(other.Alarm(hopDelay, hop + 1, warnRadius, hops, false));
            }
        }
    }
}
