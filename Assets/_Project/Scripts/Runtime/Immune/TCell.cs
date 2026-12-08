using Lysogenic.Audio;
using Lysogenic.Infection;
using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>
    /// The killer T cell: calm and precise. It goes from one infected cell to the next (sleeping ones too), checks
    /// each one, and destroys it: no copies, no respawn point. It only recognises cells opened by a spike the body
    /// has learned, so cells you took with a fresh spike are safe from it. It'll chase you if it gets a good look,
    /// but it's slower than you and gives up sooner than a neutrophil.
    /// </summary>
    public sealed class TCell : ImmuneAgent
    {
        [Header("T cell")]
        [SerializeField] private float walkSpeed = 2.6f;
        [SerializeField] private float chaseSpeed = 4.4f;
        [Tooltip("Seconds it spends checking a cell before destroying it.")]
        [SerializeField] private float inspectTime = 3f;
        [SerializeField] private float loseTime = 2.5f;

        private HostCell target;
        private float unseenFor;

        protected override int DefaultToughness => 4;

        /// <summary>The infected cell it's heading for or checking.</summary>
        public HostCell Target => target;
        /// <summary>0..1 while it checks a cell.</summary>
        public float InspectProgress => State == Mode.Inspect ? Mathf.Clamp01(ModeTime / inspectTime) : 0f;

        protected override void Think(float dt)
        {
            if (State == Mode.Rest)
            {
                Stop(dt);
                if (ModeTime > 2f) SetMode(Mode.Patrol);
                return;
            }

            if (Awareness >= 1f && SeesPlayer && State != Mode.Chase) SetMode(Mode.Chase);

            if (State == Mode.Chase)
            {
                unseenFor = SeesPlayer ? 0f : unseenFor + dt;
                MoveToward(Interest, chaseSpeed, dt, 0.3f);
                if (TrySwallow()) return;
                if (unseenFor > loseTime)
                {
                    Awareness = 0.4f;
                    SetMode(Mode.Patrol);
                }
                return;
            }

            if (target == null || !Recognises(target)) target = FindTarget();

            switch (State)
            {
                case Mode.Inspect:
                    Stop(dt);
                    if (target == null) { SetMode(Mode.Patrol); break; }
                    Face(target.transform.position - transform.position, dt);
                    TrySwallow();
                    if (ModeTime >= inspectTime)
                    {
                        if (target.ClearOut()) PlaceholderSfx.PlayNear(Sfx.Swallowed, target.transform.position, 0.4f);
                        target = null;
                        // A calm pause after each one (and a moment for you, if you were inside).
                        SetMode(Mode.Rest);
                    }
                    break;

                case Mode.Investigate:
                    // Noise: go and look, but a known infected cell is the real job.
                    if (target != null) { SetMode(Mode.Patrol); break; }
                    MoveToward(Interest, walkSpeed * 1.3f, dt);
                    TrySwallow();
                    if ((Interest - transform.position).sqrMagnitude < Sq(2f + bodyRadius) || ModeTime > 10f) SetMode(Mode.Patrol);
                    break;

                default:
                    if (target == null)
                    {
                        // Nothing to do: hold still and look around slowly.
                        Stop(dt);
                        Face(Quaternion.Euler(0f, 25f * dt, 0f) * Forward, dt, 20f);
                        TrySwallow();
                        break;
                    }
                    Vector3 at = target.ExitPoint;
                    MoveToward(at, walkSpeed, dt, 1f);
                    TrySwallow();
                    if ((at - transform.position).sqrMagnitude < Sq(1.2f + bodyRadius)) SetMode(Mode.Inspect);
                    break;
            }
        }

        protected override void OnCaughtPlayer() => SetMode(Mode.Rest);

        private bool Recognises(HostCell c)
        {
            if (c.State != HostCell.CellState.Occupied && c.State != HostCell.CellState.Sleeping) return false;
            if (Zone != null && c.Zone != Zone) return false;
            BodyClock clock = BodyClock.Current;
            return clock != null && clock.Memory.IsLearned(c.InfectedWith);
        }

        private HostCell FindTarget()
        {
            HostCell best = null;
            float bd = float.MaxValue;
            foreach (HostCell c in HostCell.Cells)
            {
                if (!Recognises(c)) continue;
                float d = (c.transform.position - transform.position).sqrMagnitude;
                if (d < bd) { bd = d; best = c; }
            }
            return best;
        }
    }
}
