using Lysogenic.Audio;
using Lysogenic.Combat;
using Lysogenic.Infection;
using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>
    /// The fast responder. It flies a fixed patrol loop, so you can learn its route and slip past behind it.
    /// Once it's sure of you it closes in and attacks in three readable beats (GDD 6.10):
    /// it <b>warns</b> (stops, glows yellow and shakes, with a line showing where it will go), it <b>lunges</b> in a
    /// straight line along it (in its way, you lose a plate), then it <b>stalls</b>, dizzy, with its lobed nucleus
    /// showing: the weak spot, where a ram does double damage. Decoys in view pull it off course.
    /// </summary>
    public sealed class Neutrophil : ImmuneAgent
    {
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

        private int leg;
        private Vector3 aim = Vector3.forward;
        private float lunged;
        private float unseenFor;
        private bool struck;

        public Vector3[] Route => route;
        public bool IsWarning => State == Mode.Windup;
        public bool IsLunging => State == Mode.Lunge;
        public bool IsStalled => State == Mode.Stall;
        /// <summary>Where the lunge will go (and is going).</summary>
        public Vector3 LungeDirection => aim;
        public float LungeDistance => lungeDistance;
        /// <summary>0..1 through the warning.</summary>
        public float WarnProgress => IsWarning ? Mathf.Clamp01(ModeTime / warnTime) : 0f;
        /// <summary>The line no longer follows you: it's set where the lunge will go.</summary>
        public bool AimLocked => IsWarning && CombatMath.AimLocked(ModeTime, warnTime, aimShare);
        public float WarnTime => warnTime;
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
            if (IsWarning) return CombatMath.InPerfectWindow(ModeTime, warnTime, perfectWindow) && OnTheLine(at, 2.5f);
            if (IsLunging) return (at - transform.position).sqrMagnitude < 4f * 4f && OnTheLine(at, 2f);
            return false;
        }

        /// <summary>Close enough to the lunge's line, ahead of it, to be hit.</summary>
        private bool OnTheLine(Vector3 at, float slack)
        {
            Vector3 to = at - transform.position;
            float along = Vector3.Dot(to, aim);
            if (along < -bodyRadius || along > lungeDistance + bodyRadius) return false;
            return (to - aim * along).magnitude <= bodyRadius + slack;
        }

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
                        StartWarning(player.transform.position);
                        break;
                    }
                    MoveToward(Interest, chaseSpeed, dt, 0.2f);
                    if (TrySwallow()) return;
                    if (unseenFor > loseTime || (!SeesPlayer && (Interest - transform.position).sqrMagnitude < 1.5f))
                    {
                        Awareness = 0.5f;
                        SetMode(Mode.Search);
                    }
                    break;

                case Mode.Investigate:
                    MoveToward(Interest, patrolSpeed * 1.5f, dt, 0.5f);
                    TrySwallow();
                    if ((Interest - transform.position).sqrMagnitude < Sq(1f + bodyRadius) || ModeTime > 10f) SetMode(Mode.Search);
                    break;

                case Mode.Search:
                    Stop(dt);
                    Face(Quaternion.Euler(0f, 120f * dt, 0f) * Forward, dt, 20f);
                    TrySwallow();
                    if (SeesPlayer && Awareness > 0.15f) SetMode(Mode.Suspicious);
                    else if (ModeTime > searchTime) { SetMode(Mode.Patrol); leg = NearestLeg(); }
                    break;

                case Mode.Suspicious:
                    Stop(dt);
                    Face(Interest - transform.position, dt, 8f);
                    TrySwallow();
                    if (Awareness <= 0f) SetMode(Mode.Patrol);
                    break;

                default:
                    if (SeesPlayer && Awareness > 0.15f) { SetMode(Mode.Suspicious); break; }
                    if (route == null || route.Length == 0) { Stop(dt); TrySwallow(); break; }
                    Vector3 to = route[leg];
                    MoveToward(to, patrolSpeed, dt, 0.5f);
                    TrySwallow();
                    if ((to - transform.position).sqrMagnitude < 0.8f) leg = (leg + 1) % route.Length;
                    break;
            }
        }

        private void StartWarning(Vector3 at)
        {
            Vector3 to = at - transform.position;
            aim = to.sqrMagnitude > 1e-4f ? to.normalized : Forward;
            SetMode(Mode.Windup);
            PlaceholderSfx.PlayNear(Sfx.Warn, transform.position, 0.6f, 30f);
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
            if (ModeTime < warnTime) return;
            lunged = 0f;
            struck = false;
            SetMode(Mode.Lunge);
            PlaceholderSfx.PlayNear(Sfx.Ram, transform.position, 0.6f, 30f);
        }

        /// <summary>Beat two: straight along the line, fast. In its way, you lose a plate.</summary>
        private void Lunge(float dt)
        {
            transform.rotation = Quaternion.LookRotation(aim, Vector3.up);
            float step = lungeSpeed * dt;
            float moved = SlideBy(aim * step);
            lunged += step;
            ImmuneTarget player = ImmuneTarget.Current;
            if (!struck && player != null
                && (player.transform.position - transform.position).sqrMagnitude <= Sq(bodyRadius + player.Radius + 0.15f)
                && player.Strike(lungeDamage, ScanName, transform.position, lungePush))
            {
                struck = true;
                PlaceholderSfx.Play(Sfx.Hit, 0.7f);
            }
            // It runs out of steam, or bonks into a wall.
            if (lunged >= lungeDistance || moved < step * 0.3f) SetMode(Mode.Stall);
        }

        /// <summary>Beat three: dizzy, its nucleus showing. Your chance.</summary>
        private void Stall(float dt)
        {
            Stop(dt);
            if (ModeTime < stallTime) return;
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
