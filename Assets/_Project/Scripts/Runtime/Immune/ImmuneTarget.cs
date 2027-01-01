using System;
using Lysogenic.Body;
using Lysogenic.Audio;
using Lysogenic.Combat;
using Lysogenic.Core;
using Lysogenic.Infection;
using Lysogenic.Movement;
using Lysogenic.Progression;
using Lysogenic.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lysogenic.Immune
{
    /// <summary>
    /// The player as the immune system sees them: how visible they are (crawling on tissue is harder to spot,
    /// inside a cell you're invisible) and what happens when they're caught. A macrophage that swallows you holds you
    /// inside while you mash the ram key (or hold it, with the accessibility setting) to break out, with nearby copies
    /// pushing from outside: get out in time and it's left dizzy, run out of time and it spits you out three plates
    /// lighter. Losing the last plate pops you: back to the last resting cell you lit with every plate, nothing
    /// lost, and the zone calms right down. Also lets the zone's alert speed up the host's heart.
    /// </summary>
    [RequireComponent(typeof(SwimController))]
    [RequireComponent(typeof(ShellPlates))]
    public sealed class ImmuneTarget : MonoBehaviour
    {
        public static ImmuneTarget Current { get; private set; }

        [SerializeField] private float radius = 0.45f;
        [Tooltip("How visible you are while crawling on tissue, compared with swimming in the open.")]
        [SerializeField, Range(0f, 1f)] private float crawlVisibility = 0.5f;
        [Header("Freezing")]
        [Tooltip("How visible you are while frozen, compared with moving: 0.75 is a quarter harder to spot.")]
        [SerializeField, Range(0f, 1f)] private float frozenVisibility = 0.75f;
        [Tooltip("You freeze when you stop this near an immune cell that isn't after you, m (from its edge).")]
        [SerializeField] private float freezeRange = 10f;
        [Tooltip("An immune cell after you within this distance keeps you from freezing, m.")]
        [SerializeField] private float huntedRange = 30f;
        [Tooltip("Seconds of keeping still before you freeze.")]
        [SerializeField] private float freezeDelay = 0.35f;
        [Tooltip("Drifting slower than this through the fluid counts as still, m/s.")]
        [SerializeField] private float stillSpeed = 1.5f;
        [Tooltip("Once frozen, a gust has to push you past this to break it, m/s, so breathing air doesn't flicker it.")]
        [SerializeField] private float gustSpeed = 3.5f;
        [Header("Being caught")]
        [Tooltip("Seconds you can't be caught after coming back.")]
        [SerializeField] private float grace = 2.5f;
        [Tooltip("At full alert the heart beats this much faster.")]
        [SerializeField] private float heartAtFullAlert = 1.7f;
        [SerializeField] private float breathAtFullAlert = 1.5f;
        [Header("Antibodies")]
        [Tooltip("Each antibody stuck to you takes this much off your top speed.")]
        [SerializeField] private float slowPerAntibody = 0.12f;
        [SerializeField] private float slowestSpeed = 0.45f;
        [Tooltip("Each antibody stuck to you makes you this much easier to spot.")]
        [SerializeField] private float visibilityPerAntibody = 0.3f;
        [Tooltip("How much easier you are to spot while stuck in mucus.")]
        [SerializeField] private float mucusVisibility = 1.6f;
        [Header("Swallowed: breaking free")]
        [Tooltip("Fresh presses of the ram key it takes to break out on your own.")]
        [SerializeField] private int pressesToBreakFree = BreakFreeMeter.DefaultPresses;
        [Tooltip("Seconds you have to break out before it spits you out.")]
        [SerializeField] private float struggleTime = BreakFreeMeter.DefaultTimeLimit;
        [Tooltip("Plates lost if you don't break out in time.")]
        [SerializeField] private int failDamage = 3;
        [Tooltip("Copies following you within this distance of the macrophage push from outside, m.")]
        [SerializeField] private float copyHelpRadius = 6f;
        [Tooltip("Seconds the macrophage is dizzy after you break out.")]
        [SerializeField] private float brokeOutStun = 2f;
        [Tooltip("Seconds nothing can catch you after you break out.")]
        [SerializeField] private float brokeOutGrace = 1.5f;
        [Tooltip("How far past its edge you come out, m.")]
        [SerializeField] private float spitDistance = 0.8f;
        [SerializeField] private float spitSpeed = 6f;

        private readonly RaycastHit[] spitHits = new RaycastHit[16];
        private readonly System.Collections.Generic.List<ImmuneAgent> calming = new();

        private SwimController swimmer;
        private DockingController docker;
        private ShellPlates plates;
        private Rigidbody body;
        private Vector3 startPosition;
        private float safeUntil;
        private InputAction ram;
        private ImmuneAgent swallower;
        private BreakFreeMeter struggle;
        private FreezeMeter freeze;

        public float Radius => radius;
        public DockingController Docker => docker;
        public ShellPlates Plates => plates;
        /// <summary>
        /// The shape the body sees on you and learns: the spike you wear, or the bacterium's coat, which never changes
        /// (decided 2026-12-10).
        /// </summary>
        public ReceptorShape ShownShape => PlayerSpecies.BuildsColonies ? ReceptorShape.Coat
            : docker != null ? docker.Spike : ReceptorShape.Wedge;

        // ---- The bacterium's slime shield ----
        private float shieldUntil = -1f;
        private Transform shieldFacing;
        /// <summary>The slime shield is up: hits and swallows from in front of you are stopped.</summary>
        public bool ShieldUp => Time.time < shieldUntil;
        public float ShieldLeft => Mathf.Max(0f, shieldUntil - Time.time);
        /// <summary>Which way the shield faces: where your body faces.</summary>
        public Vector3 ShieldDirection => shieldFacing != null ? shieldFacing.forward : transform.forward;
        public float LastBlockedAt { get; private set; } = -100f;
        /// <summary>The slime shield stopped a hit or a swallow: who from.</summary>
        public event Action<string> Blocked;
        /// <summary>How many antibodies are stuck to you right now.</summary>
        public int Stuck { get; private set; }
        /// <summary>Held in a blob of mucus: easier to spot, and you can't crawl to hide.</summary>
        public bool InMucus { get; set; }
        /// <summary>Everything stuck to you falls off (you swapped spikes, or were caught).</summary>
        public event Action ShedAntibodies;
        public bool IsHidden => docker != null && (docker.State == DockingController.Phase.Inside || docker.State == DockingController.Phase.Entering || docker.IsResting || docker.IsInColony);
        /// <summary>0 hidden, about 0.5 crawling, 1 swimming in the open.</summary>
        /// <summary>Planting on a golden patch (18.3): nothing notices you while you do.</summary>
        public bool Unnoticed { get; set; }
        /// <summary>How visible you are in every zone, compared with usual: less once the gut is yours (27.5).</summary>
        public static float Quiet { get; set; } = 1f;
        public float Visibility => IsHidden || IsSwallowed || Unnoticed || Disguise.WearsFace ? 0f
            : (swimmer.IsCrawling ? crawlVisibility : 1f) * (1f + visibilityPerAntibody * Genome.AntibodyEffect * Stuck)
              * (InMucus ? mucusVisibility : 1f) * (IsFrozen ? frozenVisibility : 1f) * Genome.Visibility
              * (GutCrowd.At(transform.position, GutCrowd.Side.Squatters) != null ? GutCrowdMath.HiddenShare : 1f)
              * (FoodCoat.Worn != null ? FoodCoatMath.SeenShare : 1f) * BodySize.Seen * (swimmer != null ? NerveSignal.SeenOf(swimmer.Riding) : 1f) * Quiet;
        /// <summary>Keeping still near an immune cell that isn't after you: a little harder to spot.</summary>
        public bool IsFrozen => freeze != null && freeze.IsFrozen;
        public bool CanBeCaught => !IsHidden && !IsSwallowed && Time.time >= safeUntil;
        /// <summary>Inside a macrophage, struggling to get out.</summary>
        public bool IsSwallowed => !ReferenceEquals(swallower, null);
        /// <summary>The cell you're inside right now, if any.</summary>
        public ImmuneAgent SwallowedBy => swallower;
        /// <summary>The struggle you're in (or the last one).</summary>
        public BreakFreeMeter Struggle => struggle;
        /// <summary>Copies pushing from outside right now (up to <see cref="BreakFreeMeter.MaxHelpers"/>).</summary>
        public int StruggleHelpers { get; private set; }
        public float LastBrokeFreeAt { get; private set; } = -100f;
        public float LastSpatOutAt { get; private set; } = -100f;
        /// <summary>The ram key, or a dash, went off on the frame you broke out: ignore it.</summary>
        public bool JustBrokeFree => Time.time - LastBrokeFreeAt < 0.2f;
        public string LastCaughtBy { get; private set; }
        public float LastCaughtAt { get; private set; } = -100f;
        public float LastPoppedAt { get; private set; } = -100f;
        /// <summary>How many times you've been popped.</summary>
        public int Pops { get; private set; }

        public string LastStruckBy { get; private set; }
        public float LastStruckAt { get; private set; } = -100f;
        /// <summary>Which way the last hit (or being spat out) sent you, for the body to tumble.</summary>
        public Vector3 LastKnock { get; private set; } = Vector3.back;

        /// <summary>An attack knocked plates off you (not a swallow).</summary>
        public event Action Struck;
        /// <summary>A macrophage swallowed the player: the struggle starts.</summary>
        public event Action Caught;
        /// <summary>The player broke out of the macrophage in time.</summary>
        public event Action BrokeFree;
        /// <summary>The player didn't break out in time and was spat out (or popped).</summary>
        public event Action SpatOut;
        /// <summary>The player was popped and is back at a resting cell.</summary>
        public event Action Respawned;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
            Quiet = 1f;
        }

        private void Awake()
        {
            swimmer = GetComponent<SwimController>();
            docker = GetComponent<DockingController>();
            plates = GetComponent<ShellPlates>();
            // Scenes built before plates existed: grow them now.
            if (plates == null) plates = gameObject.AddComponent<ShellPlates>();
            body = GetComponent<Rigidbody>();
            freeze = new FreezeMeter(freezeDelay);
            ram = InputSystem.actions != null ? InputSystem.actions.FindAction("Player/Ram", false) : null;
            startPosition = transform.position;
            if (docker != null) docker.SpikeChanged += _ => Shed();
            plates.Popped += Respawn;
        }

        /// <summary>Nothing can catch you for the next <paramref name="seconds"/> (a dash, the bounce off a ram).</summary>
        public void SafeFor(float seconds)
        {
            safeUntil = Mathf.Max(safeUntil, Time.time + seconds);
            plates.SafeFor(seconds);
        }

        /// <summary>
        /// Raise the slime shield for <paramref name="seconds"/>, facing the way <paramref name="facing"/> (your body)
        /// faces, or this transform's forward if null.
        /// </summary>
        public void RaiseShield(float seconds, Transform facing)
        {
            shieldFacing = facing;
            shieldUntil = Time.time + Mathf.Max(0f, seconds);
        }

        public void DropShield() => shieldUntil = -1f;
        private bool pumped;

        /// <summary>True (and counted) if the shield is up and the attack comes from in front of you.</summary>
        private bool ShieldStops(Vector3 from, string by)
        {
            if (!ShieldUp || !CombatMath.ShieldBlocks(ShieldDirection, transform.position, from)) return false;
            LastBlockedAt = Time.time;
            Sound.Play(Sfx.Shield, 0.6f);
            if (Genome.ShieldDaze > 0f) DazeAt(from, Genome.ShieldDaze);
            Blocked?.Invoke(by);
            return true;
        }

        /// <summary>Sticky slime: whoever hit the shield from <paramref name="from"/> is stuck to it for a moment.</summary>
        private static void DazeAt(Vector3 from, float seconds)
        {
            foreach (ImmuneAgent a in ImmuneAgent.All)
                if (a != null && (a.transform.position - from).sqrMagnitude < 0.25f) a.Daze(seconds);
        }

        public void Stick() => Stuck++;

        public void Unstick() => Stuck = Mathf.Max(0, Stuck - 1);

        public void Shed()
        {
            if (Stuck == 0) return;
            Stuck = 0;
            ShedAntibodies?.Invoke();
        }

        private void OnEnable()
        {
            Current = this;
            safeUntil = Time.time + grace;
        }

        private void OnDisable()
        {
            if (IsSwallowed) CancelStruggle();
            if (Current == this) Current = null;
            if (BodyRhythm.Current != null) BodyRhythm.Current.ClearModifier(this);
        }

        private void Update()
        {
            if (IsSwallowed) StruggleStep(Time.deltaTime);
            FreezeStep(Time.deltaTime);
            Zone z = Zone.At(transform.position);
            float a = z != null ? z.Alert : 0f;
            if (BodyRhythm.Current != null)
                BodyRhythm.Current.SetModifier(this, Mathf.Lerp(1f, heartAtFullAlert, a), Mathf.Lerp(1f, breathAtFullAlert, a));
            swimmer.SpeedMultiplier = Mathf.Max(slowestSpeed, 1f - slowPerAntibody * Genome.AntibodyEffect * Stuck);
        }

        private void FreezeStep(float dt)
        {
            bool still = IsStill;
            bool calmNear = false, hunted = false;
            if (still)
            {
                Vector3 at = transform.position;
                foreach (ImmuneAgent a in ImmuneAgent.All)
                {
                    if (a == null || !a.CanBeHit) continue;
                    float d = Vector3.Distance(at, a.transform.position) - a.BodyRadius;
                    if (a.IsAfterYou) hunted |= d <= huntedRange;
                    else calmNear |= d <= freezeRange;
                }
            }
            freeze.Step(dt, still, calmNear, hunted);
        }

        /// <summary>Not steering, and not carried along by anything but the fluid.</summary>
        private bool IsStill
        {
            get
            {
                if (IsHidden || IsSwallowed || swimmer.IsHeld || swimmer.Riding != null || swimmer.IsBursting) return false;
                if (swimmer.Intent.sqrMagnitude > 0.01f) return false;
                float most = IsFrozen ? gustSpeed : stillSpeed;
                return swimmer.IsCrawling || (swimmer.Velocity - swimmer.Flow).sqrMagnitude <= most * most;
            }
        }

        /// <summary>
        /// Swallowed whole by <paramref name="by"/> (a macrophage): you're held inside it and the struggle starts.
        /// Antibodies stuck to you are digested off. Returns false if you can't be caught right now.
        /// </summary>
        public bool Swallow(ImmuneAgent by)
        {
            if (by == null || !CanBeCaught) return false;
            if (ShieldStops(by.transform.position, by.ScanName)) return false;
            LastCaughtBy = by.ScanName;
            LastCaughtAt = Time.time;
            Shed();
            swallower = by;
            struggle = new BreakFreeMeter(Mathf.CeilToInt(pressesToBreakFree * Genome.BreakFreeShare), DifficultyMath.BreakFreeTime(struggleTime, GameSettings.Difficulty), BreakFreeMeter.DefaultHoldSeconds * Genome.BreakFreeShare);
            StruggleHelpers = 0;
            swimmer.HoldAt(by.transform);
            Caught?.Invoke();
            return true;
        }

        /// <summary>One press of the ram key while swallowed (also how tests push it along).</summary>
        public void PushOut()
        {
            if (!IsSwallowed) return;
            struggle.Press();
            Resolve();
        }

        private void StruggleStep(float dt)
        {
            // Something else took you (a teleport, the cell popping or unloading): it's over, no harm done.
            if (swallower == null || !swallower.isActiveAndEnabled || swallower.IsPopped || swimmer.HeldBy != swallower.transform)
            {
                CancelStruggle();
                return;
            }
            SwarmController swarm = SwarmController.Current;
            StruggleHelpers = swarm != null
                ? Mathf.Min(BreakFreeMeter.MaxHelpers, swarm.CountFollowingNear(swallower.transform.position, copyHelpRadius))
                : 0;
            bool pressed = ram != null && ram.WasPressedThisFrame();
            bool held = ram != null && ram.IsPressed();
            bool holdMode = GameSettings.HoldToBreakFree;
            struggle.Feed(pressed, held, holdMode, dt, StruggleHelpers);
            if (pressed && !holdMode) Sound.Play(Sfx.Struggle, 0.5f);
            Resolve();
        }

        private void Resolve()
        {
            if (struggle.Free) BreakOut();
            else if (struggle.Lost) Fail();
        }

        /// <summary>Out in time: you burst out the way the camera looks, it reels away dizzy, and you lose nothing.</summary>
        private void BreakOut()
        {
            ImmuneAgent by = swallower;
            swallower = null;
            Vector3 dir = OutwardFrom(by, true);
            LastBrokeFreeAt = Time.time;
            SafeFor(brokeOutGrace);
            by.BrokenOutOf(dir, brokeOutStun);
            swimmer.ReleaseHold(dir * spitSpeed * 1.4f, ClearPoint(by, dir));
            Sound.Play(Sfx.BreakFree, 0.8f);
            BrokeFree?.Invoke();
        }

        /// <summary>Time ran out: it spits you out with <see cref="failDamage"/> plates knocked off, or pops you.</summary>
        private void Fail()
        {
            ImmuneAgent by = swallower;
            swallower = null;
            Vector3 dir = OutwardFrom(by, false);
            by.SpatOut();
            LastSpatOutAt = Time.time;
            LastKnock = dir;
            int popsBefore = Pops;
            plates.TakeHit(DifficultyMath.Plates(failDamage, GameSettings.Difficulty), by.ScanName);
            safeUntil = Time.time + grace;
            SpatOut?.Invoke();
            // Popped: you're already back at a resting cell.
            if (Pops != popsBefore) return;
            swimmer.ReleaseHold(dir * spitSpeed, ClearPoint(by, dir));
        }

        private void CancelStruggle()
        {
            ImmuneAgent by = swallower;
            swallower = null;
            StruggleHelpers = 0;
            if (by != null) by.LostHold();
            // Still pinned to a cell that's gone: let go where you are.
            if (swimmer != null && swimmer.IsHeld && (by == null || swimmer.HeldBy == by.transform)) swimmer.ReleaseHold(Vector3.zero);
            else if (swimmer != null && !swimmer.IsHeld && body != null && body.isKinematic && swimmer.Riding == null) swimmer.ReleaseHold(Vector3.zero);
        }

        /// <summary>Breaking out goes the way the camera looks; being spat out goes the way the cell faces.</summary>
        private Vector3 OutwardFrom(ImmuneAgent by, bool breakingOut)
        {
            Vector3 dir = breakingOut && Camera.main != null ? Camera.main.transform.forward : by.transform.forward;
            if (dir.sqrMagnitude < 1e-4f) dir = Vector3.forward;
            return dir.normalized;
        }

        /// <summary>
        /// Struck by an attack from <paramref name="from"/> (a neutrophil's lunge): knocks off <paramref name="damage"/>
        /// plates and shoves you away at <paramref name="push"/> m/s. Misses while you're hidden, dashing or just hit.
        /// Returns true if it landed.
        /// </summary>
        public bool Strike(int damage, string by, Vector3 from, float push)
        {
            if (!CanBeCaught) return false;
            if (ShieldStops(from, by)) return false;
            int popsBefore = Pops;
            if (!plates.TakeHit(DifficultyMath.Plates(damage, GameSettings.Difficulty), by)) return false;
            LastStruckBy = by;
            LastStruckAt = Time.time;
            safeUntil = Time.time + 0.8f;
            Vector3 away = transform.position - from;
            if (away.sqrMagnitude < 1e-4f) away = -transform.forward;
            LastKnock = away.normalized;
            Struck?.Invoke();
            if (Pops != popsBefore) return true;
            swimmer.Burst(away.normalized * push, 0.15f);
            return true;
        }

        /// <summary>
        /// Burnt by something you're in (the stomach's acid, 26.1): it takes <paramref name="damage"/> plates, wherever you
        /// face and whether or not the shield is up, and doesn't shove you. Returns true if it landed.
        /// </summary>
        public bool Burn(int damage, string by)
        {
            if (!CanBeCaught) return false;
            // Drug pump: every second one is pumped straight back out.
            if (Genome.PumpsPoison && !plates.JustHit && (pumped = !pumped))
            {
                Sound.Play(Sfx.Shield, 0.4f);
                return true;
            }
            if (!plates.TakeHit(DifficultyMath.Plates(damage, GameSettings.Difficulty), by)) return false;
            LastStruckBy = by;
            LastStruckAt = Time.time;
            Struck?.Invoke();
            return true;
        }

        /// <summary>
        /// Popped: back to the last resting cell you lit (else the zone's start), every plate back, nothing else
        /// lost. The zone you were popped in calms down: its alert drops to nothing and its immune cells go back
        /// to their patrols.
        /// </summary>
        public void Respawn()
        {
            Zone died = Zone.At(transform.position);
            RestingCell rest = RestingCell.Last;
            // The bacterium comes back at the last colony it rested in, if it still has one (decided 2026-12-10).
            Colony home = PlayerSpecies.BuildsColonies ? Colony.Last : null;
            Vector3 to = home != null ? home.ExitPoint
                : rest != null ? rest.ExitPoint
                : died != null && died.SpawnPoint != null ? died.SpawnPoint.position
                : startPosition;
            swimmer.Teleport(to);
            plates.RefillAll();
            Shed();
            DropShield();
            safeUntil = Time.time + grace;
            Calm(died);
            Zone arrived = Zone.At(to);
            if (arrived != died) Calm(arrived);
            Pops++;
            LastPoppedAt = Time.time;
            Respawned?.Invoke();
        }

        /// <summary>You just travelled somewhere: a moment before anything can touch you, like after a pop.</summary>
        public void Shelter() => safeUntil = Time.time + grace;

        private void Calm(Zone z)
        {
            if (z == null) return;
            z.CalmBy(0f);
            calming.Clear();
            calming.AddRange(ImmuneAgent.All);
            foreach (ImmuneAgent a in calming)
                if (a != null && (a.Zone == z || (a.Zone == null && z.Contains(a.transform.position)))) a.ReturnToPatrol();
        }

        /// <summary>
        /// Just outside <paramref name="by"/> in <paramref name="dir"/>, stopping short of any wall on the way out.
        /// </summary>
        private Vector3 ClearPoint(ImmuneAgent by, Vector3 dir)
        {
            Vector3 at = by.transform.position;
            float want = by.BodyRadius + radius + spitDistance;
            float d = want;
            int n = Physics.SphereCastNonAlloc(at, radius, dir, spitHits, want, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                RaycastHit h = spitHits[i];
                if (h.distance <= 0f) continue;
                if (body != null && h.rigidbody == body) continue;
                if (h.collider.GetComponentInParent<ImmuneAgent>() != null) continue;
                d = Mathf.Min(d, Mathf.Max(0f, h.distance - 0.05f));
            }
            return at + dir * d;
        }
    }
}
