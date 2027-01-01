using System.Collections.Generic;
using Lysogenic.Audio;
using Lysogenic.Cameras;
using Lysogenic.Movement;
using Lysogenic.Progression;
using Lysogenic.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lysogenic.Infection
{
    /// <summary>
    /// The receptor lock, and the choice once you're in. Near a scanned cell whose receptor matches your spike,
    /// press Dock: you're held beside the socket and turn your spike (A/D) to fit it while it swings and jolts on
    /// the heartbeat. Fit long enough and you slip inside; take too long and the cell throws you off.
    ///
    /// Inside: Dock hides (slip out quietly, the cell sleeps, the alarm is cancelled if it hasn't fired yet),
    /// Burst pops the cell into copies of you (loud). Outside: Burst on a sleeping cell wakes it; hold Burst to
    /// wake every sleeping cell in the zone. Cells that need several virions need copies following you.
    ///
    /// A heart cell (25.2) opens to the beat instead: line the spike up and press Dock on three heartbeats. There Dock is
    /// the beat's key, so pulling back is what lets go.
    ///
    /// A kidney cell (29.2) goes by your size too: it wants you small or big, and halfway the other. The spike-swap
    /// control changes your size while you're on it.
    ///
    /// A neuron (30.2) fires a short pattern: press Dock in the same pattern, quick gaps and long ones, to get in. As with a
    /// heart cell, pulling back is what lets go.
    ///
    /// Resting cells (checkpoints) dock with the same key but need no fit: you slip straight in, rest (it lights up
    /// and refills your plates), and leave with Dock again.
    ///
    /// Food chests too: hold Dock by one and you latch on, held still, while it drains into you. Let go, get hit or
    /// get swallowed before it's done and you lose the progress; hold on long enough and it's yours.
    /// </summary>
    [RequireComponent(typeof(SwimController))]
    public sealed partial class DockingController : MonoBehaviour
    {
        public enum Phase { None, Docking, Entering, Inside }

        [SerializeField] private ReceptorShape spike = ReceptorShape.Wedge;
        [Tooltip("Spikes you can swap between inside an infected cell, in order.")]
        [SerializeField] private ReceptorShape[] spikes = { ReceptorShape.Wedge, ReceptorShape.Block, ReceptorShape.Star };
        [Tooltip("How close to a receptor you must be to dock, m.")]
        [SerializeField] private float reach = 2.4f;
        [Tooltip("Copies within this distance count toward cells that need several virions, m.")]
        [SerializeField] private float swarmHelpRadius = 8f;
        [Tooltip("Fastest spike turn, degrees per second.")]
        [SerializeField] private float turnSpeed = 170f;
        [SerializeField] private float turnSharpness = 14f;
        [SerializeField] private float entryTime = 0.45f;
        [Tooltip("Hold Burst this long to wake every sleeping cell in the zone.")]
        [SerializeField] private float holdToWakeAll = 0.8f;
        [Tooltip("Seconds to slip into a resting cell.")]
        [SerializeField] private float restEntryTime = 0.35f;
        [Tooltip("Seconds of holding Dock to absorb a food chest.")]
        [SerializeField] private float absorbTime = 2f;
        [SerializeField] private ThirdPersonCamera followCamera;

        private SwimController swimmer;
        private SwarmController swarm;
        private Scanner scanner;
        private InputAction move, burst, swap, dockKey;
        private Combat.ShellPlates plates;
        private Combat.SpikeRam ram;
        private Immune.ImmuneTarget target;
        private FoodChest chest;
        private float absorbT, absorbStartedAt;
        private Transform carrier;
        private HostCell cell;
        private DockingMeter meter;
        private JackpotLock jackpot;
        private BeatLock beat;
        private SizeLock size;
        private FiringLock firing;
        private float lastFitAt = -1f, pulledBack;
        private float keyAngle, keyVelocity, entryT;
        private float burstPressedAt = -1f;
        private bool burstUsed;
        private RestingCell resting;
        private float restT;
        private readonly List<HostCell> history = new();
        private readonly List<HostCell> sleeping = new();

        public Phase State { get; private set; }
        public ReceptorShape Spike => spike;
        public IReadOnlyList<ReceptorShape> Spikes => spikes;
        /// <summary>You grew a different spike (inside an infected cell).</summary>
        public event System.Action<ReceptorShape> SpikeChanged;
        /// <summary>You slipped inside a cell (a safe moment: the game autosaves).</summary>
        public event System.Action<HostCell> EnteredCell;
        /// <summary>You slipped all the way into a resting cell: it lit up (if it wasn't) and refilled your plates.</summary>
        public event System.Action<RestingCell> EnteredRestingCell;
        /// <summary>The resting cell you're slipping into or resting in, or null.</summary>
        public RestingCell RestingIn => resting;
        public bool IsResting => resting != null;
        /// <summary>All the way inside a resting cell (not still slipping in).</summary>
        public bool IsRestingInside => resting != null && restT >= 1f;
        /// <summary>The nearest resting cell in reach while you're free (when it's nearer than any host cell), for prompts.</summary>
        public RestingCell RestingCandidate { get; private set; }
        /// <summary>The nearest full food chest in reach while you're free (when it's nearer than any cell), for prompts.</summary>
        public FoodChest ChestCandidate { get; private set; }
        /// <summary>The Squatters you're among that have a gene to swap (27.3), when nothing else is in reach.</summary>
        public GutCrowd GeneCandidate { get; private set; }
        /// <summary>The trader near enough to talk to (Phase 36).</summary>
        public Game.Talker TalkCandidate { get; private set; }
        /// <summary>The food chest you're latched onto, or null.</summary>
        public FoodChest Absorbing => chest;
        public bool IsAbsorbing => !ReferenceEquals(chest, null);
        /// <summary>0..1 through absorbing the chest you're latched onto.</summary>
        public float AbsorbProgress => absorbT;
        public float AbsorbTime => absorbTime;
        /// <summary>Tests and dev tools: absorbing carries on as if Dock were held.</summary>
        public bool KeepAbsorbing { get; set; }
        /// <summary>You absorbed a whole food chest.</summary>
        public event System.Action<FoodChest> AbsorbedChest;
        /// <summary>Docking, in a cell, resting or absorbing: not free to ram or dash.</summary>
        public bool IsBusy => State != Phase.None || IsResting || IsAbsorbing || IsInColony || IsPlanting;
        /// <summary>The cell you're docking with or inside.</summary>
        public HostCell Cell => cell;
        /// <summary>The nearest cell in reach while you're free, for prompts.</summary>
        public HostCell Candidate { get; private set; }
        public string Prompt { get; private set; } = "";
        public float Lock => jackpot != null ? jackpot.Progress : beat != null ? beat.Progress : firing != null ? firing.Progress : meter?.Lock ?? 0f;
        /// <summary>Docking with a heart cell (25.2): press Dock on three heartbeats.</summary>
        public bool IsBeatDock => beat != null;
        public int BeatsLit => beat?.Lit ?? 0;
        /// <summary>What the last press on a heart cell did, and when (for the readout); null before the first.</summary>
        public BeatPress? LastBeatPress { get; private set; }
        public float LastBeatPressAt { get; private set; }
        /// <summary>0..1 through pulling back to let go of a heart cell.</summary>
        public float PullBackProgress => beat != null || firing != null ? Mathf.Clamp01(pulledBack / BeatMath.PullBackTime) : 0f;
        /// <summary>Docking with a neuron (30.2): its lock, or null.</summary>
        public FiringLock Firing => firing;
        /// <summary>What the last press on a neuron did, and when; null before the first.</summary>
        public FiringPress? LastFiringPress { get; private set; }
        public float LastFiringPressAt { get; private set; }
        /// <summary>A jackpot never gets suspicious.</summary>
        public float Suspicion => jackpot != null ? 0f : meter?.Suspicion ?? 0f;
        /// <summary>Docking with a jackpot cell (18.2): its lock fills only on breaths in, a ring at a time.</summary>
        public bool IsJackpotDock => jackpot != null;
        public int RingsLit => jackpot?.Lit ?? 0;
        public float RingProgress => jackpot?.RingProgress ?? 0f;
        /// <summary>A breath in just ended without a ring, and the jackpot's rings went out.</summary>
        public bool RingsWentOut => jackpot != null && jackpot.JustReset;
        public bool Fits { get; private set; }
        /// <summary>Docking with a kidney cell (29.2) and the wrong size for it right now.</summary>
        public bool IsWrongSize => size != null && BodySize.Now != size.Wants;
        /// <summary>Docking with a kidney cell: it wants the second size now.</summary>
        public bool SizeTurned => size != null && size.Turned;
        /// <summary>Docking with a lung cell while its receptor ring is open wide (the breath in, 18.1).</summary>
        public bool OpenWide { get; private set; }
        /// <summary>The cell F7 takes you back to: the most recent one you got into that hasn't burst.</summary>
        public HostCell RespawnCell
        {
            get
            {
                for (int i = history.Count - 1; i >= 0; i--)
                    if (history[i] != null && !history[i].IsGone) return history[i];
                return null;
            }
        }
        public bool IsInside => State == Phase.Inside;
        /// <summary>0..1 through slipping into a cell.</summary>
        public float EntryProgress => State == Phase.Entering ? entryT : 0f;
        /// <summary>0..1 through slipping into a resting cell or a colony.</summary>
        public float SlipInProgress => resting != null ? restT : colony != null ? colonyT : 0f;
        /// <summary>How fast you're turning your spike while docking, -1 to 1.</summary>
        public float SpikeTurning => State == Phase.Docking ? Mathf.Clamp(keyVelocity / Mathf.Max(1f, turnSpeed), -1f, 1f) : 0f;
        /// <summary>Which way the body should face while held.</summary>
        public Vector3 Facing { get; private set; } = Vector3.forward;
        /// <summary>A sleeping cell under the reticle, which Burst would wake.</summary>
        public HostCell AimedSleeping { get; private set; }
        /// <summary>Sleeping cells in the zone you're in.</summary>
        public int SleepingInZone => sleeping.Count;
        /// <summary>0..1 while holding Burst to wake them all.</summary>
        public float WakeAllProgress { get; private set; }

        public void Configure(ThirdPersonCamera cam) => followCamera = cam;

        private void Awake()
        {
            swimmer = GetComponent<SwimController>();
            swarm = GetComponent<SwarmController>();
            scanner = GetComponent<Scanner>();
            move = InputSystem.actions.FindAction("Player/Move", true);
            burst = InputSystem.actions.FindAction("Player/Burst", true);
            swap = InputSystem.actions.FindAction("Player/SwapSpike", true);
            dockKey = InputSystem.actions.FindAction("Player/Dock", true);
            plates = GetComponent<Combat.ShellPlates>();
            ram = GetComponent<Combat.SpikeRam>();
            target = GetComponent<Immune.ImmuneTarget>();
            crawler = GetComponent<Movement.CrawlController>();
            carrier = new GameObject("Dock Carrier").transform;
            if (followCamera == null && Camera.main != null) followCamera = Camera.main.GetComponent<ThirdPersonCamera>();
        }

        private void OnDestroy()
        {
            if (carrier != null) Destroy(carrier.gameObject);
        }

        /// <summary>Called by <see cref="SwimController"/> when Dock is pressed. Returns true if docking used the press.</summary>
        public bool HandleDockPress()
        {
            if (IsAbsorbing) return true;
            if (HandleColonyPress(out bool colonyUsed)) return colonyUsed;
            if (resting != null)
            {
                if (restT >= 1f) LeaveRest();
                return true;
            }
            switch (State)
            {
                case Phase.Docking:
                    if (beat != null) PressOnBeat();
                    else if (firing != null) CopySpike();
                    else BackOff();
                    return true;
                case Phase.Entering: return true;
                case Phase.Inside: HideAndLeave(); return true;
            }
            // Inside a macrophage, the only way out is breaking free.
            Immune.ImmuneTarget caught = Immune.ImmuneTarget.Current;
            if (caught != null && caught.gameObject == gameObject && caught.IsSwallowed) return false;
            // The brain's boss is listening for a pattern (30.3): that comes before anything in reach.
            if (Immune.Pruner.Current != null && Immune.Pruner.Current.TakePress()) return true;
            if (TalkCandidate != null) return Game.TalkScreen.Current != null && Game.TalkScreen.Current.Talk(TalkCandidate);
            if (ChestCandidate != null)
            {
                BeginAbsorb(ChestCandidate);
                return true;
            }
            if (RestingCandidate != null)
            {
                BeginRest(RestingCandidate);
                return true;
            }
            if (GeneCandidate != null)
            {
                if (GeneCandidate.Give()) Sound.Play(Sfx.Absorb, 0.7f);
                GeneCandidate = null;
                return true;
            }
            if (PlayerSpecies.BuildsColonies) return PressAsBacterium();
            if (Candidate == null || WhyNot(Candidate) != null) return false;
            Begin(Candidate);
            return true;
        }

        /// <summary>Pop the cell you're inside into copies and swim out with them.</summary>
        public bool BurstAndLeave()
        {
            if (State != Phase.Inside || cell == null) return false;
            HostCell c = cell;
            Leave(c.Receptor.forward * 2.5f);
            c.Burst();
            return true;
        }

        /// <summary>Grow the next spike in the list. Only in a safe room: inside an infected cell, or resting in a resting cell.</summary>
        public bool SwapSpike()
        {
            if (State != Phase.Inside && !IsRestingInside) return false;
            if (!GrowNextSpike()) return false;
            Sound.Play(Sfx.Fit, 0.5f);
            return true;
        }

        /// <summary>
        /// The shape-shifter's Shift: grow the next spike you've grown anywhere, out in the open too (GDD 3.3).
        /// False if you've only grown one spike.
        /// </summary>
        public bool ShiftSpike() => GrowNextSpike();

        /// <summary>The next spike in the list you've grown (Block and Star are mutations), if there is one.</summary>
        private bool GrowNextSpike()
        {
            if (spikes == null || spikes.Length < 2) return false;
            int i = System.Array.IndexOf(spikes, spike);
            ReceptorShape next = spike;
            for (int k = 1; k < spikes.Length; k++)
            {
                ReceptorShape s = spikes[(i + k + spikes.Length) % spikes.Length];
                if (Genome.HasSpike(s)) { next = s; break; }
            }
            if (next == spike) return false;
            spike = next;
            SpikeChanged?.Invoke(spike);
            return true;
        }

        /// <summary>Tests and dev tools: turn the spike straight into line with the socket (call each frame while docking).</summary>
        public void LineUpSpike()
        {
            if (State != Phase.Docking || cell == null) return;
            keyAngle = cell.SocketAngle;
            keyVelocity = 0f;
        }

        /// <summary>Wear a spike straight away (loading a save, a new game).</summary>
        public void SetSpike(ReceptorShape shape)
        {
            if (shape == spike) return;
            spike = shape;
            SpikeChanged?.Invoke(spike);
        }

        /// <summary>Forget where you can respawn (new game), or make a loaded cell the place you come back to.</summary>
        public void SetRespawn(HostCell c)
        {
            history.Clear();
            if (c != null) history.Add(c);
        }

        /// <summary>Wake every sleeping cell in your zone at once. Returns how many burst.</summary>
        public int WakeAll()
        {
            Zone z = Zone.At(transform.position);
            if (z == null) return 0;
            z.Sleeping(sleeping);
            int n = 0;
            foreach (HostCell c in sleeping) if (c.Burst()) n++;
            sleeping.Clear();
            return n;
        }

        /// <summary>Drop out of any docking state at once (teleports). If you were inside, you hide.</summary>
        public void ForceEnd()
        {
            if (IsAbsorbing) StopAbsorbing(Vector3.zero);
            EndColony();
            // (A resting cell unloaded with its zone still needs letting go of.)
            if (!ReferenceEquals(resting, null))
            {
                resting = null;
                swimmer.ReleaseHold(Vector3.zero);
            }
            if (State == Phase.None) return;
            if (State == Phase.Docking && cell != null) cell.EndDock();
            if ((State == Phase.Entering || State == Phase.Inside) && cell != null) cell.Hide();
            State = Phase.None;
            cell = null;
            ClearLocks();
            swimmer.ReleaseHold(Vector3.zero);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (!ReferenceEquals(resting, null) && resting == null) ForceEnd();
            if (resting != null)
            {
                Rest(dt);
                return;
            }
            if (IsAbsorbing)
            {
                Absorb(dt);
                return;
            }
            if (ColonyUpdate(dt)) return;
            if (State == Phase.None)
            {
                Candidate = HostCell.Nearest(transform.position, reach);
                RestingCandidate = RestingCell.Nearest(transform.position, reach, out float restDistance);
                ChestCandidate = FoodChest.Nearest(transform.position, reach, out float chestDistance);
                // Whichever is nearer wins.
                if (RestingCandidate != null && Candidate != null)
                {
                    if (restDistance <= Vector3.Distance(transform.position, Candidate.Receptor.position)) Candidate = null;
                    else RestingCandidate = null;
                }
                if (ChestCandidate != null)
                {
                    float other = Candidate != null ? Vector3.Distance(transform.position, Candidate.Receptor.position)
                        : RestingCandidate != null ? restDistance : float.MaxValue;
                    if (chestDistance <= other) { Candidate = null; RestingCandidate = null; }
                    else ChestCandidate = null;
                }
                Prompt = ChestCandidate != null ? $"Hold {{Dock}}: absorb the {ChestCandidate.DisplayName.ToLowerInvariant()}: {ChestCandidate.Effect}. You can't move while you do."
                    : RestingCandidate != null ? RestPrompt(RestingCandidate)
                    : Candidate == null ? "" : WhyNot(Candidate) ?? $"{{Dock}} dock with the {Candidate.ScanName.ToLowerInvariant()}";
                if (PlayerSpecies.BuildsColonies) BacteriumCandidates();
                FindGene();
                FindTalker();
                WakeInput();
                Keyboard k = Keyboard.current;
                HostCell back = RespawnCell;
                if (k != null && k.f7Key.wasPressedThisFrame && !k.shiftKey.isPressed && back != null) swimmer.Teleport(back.ExitPoint);
                return;
            }
            AimedSleeping = null;
            WakeAllProgress = 0f;
            RestingCandidate = null;
            ChestCandidate = null;
            GeneCandidate = null;
            TalkCandidate = null;
            if (cell == null) { ForceEnd(); return; }
            Candidate = null;
            Prompt = "";

            switch (State)
            {
                case Phase.Docking: Dock(dt); break;
                case Phase.Entering:
                    entryT = Mathf.Min(1f, entryT + dt / entryTime);
                    carrier.position = Vector3.Lerp(cell.DockPoint.position, cell.transform.position, Mathf.SmoothStep(0f, 1f, entryT));
                    if (entryT >= 1f)
                    {
                        State = Phase.Inside;
                        EnteredCell?.Invoke(cell);
                    }
                    break;
                case Phase.Inside:
                    carrier.position = cell.transform.position;
                    // A T cell destroyed the cell around you: you're pushed back out.
                    if (cell.State == HostCell.CellState.Cleared) { Leave(cell.Receptor.forward * 3f); break; }
                    if (swap.WasPressedThisFrame()) SwapSpike();
                    if (burst.WasPressedThisFrame()) BurstAndLeave();
                    break;
            }
        }

        /// <summary>A trader or a neighbour, if they're nearer than anything else Dock would use, and nothing is after you.</summary>
        private void FindTalker()
        {
            TalkCandidate = null;
            Game.Talker t = Game.Talker.Nearest(transform.position, out float far);
            if (t == null) return;
            float other = float.MaxValue;
            if (Candidate != null) other = Vector3.Distance(transform.position, Candidate.Receptor.position);
            if (RestingCandidate != null) other = Mathf.Min(other, Vector3.Distance(transform.position, RestingCandidate.ExitPoint));
            if (ChestCandidate != null) other = Mathf.Min(other, Vector3.Distance(transform.position, ChestCandidate.LatchPoint));
            if (far > other) return;
            foreach (Immune.ImmuneAgent a in Immune.ImmuneAgent.All)
                if (a.CanBeHit && a.IsAfterYou && (a.transform.position - transform.position).sqrMagnitude < 20f * 20f) return;
            Candidate = null;
            RestingCandidate = null;
            ChestCandidate = null;
            GeneCandidate = null;
            TalkCandidate = t;
            Prompt = $"{{Dock}} talk to {t.Name}";
        }

        /// <summary>Among the Squatters with nothing else to use Dock on: swap genes with them (27.3).</summary>
        private void FindGene()
        {
            GeneCandidate = null;
            if (ChestCandidate != null || RestingCandidate != null || ColonyCandidate != null) return;
            // A cell you can already open comes first; one you can't is a reason to swap.
            if (!PlayerSpecies.BuildsColonies && Candidate != null && WhyNot(Candidate) == null) return;
            GutCrowd friends = GutCrowd.At(transform.position, GutCrowd.Side.Squatters);
            if (friends == null || !friends.CanGive) return;
            GeneCandidate = friends;
            Prompt = PlayerSpecies.BuildsColonies ? "{Dock} swap genes with the Squatters: your next colony starts a size bigger"
                : "{Dock} swap genes with the Squatters: the next cell opens for you, whatever its receptor";
        }

        /// <summary>Outside a cell: tap Burst on a sleeping cell to wake it, hold Burst to wake them all.</summary>
        private void WakeInput()
        {
            Zone z = Zone.At(transform.position);
            if (z != null) z.Sleeping(sleeping);
            else sleeping.Clear();
            AimedSleeping = scanner != null && scanner.Target is HostCell aimed && aimed.State == HostCell.CellState.Sleeping ? aimed : null;

            if (burst.WasPressedThisFrame())
            {
                burstPressedAt = Time.time;
                // In the middle of a run of hits it's a finisher (33.3), at once.
                burstUsed = ram != null && ram.BurstCell();
            }
            bool holding = burst.IsPressed() && burstPressedAt >= 0f && !burstUsed && sleeping.Count > 0;
            WakeAllProgress = holding ? Mathf.Clamp01((Time.time - burstPressedAt) / holdToWakeAll) : 0f;
            if (holding && WakeAllProgress >= 1f)
            {
                WakeAll();
                burstUsed = true;
                WakeAllProgress = 0f;
            }
            if (burst.WasReleasedThisFrame())
            {
                if (!burstUsed && AimedSleeping != null) AimedSleeping.Burst();
                burstPressedAt = -1f;
                burstUsed = false;
            }
        }

        private void Dock(float dt)
        {
            // The alarm reached this cell while we were on it: its shield pushes us off.
            if (cell.State != HostCell.CellState.Healthy)
            {
                Vector3 push = cell.Receptor.forward * 3f;
                cell.EndDock();
                End(push);
                Sound.Play(Sfx.Reject, 0.4f);
                return;
            }

            // The acid got here first (26.2): the receptor clamps shut and you float off, upwards. Nobody is warned.
            if (cell.IsUnderAcid)
            {
                Vector3 off = cell.Receptor.forward * 2f + Vector3.up * 3f;
                cell.EndDock();
                End(off);
                Sound.Play(Sfx.Reject, 0.4f);
                return;
            }

            carrier.position = cell.DockPoint.position;
            Facing = -cell.Receptor.forward;
            if (followCamera != null) followCamera.RequestLook(-cell.Receptor.forward);

            // D turns the spike clockwise as you see it.
            float input = move.ReadValue<Vector2>().x;
            keyVelocity = Mathf.Lerp(keyVelocity, input * turnSpeed, 1f - Mathf.Exp(-turnSharpness * dt));
            keyAngle += keyVelocity * dt;
            cell.SetKeyAngle(keyAngle);

            bool wasFitting = Fits;
            // A lung cell's ring open wide on the breath in: easier, faster and quieter.
            OpenWide = cell.IsOpenWide;
            float tolerance = InhaleMath.Tolerance(cell.Type.fitTolerance, OpenWide);
            if (size != null && swap.WasPressedThisFrame() && BodySize.Change()) Sound.Play(BodySize.Heard, 0.5f);
            Fits = Mathf.Abs(ReceptorMath.AngleError(keyAngle, cell.SocketAngle, cell.Type.receptor)) <= tolerance && !IsWrongSize;
            if (Fits && !wasFitting) Sound.Play(Sfx.Fit, 0.35f);
            if (Fits) lastFitAt = Time.time;

            DockOutcome outcome;
            if (jackpot != null)
            {
                outcome = jackpot.Step(dt, OpenWide, Fits);
                cell.RingsLit = jackpot.Lit;
                cell.RingProgress = jackpot.RingProgress;
            }
            else if (beat != null)
            {
                pulledBack = move.ReadValue<Vector2>().y < -0.6f ? pulledBack + dt : 0f;
                if (pulledBack >= BeatMath.PullBackTime) { BackOff(); return; }
                if (Body.BodyRhythm.Current != null) beat.Step(Body.BodyRhythm.Current.HeartPhase);
                cell.RingsLit = beat.Lit;
                // Only the beats open it; time still makes it suspicious.
                outcome = beat.IsOpen ? DockOutcome.Entered : meter.Step(dt, Fits, 0f);
            }
            else if (firing != null)
            {
                pulledBack = move.ReadValue<Vector2>().y < -0.6f ? pulledBack + dt : 0f;
                if (pulledBack >= BeatMath.PullBackTime) { BackOff(); return; }
                if (firing.Step(dt, out bool gaveUp))
                {
                    cell.FiredAt = Time.time;
                    Sound.Play(Sfx.Spike, 0.45f);
                }
                if (gaveUp) Copied(FiringPress.TooLate);
                outcome = firing.IsOpen ? DockOutcome.Entered : meter.Step(dt, Fits, 0f);
            }
            else
            {
                float loose = AcidDockMath.Looseness(cell.AboveAcid);
                outcome = meter.Step(dt, Fits, InhaleMath.LockRate(OpenWide) * AcidDockMath.LockRate(loose),
                    InhaleMath.SuspicionRate(OpenWide) * AcidDockMath.SuspicionRate(loose));
                if (size != null && size.Step(meter.Lock)) cell.TurnedSize = true;
            }
            switch (outcome)
            {
                case DockOutcome.Entered:
                    OpenWide = false;
                    cell.EndDock();
                    // Copies that helped force the way in go in with you.
                    if (swarm != null && cell.VirionsNeeded > 1) swarm.Consume(cell.transform.position, cell.VirionsNeeded - 1);
                    cell.Infect(spike);
                    GutCrowd.UseGene();
                    FoodCoat.Use();
                    history.Remove(cell);
                    history.Add(cell);
                    State = Phase.Entering;
                    entryT = 0f;
                    Sound.Play(Sfx.Enter, 0.7f);
                    break;
                case DockOutcome.Rejected:
                    Vector3 push = cell.Receptor.forward * 4.5f;
                    cell.EndDock();
                    cell.Reject();
                    End(push);
                    Sound.Play(Sfx.Reject, 0.6f);
                    break;
            }
        }

        /// <summary>Dock pressed while docked with a heart cell: did it land on the beat?</summary>
        private void PressOnBeat()
        {
            Body.BodyRhythm body = Body.BodyRhythm.Current;
            if (body == null || cell == null) return;
            bool lined = Fits || Time.time - lastFitAt <= BeatMath.FitGrace;
            BeatPress press = beat.Press(body.HeartPhase, 60f / Mathf.Max(1f, body.HeartRate), lined);
            if (press == BeatPress.Spent) return;
            LastBeatPress = press;
            LastBeatPressAt = Time.time;
            cell.RingsLit = beat.Lit;
            if (press == BeatPress.Hit) Sound.Play(Sfx.Fit, 0.6f);
            else Sound.Play(Sfx.Reject, 0.2f);
        }

        /// <summary>Dock pressed while docked with a neuron: does it copy the pattern so far?</summary>
        private void CopySpike()
        {
            FiringPress press = firing.Press(Fits || Time.time - lastFitAt <= BeatMath.FitGrace);
            Copied(press);
        }

        private void Copied(FiringPress press)
        {
            LastFiringPress = press;
            LastFiringPressAt = Time.time;
            if (press is FiringPress.Right or FiringPress.Open) Sound.Play(Sfx.Spike, 0.6f);
            else if (press != FiringPress.NotYet) Sound.Play(Sfx.Reject, 0.2f);
        }

        private void ClearLocks()
        {
            meter = null;
            jackpot = null;
            beat = null;
            size = null;
            firing = null;
            pulledBack = 0f;
        }

        /// <summary>Null if you can dock with <paramref name="c"/> now, otherwise the reason you can't.</summary>
        private string WhyNot(HostCell c)
        {
            string n = c.ScanName.ToLowerInvariant();
            if (c.State == HostCell.CellState.Burst) return $"This {n} burst. Nothing left in it.";
            if (c.State == HostCell.CellState.Cleared) return $"A T cell cleared this {n} out. Nothing left in it.";
            if (c.State == HostCell.CellState.Sleeping) return $"This {n} is asleep with you inside. {{Burst}} (aimed at it) wakes it.";
            if (!Encyclopedia.IsKnown(c.Entry)) return $"Scan the {n} first: hold {{Scan}} on it.";
            if (!ReceptorMath.Fits(spike, c.Type.receptor) && !GutCrowd.HasGene && !FoodCoat.Opens(c))
                return FoodCoatMath.Wants(c.Type.entry.id) is { } food
                    ? $"Its receptor is a {c.Type.receptor} and your spike is a {spike}, but it takes in {FoodCoatMath.Name(food)}: swim into some and come back dressed as it."
                    : Genome.HasSpike(c.Type.receptor)
                    ? $"Its receptor is a {c.Type.receptor}. Your spike is a {spike}: swap to your {c.Type.receptor} spike in a resting cell or an infected one ({{SwapSpike}})."
                    : $"Its receptor is a {c.Type.receptor}. Your spike is a {spike}: grow a {c.Type.receptor} spike first (a mutation, {{Mutate}} inside an infected cell).";
            if (c.IsUnderAcid) return $"The acid covers this {n}, and it's clamped shut. Wait for the acid to drop.";
            if (c.State == HostCell.CellState.Shielded) return $"Shielded by the alarm for {Mathf.CeilToInt(c.ShieldTimeLeft)} s.";
            int have = 1 + (swarm != null ? swarm.CountFollowingNear(c.transform.position, swarmHelpRadius) : 0);
            if (have < c.VirionsNeeded)
                return $"Needs {c.VirionsNeeded} virions at once. You have {have}: burst a cell for copies, or send them in ({{SwarmSend}}).";
            return null;
        }

        private static string RestPrompt(RestingCell c) => c.IsLit
            ? $"{{Dock}} rest in the {c.DisplayName.ToLowerInvariant()}: refills your plates"
            : $"{{Dock}} rest in the {c.DisplayName.ToLowerInvariant()}: wakes its statue. You come back here if you're popped, and the map can take you here";

        private void BeginRest(RestingCell c)
        {
            resting = c;
            restT = 0f;
            Candidate = null;
            RestingCandidate = null;
            Prompt = "";
            carrier.position = c.Door.position;
            Facing = -c.Door.forward;
            swimmer.HoldAt(carrier);
            Sound.Play(Sfx.Enter, 0.5f);
        }

        /// <summary>Slipping into a resting cell, then resting in it until Dock is pressed again.</summary>
        private void Rest(float dt)
        {
            Candidate = null;
            RestingCandidate = null;
            Prompt = "";
            AimedSleeping = null;
            WakeAllProgress = 0f;
            if (restT < 1f)
            {
                restT = Mathf.Min(1f, restT + dt / restEntryTime);
                carrier.position = Vector3.Lerp(resting.Door.position, resting.transform.position, Mathf.SmoothStep(0f, 1f, restT));
                if (restT >= 1f)
                {
                    resting.Rest();
                    Sound.Play(Sfx.Checkpoint, 0.6f);
                    EnteredRestingCell?.Invoke(resting);
                }
                return;
            }
            carrier.position = resting.transform.position;
            // Always open, so a spike that fits nothing nearby never leaves you stuck.
            if (!PlayerSpecies.BuildsColonies && swap.WasPressedThisFrame()) SwapSpike();
        }

        private void BeginAbsorb(FoodChest c)
        {
            chest = c;
            absorbT = 0f;
            absorbStartedAt = Time.time;
            Candidate = null;
            RestingCandidate = null;
            ChestCandidate = null;
            Prompt = "";
            carrier.position = c.LatchPoint;
            Facing = -c.Mouth.forward;
            swimmer.HoldAt(carrier);
            Sound.Play(Sfx.Fit, 0.4f);
        }

        /// <summary>Latched onto a chest: it drains into you while Dock is held.</summary>
        private void Absorb(float dt)
        {
            Candidate = null;
            RestingCandidate = null;
            ChestCandidate = null;
            Prompt = "";
            AimedSleeping = null;
            WakeAllProgress = 0f;
            FoodChest c = chest;
            // Knocked off: something hit you, swallowed you or moved you, or the chest went away.
            bool held = swimmer.HeldBy == carrier;
            if (c == null || c.IsEmpty || !held
                || (target != null && (target.LastStruckAt >= absorbStartedAt || target.IsSwallowed)))
            {
                StopAbsorbing(Vector3.zero, release: held);
                return;
            }
            if (!KeepAbsorbing && !dockKey.IsPressed())
            {
                StopAbsorbing(c.Mouth.forward * 1.5f);
                return;
            }
            carrier.position = c.LatchPoint;
            absorbT = Mathf.Min(1f, absorbT + dt / Mathf.Max(0.01f, absorbTime));
            c.ShowDrain(absorbT);
            if (absorbT < 1f) return;

            chest = null;
            absorbT = 0f;
            swimmer.ReleaseHold(c.Mouth.forward * 1.5f);
            c.Absorb(plates);
            Sound.Play(Sfx.Chest, 0.6f);
            Sound.Play(Sfx.Absorb, 0.6f);
            AbsorbedChest?.Invoke(c);
        }

        /// <summary>Let go of the chest before it's done: the progress is lost.</summary>
        private void StopAbsorbing(Vector3 push, bool release = true)
        {
            FoodChest c = chest;
            chest = null;
            absorbT = 0f;
            if (c != null) c.ShowDrain(0f);
            if (release) swimmer.ReleaseHold(push);
        }

        private void LeaveRest()
        {
            Vector3 exit = resting.ExitPoint;
            Vector3 push = resting.Door.forward * 1.5f;
            resting = null;
            swimmer.ReleaseHold(push, exit);
        }

        private void Begin(HostCell c)
        {
            cell = c;
            c.BeginDock();
            meter = new DockingMeter(c.Type.lockTime * Genome.LockTime, c.Type.suspicionTime);
            jackpot = c.IsJackpot ? new JackpotLock() : null;
            // The quick-lock mutation makes the beat more forgiving, as there's no lock to fill faster.
            beat = jackpot == null && c.Type.dockOnBeat ? new BeatLock(1f / Mathf.Max(0.1f, Genome.LockTime)) : null;
            size = jackpot == null && c.GoesBySize ? new SizeLock(c.Type.opensTo) : null;
            // The quick-lock mutation makes quick and long easier to tell apart.
            firing = jackpot == null && c.Fires ? new FiringLock(c.Type.firing, 1f / Mathf.Max(0.1f, Genome.LockTime)) : null;
            c.Firing = firing;
            LastFiringPress = null;
            LastBeatPress = null;
            lastFitAt = -1f;
            pulledBack = 0f;
            // Start clearly out of fit, so every dock is a little turn.
            float sym = ReceptorMath.SymmetryAngle(c.Type.receptor);
            keyAngle = c.SocketAngle + (Random.value < 0.5f ? -1f : 1f) * Random.Range(c.Type.fitTolerance + 15f, sym * 0.5f);
            keyVelocity = 0f;
            Fits = false;
            c.SetKeyAngle(keyAngle);
            carrier.position = c.DockPoint.position;
            Facing = -c.Receptor.forward;
            swimmer.HoldAt(carrier);
            State = Phase.Docking;
        }

        private void BackOff()
        {
            Vector3 push = cell.Receptor.forward * 2f;
            cell.EndDock();
            End(push);
        }

        private void HideAndLeave()
        {
            HostCell c = cell;
            Leave(c.Receptor.forward * 1.5f);
            c.Hide();
        }

        private void Leave(Vector3 push)
        {
            Vector3 exit = cell.ExitPoint;
            State = Phase.None;
            cell = null;
            ClearLocks();
            swimmer.ReleaseHold(push, exit);
        }

        private void End(Vector3 push)
        {
            OpenWide = false;
            State = Phase.None;
            cell = null;
            ClearLocks();
            Fits = false;
            swimmer.ReleaseHold(push);
        }
    }
}
