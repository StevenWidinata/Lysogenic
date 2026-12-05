using Lysogenic.Infection;
using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>
    /// The fast responder. It flies a fixed patrol loop, so you can learn its route and slip past behind it.
    /// Once it's sure of you it dashes, faster than you can swim, but only for a couple of seconds before it has
    /// to catch its breath: that pause is your chance to break line of sight. Decoys in view pull it off course.
    /// </summary>
    public sealed class Neutrophil : ImmuneAgent
    {
        [Header("Neutrophil")]
        [SerializeField] private Vector3[] route = new Vector3[0];
        [SerializeField] private float patrolSpeed = 3f;
        [SerializeField] private float dashSpeed = 7.5f;
        [SerializeField] private float dashTime = 2.2f;
        [Tooltip("Seconds it drifts, winded, after a dash.")]
        [SerializeField] private float tiredTime = 1.6f;
        [SerializeField] private float searchTime = 3.5f;

        private int leg;
        private bool tired;

        public Vector3[] Route => route;

        public void Configure(string scanName, EncyclopediaEntry notebook, float radius, Vector3[] patrolRoute)
        {
            ConfigureBase(scanName, notebook, radius);
            route = patrolRoute;
        }

        protected override void Think(float dt)
        {
            if (State == Mode.Rest)
            {
                // Winded after a dash (or after catching you): it drifts and keeps looking.
                MoveToward(transform.position + Forward, 0.6f, dt);
                if (SeesPlayer) Face(Interest - transform.position, dt);
                if (ModeTime < (tired ? tiredTime : 2.5f)) return;
                tired = false;
                SetMode(SeesPlayer && Awareness >= 1f ? Mode.Chase : Mode.Search);
                return;
            }

            if (Awareness >= 1f && SeesPlayer && State != Mode.Chase) SetMode(Mode.Chase);

            // A decoy waiting in plain view is too tempting (it doesn't fall for ones that follow you).
            if (State != Mode.Chase && State != Mode.Investigate && SpotDecoy(out Vector3 decoy))
            {
                Interest = decoy;
                SetMode(Mode.Investigate);
            }

            switch (State)
            {
                case Mode.Chase:
                    MoveToward(Interest, dashSpeed, dt, 0.2f);
                    if (TrySwallow()) return;
                    if (ModeTime >= dashTime)
                    {
                        tired = true;
                        SetMode(Mode.Rest);
                    }
                    else if (!SeesPlayer && (Interest - transform.position).sqrMagnitude < 1.5f)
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
                    if (route == null || route.Length == 0) { Stop(dt); break; }
                    Vector3 to = route[leg];
                    MoveToward(to, patrolSpeed, dt, 0.5f);
                    TrySwallow();
                    if ((to - transform.position).sqrMagnitude < 0.8f) leg = (leg + 1) % route.Length;
                    break;
            }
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
