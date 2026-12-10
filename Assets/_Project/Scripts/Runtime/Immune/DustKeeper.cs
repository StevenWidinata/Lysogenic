using System;
using Lysogenic.Audio;
using Lysogenic.Body;
using Lysogenic.Combat;
using Lysogenic.Infection;
using Lysogenic.Movement;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>
    /// The lungs boss (Phase 17, decided 2026-12-10, GDD 6.12): an alveolar macrophage grown huge in its own air sac.
    /// It drifts about the middle of the arena until it notices you, then closes in and attacks in the same three
    /// beats as the neutrophil, only bigger: it <b>warns</b> (a line shows where it'll go), <b>lunges</b> with its mouth
    /// open (caught, you're swallowed and break free as from a macrophage), then <b>stalls</b> with its nucleus glowing.
    /// Only the glowing nucleus can be hurt, once a stall. It has 18 health in three stages of 6; leave the arena or be
    /// popped and it heals to the top of the stage you reached. It never leaves its sac, and once beaten it stays
    /// beaten (the session saves it).
    /// <para>
    /// Phase 17.3 (decided 2026-12-10): each stage adds a move. Stage 2 alternates the lunge with the <b>slam</b> (it
    /// rears back, the wall glows, then it hits the wall and a <see cref="ShockRing"/> runs across the arena, hurting
    /// anyone crawling and shrinking colonies). Stage 3 goes lunge, slam, <b>big breath</b> (on an inhale it pulls
    /// everything in the arena towards its mouth for 3 s, a little slower than you swim; crawlers grip the wall). Every
    /// move ends in a stall. The arena also breathes faster (1.3 and 1.6 times) while you're in it, and mucus blobs
    /// appear on its wall (2, then 4) until it's beaten.
    /// </para>
    /// <para>
    /// Phase 17.4 (decided 2026-12-10): every kit has a job. An arena cell taken or a colony planted while it isn't
    /// hunting you knocks off a ninth (6 times in all). A swarm of 6 copies hitting it within 3 s (a lytic storm) makes
    /// it stop to eat them and stall, once a stage; copies never hurt it. The shape-shifter's New shape makes it lose
    /// track of you until you ram it. Blooming with a colony in its air sac makes it stall, once a stage.
    /// </para>
    /// </summary>
    public sealed class DustKeeper : ImmuneAgent, IFlowSource
    {
        public const string Id = "dust-keeper";

        [Header("Dust keeper")]
        [SerializeField] private float arenaRadius = 18f;
        [SerializeField] private float driftSpeed = 1.2f;
        [SerializeField] private float chaseSpeed = 3.2f;
        [Tooltip("It starts its warning when you're this close, m.")]
        [SerializeField] private float lungeRange = 11f;
        [SerializeField] private float warnTime = 1.2f;
        [SerializeField, Range(0f, 1f)] private float aimShare = 0.6f;
        [SerializeField] private float lungeSpeed = 13f;
        [SerializeField] private float lungeDistance = 13f;
        [Tooltip("Seconds it stalls with its nucleus glowing.")]
        [SerializeField] private float stallTime = 2.4f;
        [SerializeField] private float perfectWindow = 0.35f;
        [Tooltip("Seconds of chasing without seeing you before it gives up.")]
        [SerializeField] private float loseTime = 4f;
        [Header("Stages 2 and 3 (17.3)")]
        [SerializeField] private ShockRing ring;
        [Tooltip("Blobs on its wall, shown as the stages need them (MucusFor). Built inactive.")]
        [SerializeField] private MucusPatch[] mucus = new MucusPatch[0];
        [Tooltip("How far it lurches at the wall when it slams, m.")]
        [SerializeField] private float slamLurch = 3f;

        public const string SlamSource = "the dust keeper's slam";
        /// <summary>Why it stalled without a big move (<see cref="Opened"/>).</summary>
        public const string ByCopies = "copies", ByBloom = "bloom";

        public static DustKeeper Current { get; private set; }
        /// <summary>It moved into a later stage (2 or 3).</summary>
        public static event Action<DustKeeper, int> StageReached;
        /// <summary>You left, or were popped: it healed back to the top of the stage you reached.</summary>
        public static event Action<DustKeeper> Healed;
        /// <summary>A cell taken or colony planted while it wasn't hunting you weakened it: the sneaks so far (17.4).</summary>
        public static event Action<DustKeeper, int> Sneaked;
        /// <summary>Your copies (<see cref="ByCopies"/>) or a bloom (<see cref="ByBloom"/>) made it stall (17.4).</summary>
        public static event Action<DustKeeper, string> Opened;
        /// <summary>New shape: it lost track of you (17.4).</summary>
        public static event Action<DustKeeper> LostYou;

        private Vector3 arenaCentre, aim = Vector3.forward, wanderTo;
        private bool hasArena, nucleusHit;
        private float lunged, unseenFor;
        private int stage = 1;
        private DustKeeperMath.Move move;
        private int attacks;
        private Vector3 slamDir = Vector3.up;
        private float pull;
        private BodyRhythm sped;
        private int sneaks, swarmStallStage, bloomStallStage;
        private bool opened, seenThroughShape;
        private readonly System.Collections.Generic.List<float> copyHits = new();

        protected override int DefaultToughness => DustKeeperMath.Health;
        public override int ExpWorth => DustKeeperMath.RewardExp;
        public override bool SwallowsWhole => true;
        protected override bool OnlyWeakSpotHurts => true;
        protected override float KnockShare => 0.1f;
        protected override float StunShare => 0f;

        /// <summary>The nucleus glows while it stalls, until it's hit once.</summary>
        public override bool WeakSpotOpen => IsRecovering && !nucleusHit && !IsPopped;
        public override Vector3 AttackDirection => aim;
        /// <summary>Only the lunge draws a line (the slam marks the wall, the breath shows on its body).</summary>
        public override float AttackLength => move == DustKeeperMath.Move.Lunge ? lungeDistance : 0f;
        public override float WarnProgress => IsWarning ? Mathf.Clamp01(ModeTime / WarnTime) : 0f;
        public override bool AimLocked => IsWarning && move == DustKeeperMath.Move.Lunge && CombatMath.AimLocked(ModeTime, warnTime, aimShare);
        public override float AimLineWidth => AimLocked ? 0.6f : 0.3f;
        /// <summary>It swells as it draws breath, and while it breathes in.</summary>
        public override float LookSwell => IsBreathing ? 1.14f + 0.04f * Mathf.Sin(Time.time * 12f)
            : IsWarning && move == DustKeeperMath.Move.Breath ? 1f + 0.08f * WarnProgress : 1f;

        private float WarnTime => move switch
        {
            DustKeeperMath.Move.Slam => DustKeeperMath.SlamWarn,
            DustKeeperMath.Move.Breath => DustKeeperMath.BreathWarn,
            _ => warnTime,
        };

        /// <summary>The move it's warning of, making, or (in a stall) just made.</summary>
        public DustKeeperMath.Move CurrentMove => move;
        /// <summary>Its big breath is pulling everything in the arena towards it.</summary>
        public bool IsBreathing => IsStriking && move == DustKeeperMath.Move.Breath && !IsPopped;
        /// <summary>It's slamming the wall (the ring is running).</summary>
        public bool IsSlamming => IsStriking && move == DustKeeperMath.Move.Slam && !IsPopped;
        /// <summary>How fast its breath pulls right now, m/s (0 when it isn't breathing).</summary>
        public float Pull => IsBreathing ? pull : 0f;
        public ShockRing Ring => ring;
        /// <summary>Mucus blobs showing on its wall now.</summary>
        public int MucusShown
        {
            get
            {
                int n = 0;
                foreach (MucusPatch m in mucus) if (m != null && m.gameObject.activeSelf) n++;
                return n;
            }
        }

        public int Stage => stage;
        public bool IsBeaten => IsPopped;
        /// <summary>Sneaks that have weakened it so far (at most <see cref="DustKeeperMath.SneakCap"/>).</summary>
        public int Sneaks => sneaks;
        /// <summary>After you, attacking you, or with you inside it: sneaking doesn't count now.</summary>
        public bool HuntingYou => IsHunting || IsHolding;
        /// <summary>New shape is on and you haven't rammed it since: it has lost track of you.</summary>
        public bool FooledByShape => Disguise.AllFresh && !seenThroughShape;
        public Vector3 ArenaCentre => hasArena ? arenaCentre : transform.position;
        public float ArenaRadius => arenaRadius;
        public float StallTime => stallTime;

        /// <summary>True while <paramref name="at"/> is inside its air sac.</summary>
        public bool InArena(Vector3 at) => (at - ArenaCentre).sqrMagnitude <= arenaRadius * arenaRadius;

        public bool PlayerInArena => ImmuneTarget.Current != null && InArena(ImmuneTarget.Current.transform.position);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetBossStatics()
        {
            Current = null;
            StageReached = null;
            Healed = null;
            Sneaked = null;
            Opened = null;
            LostYou = null;
        }

        public void Configure(string scanName, EncyclopediaEntry notebook, float radius, Vector3 centre, float arena)
        {
            ConfigureBase(scanName, notebook, radius);
            arenaCentre = centre;
            arenaRadius = arena;
            hasArena = true;
        }

        /// <summary>The arena's slam ring and mucus blobs (the builder, and tests).</summary>
        public void ConfigureArena(ShockRing shockRing, MucusPatch[] blobs)
        {
            ring = shockRing;
            mucus = blobs ?? new MucusPatch[0];
        }

        /// <summary>Tests: start the next attack in this stage's order from <paramref name="index"/> (0 = its first).</summary>
        public void SetNextAttack(int index) => attacks = Mathf.Max(0, index);

        /// <summary>Tests and tuning: the attack's timings.</summary>
        public void ConfigureLunge(float range, float warning, float distance, float stall)
        {
            lungeRange = range;
            warnTime = warning;
            lungeDistance = distance;
            stallTime = stall;
        }

        /// <summary>
        /// Knock <paramref name="amount"/> off without a fight (an arena cell taken while it wasn't looking, 17.4).
        /// It never takes it below 1: the last blow has to be landed.
        /// </summary>
        public void Weaken(int amount)
        {
            if (IsPopped || amount <= 0) return;
            SetHealth(Mathf.Max(1, Health - amount));
            UpdateStage();
        }

        protected override void Awake()
        {
            base.Awake();
            // Beaten is beaten: no new one swims in.
            returnTime = float.MaxValue;
        }

        protected override void Start()
        {
            base.Start();
            if (!hasArena) { arenaCentre = transform.position; hasArena = true; }
            wanderTo = arenaCentre;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            Current = this;
            FlowField.Register(this);
            HostCell.Taken += OnCellTaken;
            Colony.Planted += OnColonyPlanted;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (Current == this) Current = null;
            FlowField.Unregister(this);
            HostCell.Taken -= OnCellTaken;
            Colony.Planted -= OnColonyPlanted;
            SpeedBreathing(1f);
            if (ring != null) ring.Stop();
        }

        /// <summary>The big breath: everything in the arena drifts towards its mouth (crawlers grip the wall).</summary>
        public bool TrySample(Vector3 position, out Vector3 flow)
        {
            flow = Vector3.zero;
            if (!IsBreathing || !InArena(position)) return false;
            Vector3 to = transform.position + Forward * bodyRadius * 0.5f - position;
            if (to.sqrMagnitude < 1e-4f) return false;
            flow = to.normalized * pull;
            return true;
        }

        /// <summary>The arena getting harder with each stage (17.3): faster breathing while you're in it, and its mucus.</summary>
        private void LateUpdate()
        {
            bool live = !IsPopped;
            SpeedBreathing(live && PlayerInArena ? DustKeeperMath.BreathSpeed(stage) : 1f);
            int want = live ? DustKeeperMath.MucusFor(stage) : 0;
            for (int i = 0; i < mucus.Length; i++)
            {
                if (mucus[i] == null) continue;
                bool on = i < want;
                if (mucus[i].gameObject.activeSelf != on) mucus[i].gameObject.SetActive(on);
            }
            if (!live && ring != null && (ring.Warning || ring.Running)) ring.Stop();
        }

        private void SpeedBreathing(float multiplier)
        {
            BodyRhythm now = BodyRhythm.Current;
            if (sped != null && (sped != now || multiplier <= 1f))
            {
                sped.ClearModifier(this);
                sped = null;
            }
            if (multiplier > 1f && now != null)
            {
                now.SetModifier(this, 1f, multiplier);
                sped = now;
            }
        }

        public override bool ThreatensPerfectDodge(Vector3 at)
        {
            if (move != DustKeeperMath.Move.Lunge) return false;
            if (IsWarning) return CombatMath.InPerfectWindow(ModeTime, warnTime, perfectWindow) && OnTheLine(at, 3f);
            if (IsStriking) return (at - transform.position).sqrMagnitude < Sq(bodyRadius + 3f) && OnTheLine(at, 2.5f);
            return false;
        }

        private bool OnTheLine(Vector3 at, float slack) =>
            CombatMath.OnLine(transform.position, aim, lungeDistance, bodyRadius, at, slack);

        // ---- A job for every kit (17.4) ----

        private void OnCellTaken(HostCell cell, ReceptorShape spike)
        {
            if (cell != null && InArena(cell.transform.position)) Sneak();
        }

        private void OnColonyPlanted(Colony c)
        {
            if (c != null && InArena(c.transform.position)) Sneak();
        }

        /// <summary>Taken or planted in its sac while it isn't hunting you: it weakens by a ninth, 6 times in all.</summary>
        private void Sneak()
        {
            if (IsPopped || HuntingYou || !DustKeeperMath.CanSneak(sneaks)) return;
            sneaks++;
            Weaken(DustKeeperMath.SneakDamage);
            Sneaked?.Invoke(this, sneaks);
        }

        /// <summary>Copies never hurt it: they distract it, and a swarm of them makes it stop to eat them and stall.</summary>
        public override bool TakeCopyHit(Vector3 from)
        {
            if (IsPopped) return true;
            float now = Time.time;
            copyHits.Add(now);
            copyHits.RemoveAll(t => !DustKeeperMath.InSwarmWindow(t, now));
            if (copyHits.Count >= DustKeeperMath.SwarmHits && swarmStallStage != stage && CanOpen)
            {
                swarmStallStage = stage;
                copyHits.Clear();
                OpenStall(ByCopies);
            }
            return true;
        }

        /// <summary>
        /// The bacterium bloomed at <paramref name="at"/> with <paramref name="range"/> reach: a colony of its in this
        /// sac and in reach bursts spores at it, and it stalls, once a stage. True if it did.
        /// </summary>
        public bool BloomNear(Vector3 at, float range)
        {
            if (IsPopped || bloomStallStage == stage || !CanOpen) return false;
            bool near = false;
            foreach (Colony c in Colony.All)
            {
                if (c == null || !InArena(c.transform.position)) continue;
                if ((c.transform.position - at).sqrMagnitude <= range * range) { near = true; break; }
            }
            if (!near) return false;
            bloomStallStage = stage;
            OpenStall(ByBloom);
            return true;
        }

        /// <summary>Free to be made to stall: not already stalled, not holding you.</summary>
        private bool CanOpen => State != Mode.Stall && State != Mode.Hold;

        /// <summary>Whatever it was doing, it stops and stalls with its nucleus glowing.</summary>
        private void OpenStall(string why)
        {
            if (ring != null && ring.Warning) ring.Stop();
            nucleusHit = false;
            opened = true;
            SetMode(Mode.Stall);
            PlaceholderSfx.PlayNear(Sfx.Hit, transform.position, 0.8f, 45f);
            Opened?.Invoke(this, why);
        }

        /// <summary>New shape (17.4): it forgets you and stops what it was going to do, until you ram it.</summary>
        private void KeepFooled()
        {
            if (!Disguise.AllFresh) { seenThroughShape = false; return; }
            if (seenThroughShape) return;
            bool wasOnYou = State == Mode.Chase || State == Mode.Windup || State == Mode.Suspicious || State == Mode.Investigate;
            Awareness = 0f;
            if (!wasOnYou) return;
            if (ring != null && ring.Warning) ring.Stop();
            SetMode(Mode.Search);
            LostYou?.Invoke(this);
        }

        protected override void OnRammed()
        {
            if (Disguise.AllFresh && !seenThroughShape)
            {
                // Rammed through New shape: it knows where you are again.
                seenThroughShape = true;
                Awareness = 1f;
                if (State == Mode.Patrol || State == Mode.Search || State == Mode.Suspicious || State == Mode.Investigate || State == Mode.Rest)
                {
                    SetMode(Mode.Chase);
                    unseenFor = 0f;
                }
            }
            if (LastHitWeakSpot)
            {
                // One hit a stall: the nucleus dims and it shrugs you off.
                nucleusHit = true;
                PlaceholderSfx.PlayNear(Sfx.Hit, transform.position, 0.9f, 40f);
            }
            UpdateStage();
        }

        protected override void OnCaughtPlayer() => SetMode(Mode.Rest);

        protected override void Think(float dt)
        {
            UpdateStage();
            KeepFooled();
            if (State == Mode.Hold)
            {
                // You're inside it: the struggle (on the player) decides how it ends.
                Stop(dt);
                ImmuneTarget held = ImmuneTarget.Current;
                if (held == null || held.SwallowedBy != this) SetMode(Mode.Search);
                return;
            }

            ImmuneTarget player = ImmuneTarget.Current;
            bool inArena = player != null && InArena(player.transform.position);
            if (!inArena && State != Mode.Lunge && State != Mode.Stall)
            {
                // You left, or were popped and came back at a resting cell: it heals to the top of your stage and settles.
                int healTo = DustKeeperMath.HealTo(Health);
                if (Health < healTo)
                {
                    SetHealth(healTo);
                    Healed?.Invoke(this);
                }
                if (State != Mode.Patrol) SetMode(Mode.Patrol);
                // A slam it was warning of is called off.
                if (ring != null && ring.Warning) ring.Stop();
                Drift(dt);
                return;
            }

            switch (State)
            {
                case Mode.Windup: Warn(dt); return;
                case Mode.Lunge: Lunge(dt); return;
                case Mode.Stall: Stall(dt); return;
                case Mode.Rest:
                    Stop(dt);
                    if (SeesPlayer) Face(Interest - transform.position, dt);
                    if (ModeTime >= 2f) SetMode(SeesPlayer && Awareness >= 1f ? Mode.Chase : Mode.Search);
                    return;
            }

            if (Awareness >= 1f && SeesPlayer && State != Mode.Chase) { SetMode(Mode.Chase); unseenFor = 0f; }

            switch (State)
            {
                case Mode.Chase:
                    unseenFor = SeesPlayer ? 0f : unseenFor + dt;
                    if (SeesPlayer && player != null && (player.transform.position - transform.position).sqrMagnitude < Sq(lungeRange + bodyRadius))
                    {
                        StartWarning(player.transform.position);
                        break;
                    }
                    MoveToward(Inside(Interest), chaseSpeed, dt, 0.5f);
                    if (TryCatch()) return;
                    if (unseenFor > loseTime)
                    {
                        Awareness = 0.5f;
                        SetMode(Mode.Search);
                    }
                    break;

                case Mode.Search:
                    Stop(dt);
                    Face(Quaternion.Euler(0f, 60f * dt, 0f) * Forward, dt, 20f);
                    TryCatch();
                    if (SeesPlayer && Awareness > 0.15f) SetMode(Mode.Suspicious);
                    else if (ModeTime > 4f) SetMode(Mode.Patrol);
                    break;

                case Mode.Suspicious:
                    Stop(dt);
                    Face(Interest - transform.position, dt, 6f);
                    TryCatch();
                    if (Awareness <= 0f) SetMode(Mode.Patrol);
                    break;

                default:
                    if (SeesPlayer && Awareness > 0.15f) { SetMode(Mode.Suspicious); break; }
                    Drift(dt);
                    TryCatch();
                    break;
            }
        }

        /// <summary>A slow drift about the middle of its sac.</summary>
        private void Drift(float dt)
        {
            MoveToward(wanderTo, driftSpeed, dt, 1.5f);
            if ((wanderTo - transform.position).sqrMagnitude < 4f || ModeTime > 12f)
            {
                wanderTo = ArenaCentre + UnityEngine.Random.insideUnitSphere * (arenaRadius * 0.3f);
                RestartMode();
            }
        }

        /// <summary>A point kept inside the sac, clear of its walls.</summary>
        private Vector3 Inside(Vector3 at)
        {
            Vector3 off = at - ArenaCentre;
            float room = Mathf.Max(0f, arenaRadius - bodyRadius - 1f);
            return ArenaCentre + Vector3.ClampMagnitude(off, room);
        }

        /// <summary>The next move in this stage's order (17.3), and its warning.</summary>
        private void StartWarning(Vector3 at)
        {
            Vector3 to = at - transform.position;
            aim = to.sqrMagnitude > 1e-4f ? to.normalized : Forward;
            move = DustKeeperMath.MoveFor(stage, attacks++);
            opened = false;
            if (move == DustKeeperMath.Move.Slam)
            {
                // It slams the wall nearest it (towards you if it's right in the middle).
                Vector3 off = transform.position - ArenaCentre;
                slamDir = off.sqrMagnitude > 1f ? off.normalized : aim;
                if (ring != null) ring.Warn(slamDir);
            }
            SetMode(Mode.Windup);
            PlaceholderSfx.PlayNear(Sfx.Warn, transform.position, 0.9f, 45f);
        }

        /// <summary>Beat one: it stops and warns. The lunge aims at you, then the line is set.</summary>
        private void Warn(float dt)
        {
            Stop(dt);
            ImmuneTarget player = ImmuneTarget.Current;
            if (move == DustKeeperMath.Move.Slam)
            {
                // Rearing back from the wall it'll hit.
                Face(slamDir, dt, 6f);
                if (ModeTime < DustKeeperMath.SlamWarn) return;
                lunged = 0f;
                if (ring != null) ring.Run(slamDir, SlamSource);
                SetMode(Mode.Lunge);
                PlaceholderSfx.PlayNear(Sfx.Ram, transform.position, 1f, 60f);
                return;
            }

            if ((move == DustKeeperMath.Move.Breath || !AimLocked) && player != null && player.Visibility > 0f)
            {
                Vector3 to = player.transform.position - transform.position;
                if (to.sqrMagnitude > 1e-4f) aim = to.normalized;
            }
            Face(aim, dt, 10f);

            if (move == DustKeeperMath.Move.Breath)
            {
                // Mouth open, then it waits for the lungs to breathe in (not forever: a held breath, a cough).
                if (ModeTime < DustKeeperMath.BreathWarn) return;
                if (!Inhaling() && ModeTime < DustKeeperMath.BreathWarn + DustKeeperMath.BreathWaitMax) return;
                var swim = player != null ? player.GetComponent<SwimController>() : null;
                pull = DustKeeperMath.BreathPull(swim != null ? swim.TopSpeed : 5.5f);
                SetMode(Mode.Lunge);
                PlaceholderSfx.PlayNear(Sfx.Warn, transform.position, 1f, 60f);
                return;
            }

            if (ModeTime < warnTime) return;
            lunged = 0f;
            SetMode(Mode.Lunge);
            PlaceholderSfx.PlayNear(Sfx.Ram, transform.position, 0.9f, 45f);
        }

        private static bool Inhaling()
        {
            BodyRhythm r = BodyRhythm.Current;
            return r == null || r.Still || r.BreathOverridden || r.IsInhaling;
        }

        /// <summary>Beat two: whichever move it warned of.</summary>
        private void Lunge(float dt)
        {
            switch (move)
            {
                case DustKeeperMath.Move.Slam: Slam(dt); return;
                case DustKeeperMath.Move.Breath: Breathe(dt); return;
                default: LungeAlong(dt); return;
            }
        }

        /// <summary>It lurches into the wall; the ring runs across the arena, then it stalls.</summary>
        private void Slam(float dt)
        {
            if (lunged < slamLurch)
            {
                float step = lungeSpeed * dt;
                float moved = SlideBy(slamDir * step);
                lunged = moved < step * 0.3f ? slamLurch : lunged + step;
            }
            else Stop(dt);
            // The ring is the attack: the lurch itself doesn't swallow you.
            if (ModeTime < DustKeeperMath.RingTime) return;
            nucleusHit = false;
            SetMode(Mode.Stall);
        }

        /// <summary>The big breath: it holds still and pulls (see <see cref="TrySample"/>). Reaching its mouth swallows you.</summary>
        private void Breathe(float dt)
        {
            Stop(dt);
            ImmuneTarget player = ImmuneTarget.Current;
            if (player != null && player.Visibility > 0f) Face(player.transform.position - transform.position, dt, 3f);
            if (TryCatch(0.6f)) return;
            if (ModeTime < DustKeeperMath.BreathTime) return;
            nucleusHit = false;
            SetMode(Mode.Stall);
        }

        /// <summary>Mouth open, straight along the line. In its way, you're swallowed.</summary>
        private void LungeAlong(float dt)
        {
            transform.rotation = Quaternion.LookRotation(aim, Vector3.up);
            float step = lungeSpeed * dt;
            float moved = SlideBy(aim * step);
            lunged += step;
            if (TryCatch(0.5f)) return;
            if (lunged >= lungeDistance || moved < step * 0.3f)
            {
                nucleusHit = false;
                SetMode(Mode.Stall);
            }
        }

        /// <summary>Beat three: its nucleus glows. Your chance, once.</summary>
        private void Stall(float dt)
        {
            Stop(dt);
            // After slamming the wall, or being made to stall, it slowly turns back to where it last saw you.
            if (move == DustKeeperMath.Move.Slam || opened) Face(Interest - transform.position, dt, 2f);
            if (ModeTime < stallTime) return;
            opened = false;
            if (SeesPlayer && Awareness >= 1f) { SetMode(Mode.Chase); unseenFor = 0f; }
            else { Awareness = Mathf.Max(Awareness, 0.5f); SetMode(Mode.Search); }
        }

        private void UpdateStage()
        {
            int s = DustKeeperMath.StageFor(Health);
            if (s == stage) return;
            bool later = s > stage;
            stage = s;
            // Each stage starts its order from the top.
            attacks = 0;
            if (later && !IsPopped) StageReached?.Invoke(this, s);
        }
    }
}
