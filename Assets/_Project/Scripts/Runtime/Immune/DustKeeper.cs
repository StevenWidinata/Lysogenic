using System;
using Lysogenic.Audio;
using Lysogenic.Combat;
using Lysogenic.Infection;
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
    /// </summary>
    public sealed class DustKeeper : ImmuneAgent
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

        public static DustKeeper Current { get; private set; }
        /// <summary>It moved into a later stage (2 or 3).</summary>
        public static event Action<DustKeeper, int> StageReached;
        /// <summary>You left, or were popped: it healed back to the top of the stage you reached.</summary>
        public static event Action<DustKeeper> Healed;

        private Vector3 arenaCentre, aim = Vector3.forward, wanderTo;
        private bool hasArena, nucleusHit;
        private float lunged, unseenFor;
        private int stage = 1;

        protected override int DefaultToughness => DustKeeperMath.Health;
        public override int ExpWorth => DustKeeperMath.RewardExp;
        public override bool SwallowsWhole => true;
        protected override bool OnlyWeakSpotHurts => true;
        protected override float KnockShare => 0.1f;
        protected override float StunShare => 0f;

        /// <summary>The nucleus glows while it stalls, until it's hit once.</summary>
        public override bool WeakSpotOpen => IsRecovering && !nucleusHit && !IsPopped;
        public override Vector3 AttackDirection => aim;
        public override float AttackLength => lungeDistance;
        public override float WarnProgress => IsWarning ? Mathf.Clamp01(ModeTime / warnTime) : 0f;
        public override bool AimLocked => IsWarning && CombatMath.AimLocked(ModeTime, warnTime, aimShare);
        public override float AimLineWidth => AimLocked ? 0.6f : 0.3f;

        public int Stage => stage;
        public bool IsBeaten => IsPopped;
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
        }

        public void Configure(string scanName, EncyclopediaEntry notebook, float radius, Vector3 centre, float arena)
        {
            ConfigureBase(scanName, notebook, radius);
            arenaCentre = centre;
            arenaRadius = arena;
            hasArena = true;
        }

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
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (Current == this) Current = null;
        }

        public override bool ThreatensPerfectDodge(Vector3 at)
        {
            if (IsWarning) return CombatMath.InPerfectWindow(ModeTime, warnTime, perfectWindow) && OnTheLine(at, 3f);
            if (IsStriking) return (at - transform.position).sqrMagnitude < Sq(bodyRadius + 3f) && OnTheLine(at, 2.5f);
            return false;
        }

        private bool OnTheLine(Vector3 at, float slack) =>
            CombatMath.OnLine(transform.position, aim, lungeDistance, bodyRadius, at, slack);

        protected override void OnRammed()
        {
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

        private void StartWarning(Vector3 at)
        {
            Vector3 to = at - transform.position;
            aim = to.sqrMagnitude > 1e-4f ? to.normalized : Forward;
            SetMode(Mode.Windup);
            PlaceholderSfx.PlayNear(Sfx.Warn, transform.position, 0.9f, 45f);
        }

        /// <summary>Beat one: it stops and aims, then the line is set.</summary>
        private void Warn(float dt)
        {
            Stop(dt);
            ImmuneTarget player = ImmuneTarget.Current;
            if (!AimLocked && player != null && player.Visibility > 0f)
            {
                Vector3 to = player.transform.position - transform.position;
                if (to.sqrMagnitude > 1e-4f) aim = to.normalized;
            }
            Face(aim, dt, 10f);
            if (ModeTime < warnTime) return;
            lunged = 0f;
            SetMode(Mode.Lunge);
            PlaceholderSfx.PlayNear(Sfx.Ram, transform.position, 0.9f, 45f);
        }

        /// <summary>Beat two: mouth open, straight along the line. In its way, you're swallowed.</summary>
        private void Lunge(float dt)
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
            if (ModeTime < stallTime) return;
            if (SeesPlayer && Awareness >= 1f) { SetMode(Mode.Chase); unseenFor = 0f; }
            else { Awareness = Mathf.Max(Awareness, 0.5f); SetMode(Mode.Search); }
        }

        private void UpdateStage()
        {
            int s = DustKeeperMath.StageFor(Health);
            if (s == stage) return;
            bool later = s > stage;
            stage = s;
            if (later && !IsPopped) StageReached?.Invoke(this, s);
        }
    }
}
