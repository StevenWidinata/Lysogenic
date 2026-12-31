using Lysogenic.Audio;
using Lysogenic.Combat;
using Lysogenic.Infection;
using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>
    /// The big eater. Slow and steady: it drifts about its patch, goes to look at noise, and swallows whatever
    /// it touches. It's greedy for copies: one nearby pulls it off your trail, and eating takes it a few seconds.
    /// It's slower than you, so it's beaten by keeping your distance, not by speed alone. If it swallows you it
    /// stops and holds you while you struggle: break out and it's left dizzy, fail and it spits you out.
    /// It eats the bacterium's seedling colonies it bumps into, and once the zone is on alert it goes looking for them
    /// (Phase 16.4).
    /// Since Phase 33.2 it fights with a chain: it reaches back and <b>grabs</b> at you (caught, you're swallowed as
    /// above), and if it misses it rears up and <b>slams</b>, hurting everything close by, then it's worn out with its
    /// nucleus showing. A perfect dodge or a block of either breaks the chain, and it's open for longer.
    /// In a group (Phase 33.3) it braces itself in your way while the others have their turn.
    /// </summary>
    public sealed class Macrophage : ImmuneAgent
    {
        public override Audio.Sfx NoticeSound => Audio.Sfx.MacrophageNotice;

        [Header("Macrophage")]
        [SerializeField] private float wanderSpeed = 1.3f;
        [SerializeField] private float chaseSpeed = 3.4f;
        [SerializeField] private float wanderRadius = 9f;
        [Tooltip("How close a copy must be to pull it off your trail mid-chase, m.")]
        [SerializeField] private float copyLure = 7f;
        [SerializeField] private float digestTime = 3.5f;
        [Tooltip("Seconds it keeps after you once it loses sight.")]
        [SerializeField] private float loseTime = 3f;
        [SerializeField] private float searchTime = 4f;

        [Header("Chain")]
        [Tooltip("It starts its grab when the gap between you is this small, m.")]
        [SerializeField] private float grabRange = 3f;
        [Tooltip("When it isn't its turn, it stops and braces itself with this much of a gap between you, m.")]
        [SerializeField] private float guardRange = 4f;
        [SerializeField] private float grabWarn = 0.75f;
        [SerializeField] private float grabSpeed = 10f;
        [Tooltip("How far a grab goes, m.")]
        [SerializeField] private float grabDistance = 4.5f;
        [Tooltip("Share of the grab's warning it spends following you; after that its way is set.")]
        [SerializeField, Range(0f, 1f)] private float aimShare = 0.6f;
        [SerializeField] private float slamWarn = 0.75f;
        [Tooltip("How far past its body a slam reaches, m.")]
        [SerializeField] private float slamReach = 3f;
        [Tooltip("Plates a slam knocks off you.")]
        [SerializeField] private int slamDamage = 2;
        [SerializeField] private float slamPush = 10f;
        [Tooltip("It doesn't bother to slam if the gap between you is more than this, m.")]
        [SerializeField] private float slamGiveUp = 7f;
        [Tooltip("Seconds it's worn out after its chain, with its nucleus showing.")]
        [SerializeField] private float tiredTime = 2f;
        [Tooltip("The end of a warning (seconds) when a dash is a perfect dodge.")]
        [SerializeField] private float perfectWindow = 0.35f;

        /// <summary>How long the slam itself takes, s.</summary>
        private const float SlamTime = 0.45f;

        private Vector3 post, wanderTo;
        private Vector3 aim = Vector3.forward;
        private float grabbed;
        private bool slamming, slammed;

        /// <summary>It's about to slam: the cell, and how long until it does.</summary>
        public static event System.Action<Macrophage, float> SlamComing;
        public static event System.Action<Macrophage> Slammed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            SlamComing = null;
            Slammed = null;
        }

        protected override bool HasChain => true;
        protected override string EliteName => "Activated macrophage";
        /// <summary>Braced in your way while the others have their turn: hits still hurt it, but don't shift or daze it.</summary>
        public bool IsGuarding => IsWaiting;
        protected override float KnockShare => IsGuarding ? 0.15f : 1f;
        protected override float StunShare => IsGuarding ? 0f : 1f;
        /// <summary>The second beat of its chain, not the grab.</summary>
        public bool IsSlamming => slamming && (IsWarning || IsStriking);
        /// <summary>How far from its middle a slam hurts, m.</summary>
        public float SlamRadius => bodyRadius + slamReach + (IsElite ? EliteMath.ExtraSlam : 0f);
        public float WarnTime => slamming ? slamWarn : grabWarn;
        public override Vector3 AttackDirection => aim;
        public override float AttackLength => slamming ? 0f : grabDistance;
        public override float WarnProgress => IsWarning ? Mathf.Clamp01(ModeTime / WarnTime) : 0f;
        public override bool AimLocked => IsWarning && !slamming && CombatMath.AimLocked(ModeTime, WarnTime, aimShare);
        public override bool WeakSpotOpen => IsRecovering && !IsPopped;

        protected override int DefaultToughness => 12;
        public override int ExpWorth => 25;
        public override bool SwallowsWhole => true;
        private float unseenFor;
        private bool huntingCopy;
        /// <summary>After one of your copies rather than you.</summary>
        public bool HuntingCopy => huntingCopy && State != Mode.Digest && State != Mode.Hold;
        public override Vector3? Prey => HuntingCopy ? Interest : base.Prey;

        public void Configure(string scanName, EncyclopediaEntry notebook, float radius, float wander)
        {
            ConfigureBase(scanName, notebook, radius);
            wanderRadius = wander;
        }

        protected override void Start()
        {
            base.Start();
            post = transform.position;
            PickWander();
        }

        protected override void OnAteCopies() => SetMode(Mode.Digest);

        protected override void Think(float dt)
        {
            if (State == Mode.Hold)
            {
                // Still, with you inside. The struggle (on the player) decides how it ends.
                Stop(dt);
                ImmuneTarget player = ImmuneTarget.Current;
                if (player == null || player.SwallowedBy != this) SetMode(Mode.Search);
                return;
            }
            if (State == Mode.Digest || State == Mode.Rest)
            {
                Stop(dt);
                float wait = State == Mode.Digest ? digestTime : 2f;
                if (ModeTime >= wait) SetMode(Mode.Patrol);
                return;
            }

            // Once it has started its chain it goes through with it.
            switch (State)
            {
                case Mode.Windup: Warn(dt); return;
                case Mode.Lunge:
                    if (slamming) Slam(dt);
                    else Grab(dt);
                    return;
                case Mode.Stall:
                    Stop(dt);
                    if (ModeTime < ChainMath.Rest(tiredTime, ChainBroken)) return;
                    unseenFor = 0f;
                    if (SeesPlayer && Awareness >= 1f) SetMode(Mode.Chase);
                    else { Awareness = Mathf.Max(Awareness, 0.5f); SetMode(Mode.Search); }
                    return;
            }

            // Copies first: anything in reach of its appetite, unless you're right under its nose.
            SwarmController swarm = SwarmController.Current;
            float lure = State == Mode.Chase ? copyLure : SightRange;
            if (swarm != null && swarm.NearestCopy(transform.position, lure, out Vector3 copy))
            {
                huntingCopy = true;
                Interest = copy;
                MoveToward(copy, State == Mode.Chase ? chaseSpeed : chaseSpeed * 0.8f, dt, 0.3f);
                TryCatch();
                return;
            }
            if (huntingCopy)
            {
                huntingCopy = false;
                if (State == Mode.Chase) SetMode(Mode.Search);
            }

            if (Awareness >= 1f && SeesPlayer) SetMode(Mode.Chase);

            switch (State)
            {
                case Mode.Chase:
                    unseenFor = SeesPlayer ? 0f : unseenFor + Time.deltaTime;
                    ImmuneTarget near = ImmuneTarget.Current;
                    if (SeesPlayer && near != null && Gap(near) < guardRange && !AskTurn(near))
                    {
                        // Not its turn: it plants itself in your way.
                        Stop(dt);
                        Face(near.transform.position - transform.position, dt, 9f);
                        break;
                    }
                    MoveToward(Interest, chaseSpeed, dt, 0.3f);
                    if (TryCatch()) return;
                    if (State == Mode.Chase && SeesPlayer && near != null && Gap(near) < grabRange)
                    {
                        BeginChain();
                        StartWarning(false, near.transform.position);
                        break;
                    }
                    if (unseenFor > loseTime || (!SeesPlayer && (Interest - transform.position).sqrMagnitude < 1f))
                    {
                        Awareness = 0.5f;
                        SetMode(Mode.Search);
                    }
                    break;

                case Mode.Investigate:
                    MoveToward(Interest, wanderSpeed * 1.6f, dt);
                    TryCatch();
                    if (TryEatSeedling()) { SetMode(Mode.Digest); break; }
                    if ((Interest - transform.position).sqrMagnitude < Sq(2f + bodyRadius) || ModeTime > 12f) SetMode(Mode.Search);
                    break;

                case Mode.Search:
                    Stop(dt);
                    Face(Quaternion.Euler(0f, 70f * dt, 0f) * Forward, dt, 20f);
                    TryCatch();
                    if (SeesPlayer && Awareness > 0.15f) SetMode(Mode.Suspicious);
                    else if (ModeTime > searchTime) SetMode(Mode.Patrol);
                    break;

                case Mode.Suspicious:
                    Stop(dt);
                    Face(Interest - transform.position, dt);
                    TryCatch();
                    if (Awareness <= 0f) SetMode(Mode.Patrol);
                    break;

                default:
                    if (SeesPlayer && Awareness > 0.15f) { SetMode(Mode.Suspicious); break; }
                    if (TryEatSeedling()) { SetMode(Mode.Digest); break; }
                    // On alert, it drifts over to seedlings it sees.
                    if (Zone != null && Zone.Alert >= World.ColonyMath.HungryAlert && SpotColony(out World.Colony seedling, seedlingsOnly: true))
                        wanderTo = seedling.transform.position + seedling.Normal * (bodyRadius + 0.2f);
                    MoveToward(wanderTo, wanderSpeed, dt, 2f);
                    TryCatch();
                    if ((wanderTo - transform.position).sqrMagnitude < 2f || ModeTime > 15f) { PickWander(); RestartMode(); }
                    break;
            }
        }

        /// <summary>From its skin to yours, m.</summary>
        private float Gap(ImmuneTarget player) =>
            Vector3.Distance(player.transform.position, transform.position) - bodyRadius - player.Radius;

        public override bool ThreatensPerfectDodge(Vector3 at)
        {
            if (slamming)
                return IsWarning && CombatMath.InPerfectWindow(ModeTime, slamWarn, perfectWindow) && ChainMath.InSlam(transform.position, SlamRadius, at, 0.5f);
            if (IsWarning) return CombatMath.InPerfectWindow(ModeTime, grabWarn, perfectWindow) && OnTheWay(at, 2f);
            return IsStriking && (at - transform.position).sqrMagnitude < Sq(bodyRadius + 3f) && OnTheWay(at, 1.5f);
        }

        private bool OnTheWay(Vector3 at, float slack) => CombatMath.OnLine(transform.position, aim, grabDistance, bodyRadius, at, slack);

        private void StartWarning(bool slam, Vector3 at)
        {
            slamming = slam;
            Vector3 to = at - transform.position;
            aim = to.sqrMagnitude > 1e-4f ? to.normalized : Forward;
            SetMode(Mode.Windup);
            Sound.PlayNear(Sfx.Warn, transform.position, 0.6f, 30f);
            if (slam) SlamComing?.Invoke(this, slamWarn);
        }

        /// <summary>It draws itself back for the grab, or rears up for the slam.</summary>
        private void Warn(float dt)
        {
            Stop(dt);
            ImmuneTarget player = ImmuneTarget.Current;
            if (!AimLocked && player != null && player.Visibility > 0f)
            {
                Vector3 to = player.transform.position - transform.position;
                if (to.sqrMagnitude > 1e-4f) aim = to.normalized;
            }
            Face(aim, dt, 9f);
            if (ModeTime < WarnTime) return;
            grabbed = 0f;
            slammed = false;
            SetMode(Mode.Lunge);
            Sound.PlayNear(slamming ? Sfx.Slam : Sfx.Ram, transform.position, slamming ? 0.7f : 0.5f, 35f);
        }

        /// <summary>Beat one: arms out and straight at you. In its way, you're swallowed; so is a copy, and that stops it.</summary>
        private void Grab(float dt)
        {
            transform.rotation = Quaternion.LookRotation(aim, Vector3.up);
            float step = grabSpeed * dt;
            float moved = SlideBy(aim * step);
            grabbed += step;
            ImmuneTarget player = ImmuneTarget.Current;
            if (!ChainBroken)
            {
                if (TryCatch(0.35f)) return;
                // One of your copies got in the way: it's busy eating.
                if (State != Mode.Lunge) return;
                if (JustBlockedBy(player)) { BreakChain(); SetMode(Mode.Stall); return; }
            }
            if (grabbed < grabDistance && moved >= step * 0.3f) return;
            if (!ChainBroken && player != null && player.Visibility > 0f && Gap(player) < slamGiveUp) StartWarning(true, player.transform.position);
            else SetMode(Mode.Stall);
        }

        /// <summary>Beat two: down it comes, and whatever's close is hurt and thrown off.</summary>
        private void Slam(float dt)
        {
            Stop(dt);
            if (!slammed)
            {
                slammed = true;
                Slammed?.Invoke(this);
                ImmuneTarget player = ImmuneTarget.Current;
                if (player != null && ChainMath.InSlam(transform.position, SlamRadius, player.transform.position, player.Radius)
                    && ChainStrike(player, slamDamage, slamPush)) Sound.Play(Sfx.Hurt, 0.8f);
                // That popped you, and it's already back on its patrol.
                if (State != Mode.Lunge) return;
            }
            if (ModeTime >= SlamTime) SetMode(Mode.Stall);
        }

        private void PickWander()
        {
            Vector2 r = Random.insideUnitCircle * wanderRadius;
            wanderTo = post + new Vector3(r.x, Random.Range(-1.5f, 1.5f), r.y);
        }
    }
}
