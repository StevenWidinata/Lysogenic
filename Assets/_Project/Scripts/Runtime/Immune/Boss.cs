using System;
using Lysogenic.Audio;
using Lysogenic.Combat;
using Lysogenic.Core;
using Lysogenic.Infection;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>
    /// What every organ's boss shares (the dust keeper's fight from Phase 17, split out in 25.3 for the Pacekeeper): a
    /// giant in its own round arena that it never leaves. It drifts about the middle until it notices you, closes in,
    /// <b>warns</b>, <b>strikes</b>, then <b>stalls</b> with its nucleus glowing. Only the glowing nucleus can be hurt,
    /// once a stall. It has 18 health in three stages of 6; leave the arena or be popped and it heals to the top of the
    /// stage you reached (not on Gentle). Once beaten it stays beaten (the session saves it).
    /// <para>
    /// Every kit has a job (17.4): an arena cell taken or a colony planted while it isn't hunting you knocks off a ninth
    /// (6 times in all); 6 copies hitting it within 3 s make it stop to eat them and stall, once a stage; blooming with
    /// a colony in its arena does the same; New shape makes it lose you until you ram it.
    /// </para>
    /// Each boss brings its own moves: <see cref="PickMove"/>, <see cref="Warn"/> and <see cref="Strike"/>.
    /// </summary>
    public abstract class Boss : ImmuneAgent
    {
        [Header("Boss")]
        [SerializeField] protected float arenaRadius = 18f;
        [SerializeField] protected float driftSpeed = 1.2f;
        [SerializeField] protected float chaseSpeed = 3.2f;
        [Tooltip("It starts its warning when you're this close, m.")]
        [SerializeField] protected float lungeRange = 11f;
        [SerializeField] protected float lungeSpeed = 13f;
        [SerializeField] protected float lungeDistance = 13f;
        [Tooltip("Seconds it stalls with its nucleus glowing.")]
        [SerializeField] protected float stallTime = 2.4f;
        [SerializeField] protected float perfectWindow = 0.35f;
        [Tooltip("Seconds of chasing without seeing you before it gives up.")]
        [SerializeField] protected float loseTime = 4f;

        /// <summary>Why it stalled without a big move (<see cref="Opened"/>).</summary>
        public const string ByCopies = "copies", ByBloom = "bloom";

        public static Boss Current { get; private set; }
        /// <summary>It moved into a later stage (2 or 3).</summary>
        public static event Action<Boss, int> StageReached;
        /// <summary>You left, or were popped: it healed back to the top of the stage you reached.</summary>
        public static event Action<Boss> Healed;
        /// <summary>A cell taken or colony planted while it wasn't hunting you weakened it: the sneaks so far (17.4).</summary>
        public static event Action<Boss, int> Sneaked;
        /// <summary>Your copies (<see cref="ByCopies"/>) or a bloom (<see cref="ByBloom"/>) made it stall (17.4).</summary>
        public static event Action<Boss, string> Opened;
        /// <summary>New shape: it lost track of you (17.4).</summary>
        public static event Action<Boss> LostYou;

        protected Vector3 aim = Vector3.forward;
        private Vector3 arenaCentre, wanderTo;
        private bool hasArena, nucleusHit;
        /// <summary>Metres into its lunge.</summary>
        protected float lunged;
        private float unseenFor;
        private int stage = 1, attacks;
        private int sneaks, swarmStallStage, bloomStallStage;
        private bool opened, seenThroughShape;
        private readonly System.Collections.Generic.List<float> copyHits = new();

        // ---- What each boss says about itself ----

        /// <summary>What the save remembers it by once it's beaten.</summary>
        public abstract string SaveId { get; }
        /// <summary>Its name as a sentence starts: "The dust keeper".</summary>
        public abstract string Title { get; }
        /// <summary>Its name inside a sentence: "the dust keeper".</summary>
        public virtual string Name => char.ToLowerInvariant(Title[0]) + Title.Substring(1);
        public abstract int RewardMaterial { get; }
        public abstract string NotebookPage { get; }
        /// <summary>What beating it opens up, for the note on screen.</summary>
        public virtual string AfterBeaten => "";
        /// <summary>What to do about the move it's warning of or making, or null.</summary>
        public virtual string MoveHint() => null;
        /// <summary>Which of the giant's poses it holds (AgentMotion).</summary>
        public virtual DustKeeperMath.Move Pose => DustKeeperMath.Move.Lunge;

        /// <summary>Choose the <paramref name="index"/>th attack of this stage; the warning starts right after.</summary>
        protected abstract void PickMove(int index);
        /// <summary>Warning of its move, every frame until it strikes.</summary>
        protected abstract void Warn(float dt);
        /// <summary>Making its move, every frame until it stalls.</summary>
        protected abstract void Strike(float dt);
        /// <summary>It lost you mid-warning, or was made to stall: put away anything the warning was showing.</summary>
        protected virtual void CallOff() { }
        /// <summary>After this move it slowly turns back to where it last saw you.</summary>
        protected virtual bool TurnsBackInStall => false;

        protected override int DefaultToughness => DustKeeperMath.Health;
        public override int ExpWorth => DustKeeperMath.RewardExp;
        public override bool SwallowsWhole => true;
        protected override bool OnlyWeakSpotHurts => true;
        protected override float KnockShare => 0.1f;
        protected override float StunShare => 0f;

        /// <summary>The nucleus glows while it stalls, until it's hit once.</summary>
        public override bool WeakSpotOpen => IsRecovering && !nucleusHit && !IsPopped;
        public override Vector3 AttackDirection => aim;
        public override float AimLineWidth => AimLocked ? 0.6f : 0.3f;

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
        /// <summary>Seconds it stalls with its nucleus glowing, at this difficulty.</summary>
        public float StallTime => stallTime * DifficultyMath.Opening(GameSettings.Difficulty);

        /// <summary>True while <paramref name="at"/> is inside its arena.</summary>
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

        /// <summary>Tests: start the next attack in this stage's order from <paramref name="index"/> (0 = its first).</summary>
        public void SetNextAttack(int index) => attacks = Mathf.Max(0, index);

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
            HostCell.Taken += OnCellTaken;
            Colony.Planted += OnColonyPlanted;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (Current == this) Current = null;
            HostCell.Taken -= OnCellTaken;
            Colony.Planted -= OnColonyPlanted;
        }

        protected bool OnTheLine(Vector3 at, float slack) =>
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

        /// <summary>Taken or planted in its arena while it isn't hunting you: it weakens by a ninth, 6 times in all.</summary>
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
        /// arena and in reach bursts spores at it, and it stalls, once a stage. True if it did.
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
            CallOff();
            nucleusHit = false;
            opened = true;
            SetMode(Mode.Stall);
            Sound.PlayNear(Sfx.WeakHit, transform.position, 0.8f, 45f);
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
            CallOff();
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
                Sound.PlayNear(Sfx.WeakHit, transform.position, 0.9f, 40f);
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
                int healTo = DifficultyMath.BossHeals(GameSettings.Difficulty) ? DustKeeperMath.HealTo(Health) : Health;
                if (Health < healTo)
                {
                    SetHealth(healTo);
                    Healed?.Invoke(this);
                }
                if (State != Mode.Patrol) SetMode(Mode.Patrol);
                CallOff();
                Drift(dt);
                return;
            }

            switch (State)
            {
                case Mode.Windup: Warn(dt); return;
                case Mode.Lunge: Strike(dt); return;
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

        /// <summary>A slow drift about the middle of its arena.</summary>
        private void Drift(float dt)
        {
            MoveToward(wanderTo, driftSpeed, dt, 1.5f);
            if ((wanderTo - transform.position).sqrMagnitude < 4f || ModeTime > 12f)
            {
                wanderTo = ArenaCentre + UnityEngine.Random.insideUnitSphere * (arenaRadius * 0.3f);
                RestartMode();
            }
        }

        /// <summary>A point kept inside the arena, clear of its walls.</summary>
        private Vector3 Inside(Vector3 at)
        {
            Vector3 off = at - ArenaCentre;
            float room = Mathf.Max(0f, arenaRadius - bodyRadius - 1f);
            return ArenaCentre + Vector3.ClampMagnitude(off, room);
        }

        /// <summary>It stops, turns its attention to you and warns of its next move.</summary>
        private void StartWarning(Vector3 at)
        {
            if (!AimAt(at)) aim = Forward;
            opened = false;
            PickMove(attacks++);
            SetMode(Mode.Windup);
            Sound.PlayNear(Sfx.Warn, transform.position, 0.9f, 45f);
        }

        protected bool AimAt(Vector3 at)
        {
            Vector3 to = at - transform.position;
            if (to.sqrMagnitude <= 1e-4f) return false;
            aim = to.normalized;
            return true;
        }

        /// <summary>The warning's over: off along the line.</summary>
        protected void StartLunge()
        {
            lunged = 0f;
            SetMode(Mode.Lunge);
            Sound.PlayNear(Sfx.Ram, transform.position, 0.9f, 45f);
        }

        /// <summary>Its move is over: it stalls with its nucleus glowing.</summary>
        protected void StartStall()
        {
            nucleusHit = false;
            SetMode(Mode.Stall);
        }

        /// <summary>Mouth open, straight along the line. In its way, you're swallowed.</summary>
        protected void LungeAlong(float dt)
        {
            transform.rotation = Quaternion.LookRotation(aim, Vector3.up);
            float step = lungeSpeed * DifficultyMath.Speed(GameSettings.Difficulty) * dt;
            float moved = SlideBy(aim * step);
            lunged += step;
            if (TryCatch(0.5f)) return;
            if (lunged >= lungeDistance || moved < step * 0.3f)
            {
                StartStall();
            }
        }

        /// <summary>Beat three: its nucleus glows. Your chance, once.</summary>
        private void Stall(float dt)
        {
            Stop(dt);
            // After some moves, or being made to stall, it slowly turns back to where it last saw you.
            if (TurnsBackInStall || opened) Face(Interest - transform.position, dt, 2f);
            if (ModeTime < StallTime) return;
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
