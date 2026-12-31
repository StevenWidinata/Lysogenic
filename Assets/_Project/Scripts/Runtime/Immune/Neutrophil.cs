using Lysogenic.Audio;
using Lysogenic.Combat;
using Lysogenic.Infection;
using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>
    /// The fast responder. It flies a fixed patrol loop, so you can learn its route and slip past behind it.
    /// Once it's sure of you it closes in and attacks in three readable beats (GDD 6.10):
    /// it <b>warns</b> (stops, glows yellow and shakes, with a line showing where it will go), it <b>slashes</b> in a
    /// straight line along it (in its way, you lose a plate), then it <b>stalls</b>, dizzy, with its lobed nucleus
    /// showing: the weak spot, where a ram does double damage. Decoys in view pull it off course.
    /// Since Phase 33.2 it slashes three times, turning on you with a shorter warning each time after the first, and only
    /// then stalls. A perfect dodge or a block breaks the chain, and it's left open for longer.
    /// On patrol it scrapes the bacterium's colonies it sees (Phase 16.4): it stops at one for a few seconds and takes
    /// it down a size, unless you knock it off first.
    /// </summary>
    public sealed class Neutrophil : ImmuneAgent
    {
        public override Audio.Sfx NoticeSound => Audio.Sfx.NeutrophilNotice;

        [Header("Neutrophil")]
        [SerializeField] private Vector3[] route = new Vector3[0];
        [SerializeField] private float patrolSpeed = 3f;
        [Tooltip("How fast it closes in before it attacks (you swim 5.5).")]
        [SerializeField] private float chaseSpeed = 4.6f;
        [SerializeField] private float searchTime = 3.5f;
        [Header("Lunge")]
        [Tooltip("It starts its warning when you're this close, m.")]
        [SerializeField] private float lungeRange = 7f;
        [Tooltip("Seconds of warning (the yellow glow and the line) before it lunges.")]
        [SerializeField] private float warnTime = 0.8f;
        [Tooltip("Share of the warning it spends aiming at you; after that the line is fixed.")]
        [SerializeField, Range(0f, 1f)] private float aimShare = 0.55f;
        [SerializeField] private float lungeSpeed = 15f;
        [Tooltip("How far a lunge goes, m.")]
        [SerializeField] private float lungeDistance = 9f;
        [Tooltip("Plates a lunge knocks off you.")]
        [SerializeField] private int lungeDamage = 1;
        [SerializeField] private float lungePush = 8f;
        [Tooltip("Seconds it stalls, dizzy, with its nucleus showing.")]
        [SerializeField] private float stallTime = 1.8f;
        [Tooltip("Seconds of chasing without seeing you before it gives up.")]
        [SerializeField] private float loseTime = 3f;
        [Tooltip("The end of the warning (seconds) when a dash is a perfect dodge.")]
        [SerializeField] private float perfectWindow = 0.35f;

        [Header("Chain")]
        [Tooltip("Seconds of warning before the second and the third slash.")]
        [SerializeField] private float nextWarnTime = 0.55f;
        [Tooltip("It gives up on the chain if you're further off than this, m.")]
        [SerializeField] private float chainReach = 13f;

        private int leg;
        private int slash, landed;
        private Vector3 aim = Vector3.forward;
        private float lunged;
        private float unseenFor;
        private bool struck;

        public Vector3[] Route => route;
        public bool IsLunging => IsStriking;
        public bool IsStalled => IsRecovering;
        /// <summary>Where the lunge will go (and is going).</summary>
        public Vector3 LungeDirection => aim;
        public float LungeDistance => lungeDistance;
        public override Vector3 AttackDirection => aim;
        public override float AttackLength => lungeDistance;
        /// <summary>Which slash of the chain this is, 1 to 3 (0 before its first ever).</summary>
        public int Slash => slash;
        protected override bool HasChain => true;
        protected override string EliteName => "Primed neutrophil";
        public override float WarnProgress => IsWarning ? Mathf.Clamp01(ModeTime / WarnTime) : 0f;
        /// <summary>The line no longer follows you: it's set where the lunge will go.</summary>
        public override bool AimLocked => IsWarning && CombatMath.AimLocked(ModeTime, WarnTime, aimShare);
        /// <summary>Seconds of warning before this slash: the first is the longest.</summary>
        public float WarnTime => slash > 1 ? Mathf.Min(nextWarnTime, warnTime) : warnTime;
        public override bool WeakSpotOpen => IsStalled && !IsPopped;

        public void Configure(string scanName, EncyclopediaEntry notebook, float radius, Vector3[] patrolRoute)
        {
            ConfigureBase(scanName, notebook, radius);
            route = patrolRoute;
        }

        /// <summary>Tests and tuning: the attack's timings.</summary>
        public void ConfigureLunge(float range, float warning, float distance, float stall)
        {
            lungeRange = range;
            warnTime = warning;
            lungeDistance = distance;
            stallTime = stall;
        }

        public override bool ThreatensPerfectDodge(Vector3 at)
        {
            if (IsWarning) return CombatMath.InPerfectWindow(ModeTime, WarnTime, perfectWindow) && OnTheLine(at, 2.5f);
            if (IsLunging) return (at - transform.position).sqrMagnitude < 4f * 4f && OnTheLine(at, 2f);
            return false;
        }

        /// <summary>Close enough to the lunge's line, ahead of it, to be hit.</summary>
        private bool OnTheLine(Vector3 at, float slack) =>
            CombatMath.OnLine(transform.position, aim, lungeDistance, bodyRadius, at, slack);

        protected override void Think(float dt)
        {
            switch (State)
            {
                case Mode.Windup: Warn(dt); return;
                case Mode.Lunge: Lunge(dt); return;
                case Mode.Stall: Stall(dt); return;
                case Mode.Rest:
                    // After catching you: it drifts and keeps looking.
                    MoveToward(transform.position + Forward, 0.6f, dt);
                    if (SeesPlayer) Face(Interest - transform.position, dt);
                    if (ModeTime >= 2.5f) SetMode(SeesPlayer && Awareness >= 1f ? Mode.Chase : Mode.Search);
                    return;
                case Mode.Scrape:
                    // You in view beats a colony.
                    if (SeesPlayer && Awareness > 0.15f) { SetMode(Awareness >= 1f ? Mode.Chase : Mode.Suspicious); unseenFor = 0f; return; }
                    ScrapeStep(dt, patrolSpeed * 1.5f);
                    TryCatch();
                    return;
            }

            if (Awareness >= 1f && SeesPlayer && State != Mode.Chase) { SetMode(Mode.Chase); unseenFor = 0f; }

            // A decoy waiting in plain view is too tempting (it doesn't fall for ones that follow you).
            if (State != Mode.Chase && State != Mode.Investigate && SpotDecoy(out Vector3 decoy))
            {
                Interest = decoy;
                SetMode(Mode.Investigate);
            }

            switch (State)
            {
                case Mode.Chase:
                    unseenFor = SeesPlayer ? 0f : unseenFor + dt;
                    ImmuneTarget player = ImmuneTarget.Current;
                    if (SeesPlayer && player != null && (player.transform.position - transform.position).sqrMagnitude < Sq(lungeRange))
                    {
                        if (!AskTurn(player)) { Flank(player, chaseSpeed, dt); break; }
                        slash = landed = 0;
                        BeginChain();
                        StartWarning(player.transform.position);
                        break;
                    }
                    MoveToward(Interest, chaseSpeed, dt, 0.2f);
                    if (TryCatch()) return;
                    if (unseenFor > loseTime || (!SeesPlayer && (Interest - transform.position).sqrMagnitude < 1.5f))
                    {
                        Awareness = 0.5f;
                        SetMode(Mode.Search);
                    }
                    break;

                case Mode.Investigate:
                    MoveToward(Interest, patrolSpeed * 1.5f, dt, 0.5f);
                    TryCatch();
                    if ((Interest - transform.position).sqrMagnitude < Sq(1f + bodyRadius) || ModeTime > 10f) SetMode(Mode.Search);
                    break;

                case Mode.Search:
                    Stop(dt);
                    Face(Quaternion.Euler(0f, 120f * dt, 0f) * Forward, dt, 20f);
                    TryCatch();
                    if (SeesPlayer && Awareness > 0.15f) SetMode(Mode.Suspicious);
                    else if (ModeTime > searchTime) { SetMode(Mode.Patrol); leg = NearestLeg(); }
                    break;

                case Mode.Suspicious:
                    Stop(dt);
                    Face(Interest - transform.position, dt, 8f);
                    TryCatch();
                    if (Awareness <= 0f) SetMode(Mode.Patrol);
                    break;

                default:
                    if (SeesPlayer && Awareness > 0.15f) { SetMode(Mode.Suspicious); break; }
                    if (SpotColony(out World.Colony colony)) { BeginScrape(colony); break; }
                    if (route == null || route.Length == 0) { Stop(dt); TryCatch(); break; }
                    Vector3 to = route[leg];
                    MoveToward(to, patrolSpeed, dt, 0.5f);
                    TryCatch();
                    if ((to - transform.position).sqrMagnitude < 0.8f) leg = (leg + 1) % route.Length;
                    break;
            }
        }

        private void StartWarning(Vector3 at)
        {
            Vector3 to = at - transform.position;
            aim = to.sqrMagnitude > 1e-4f ? to.normalized : Forward;
            slash++;
            SetMode(Mode.Windup);
            Sound.PlayNear(Sfx.Warn, transform.position, 0.6f, 30f);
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
            Face(aim, dt, 12f);
            if (ModeTime < WarnTime) return;
            lunged = 0f;
            struck = false;
            SetMode(Mode.Lunge);
            Sound.PlayNear(Sfx.Ram, transform.position, 0.6f, 30f);
        }

        /// <summary>Beat two: straight along the line, fast. In its way, you lose a plate. Then it turns on you again.</summary>
        private void Lunge(float dt)
        {
            transform.rotation = Quaternion.LookRotation(aim, Vector3.up);
            float step = lungeSpeed * dt;
            float moved = SlideBy(aim * step);
            lunged += step;
            ImmuneTarget player = ImmuneTarget.Current;
            if (!struck && player != null
                && (player.transform.position - transform.position).sqrMagnitude <= Sq(bodyRadius + player.Radius + 0.15f)
                && ChainStrike(player, lungeDamage, lungePush))
            {
                struck = true;
                landed++;
                Sound.Play(Sfx.Hurt, 0.75f);
            }
            // That popped you, and it's already back on its patrol.
            if (State != Mode.Lunge) return;
            // It bonks into a wall or bounces off your shield: that's the end of the chain.
            if (moved < step * 0.3f || JustBlockedBy(player)) { SetMode(Mode.Stall); return; }
            if (lunged < lungeDistance) return;
            bool seen = player != null && player.Visibility > 0f;
            if (seen && ChainMath.SlashesAgain(slash, landed, ChainBroken, Vector3.Distance(player.transform.position, transform.position), chainReach, IsElite ? EliteMath.ExtraSlashes : 0))
                StartWarning(player.transform.position);
            else SetMode(Mode.Stall);
        }

        /// <summary>Beat three: dizzy, its nucleus showing. Your chance.</summary>
        private void Stall(float dt)
        {
            Stop(dt);
            if (ModeTime < ChainMath.Rest(stallTime, ChainBroken)) return;
            if (SeesPlayer && Awareness >= 1f) { SetMode(Mode.Chase); unseenFor = 0f; }
            else { Awareness = Mathf.Max(Awareness, 0.5f); SetMode(Mode.Search); }
        }

        private bool SpotDecoy(out Vector3 decoy)
        {
            decoy = default;
            SwarmController swarm = SwarmController.Current;
            if (swarm == null || swarm.WaitingCount == 0) return false;
            if (!swarm.NearestCopy(transform.position, SightRange, out Vector3 at, waitingOnly: true)) return false;
            if (!Perception.InCone(transform.position, Forward, at, SightRange, SightHalfAngle)) return false;
            if (!ClearLine(transform.position, at, null)) return false;
            decoy = at;
            return true;
        }

        private int NearestLeg()
        {
            int best = 0;
            float bd = float.MaxValue;
            for (int i = 0; i < route.Length; i++)
            {
                float d = (route[i] - transform.position).sqrMagnitude;
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }
    }
}
