using System.Collections;
using System.Collections.Generic;
using Lysogenic.Audio;
using Lysogenic.Body;
using UnityEngine;

namespace Lysogenic.Infection
{
    /// <summary>
    /// A cell the virus can scan and infect. Its receptor socket sits on the surface and turns slowly; while you
    /// dock it swings back and forth and jolts on every heartbeat. Once infected it becomes your respawn point,
    /// and a few seconds later it raises the interferon alarm: healthy neighbours put up shields and pass the
    /// warning one ring further out.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class HostCell : MonoBehaviour, IScannable
    {
        public enum CellState { Healthy, Shielded, Infected }

        private static readonly List<HostCell> All = new();

        [SerializeField] private CellType type;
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

        [Header("Drift")]
        [Tooltip("Turns around world up, degrees per second, so the receptor sweeps round. 0 for cells in a wall.")]
        [SerializeField] private float spinSpeed;
        [SerializeField] private float bobHeight;
        [SerializeField] private float bobSpeed = 0.45f;

        [Header("Interferon alarm")]
        [SerializeField] private float alarmDelay = 3.5f;
        [SerializeField] private float warnRadius = 12f;
        [SerializeField] private float hopDelay = 1.5f;
        [SerializeField] private int maxHops = 1;
        [SerializeField] private float shieldTime = 18f;

        private Rigidbody rb;
        private Vector3 home;
        private Quaternion homeRotation;
        private Vector3 bodyScale;
        private float seed, idleAngle, dockBase, dockTime, kick, punch;
        private float shieldUntil;
        private BodyRhythm hooked;

        public static IReadOnlyList<HostCell> Cells => All;
        public static int InfectedCount { get; private set; }

        public CellType Type => type;
        public CellState State { get; private set; }
        public bool IsBeingDocked { get; private set; }
        public float SocketAngle { get; private set; }
        public float ShieldTimeLeft => State == CellState.Shielded ? Mathf.Max(0f, shieldUntil - Time.time) : 0f;
        public Transform Receptor => receptor;
        public Transform DockPoint => dockPoint;
        public Vector3 ExitPoint => receptor.position + receptor.forward * 1.4f;

        public string ScanName => type != null ? type.displayName : name;
        public EncyclopediaEntry Entry => type != null ? type.entry : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            All.Clear();
            InfectedCount = 0;
        }

        public void Configure(CellType cellType, Transform receptorPoint, Transform socketPart, Transform keyPart, Transform dock,
            Renderer bodyRenderer, Renderer socketPartRenderer, GameObject shieldObject, Material infectedBodyMat, Material infectedSocketMat,
            float spin, float bob)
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
            seed = UnityEngine.Random.value * 100f;
            idleAngle = UnityEngine.Random.Range(0f, 360f);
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
            else if (State != CellState.Infected)
            {
                idleAngle += 12f * dt;
                SocketAngle = idleAngle;
            }
            if (socket != null) socket.localRotation = Quaternion.Euler(0f, 0f, SocketAngle);

            // Breathe a little with the lungs, and bulge when something gets in.
            punch = Mathf.MoveTowards(punch, 0f, dt * 3f);
            float breath = BodyRhythm.SampleCurrent(RhythmChannel.BreathFullness, seed % 0.2f);
            if (body != null) body.transform.localScale = bodyScale * (1f + 0.04f * breath + 0.16f * Mathf.Sin(punch * Mathf.PI));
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
            idleAngle = SocketAngle;
            if (key != null) key.gameObject.SetActive(false);
        }

        public void Infect()
        {
            if (State == CellState.Infected) return;
            State = CellState.Infected;
            InfectedCount++;
            punch = 1f;
            if (shield != null) shield.SetActive(false);
            if (body != null && infectedBody != null) body.sharedMaterial = infectedBody;
            if (socketRenderer != null && infectedSocket != null) socketRenderer.sharedMaterial = infectedSocket;
            StartCoroutine(Alarm(alarmDelay, 0));
        }

        /// <summary>The cell caught you: it shields itself and warns its neighbours straight away.</summary>
        public void Reject()
        {
            RaiseShield();
            StartCoroutine(Alarm(0.2f, 0));
        }

        private void RaiseShield()
        {
            if (State == CellState.Infected) return;
            State = CellState.Shielded;
            shieldUntil = Time.time + shieldTime;
            if (shield != null) shield.SetActive(true);
        }

        private IEnumerator Alarm(float delay, int hop)
        {
            yield return new WaitForSeconds(delay);
            PlaceholderSfx.PlayNear(Sfx.Alarm, transform.position, hop == 0 ? 0.55f : 0.35f);
            float r2 = warnRadius * warnRadius;
            foreach (HostCell other in All)
            {
                if (other == this || other.State == CellState.Infected) continue;
                if ((other.transform.position - transform.position).sqrMagnitude > r2) continue;
                bool wasHealthy = other.State == CellState.Healthy;
                other.RaiseShield();
                if (wasHealthy && hop < maxHops) other.StartCoroutine(other.Alarm(hopDelay, hop + 1));
            }
        }
    }
}
