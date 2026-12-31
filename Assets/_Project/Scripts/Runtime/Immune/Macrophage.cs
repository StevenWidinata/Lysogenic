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

        private Vector3 post, wanderTo;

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
                    MoveToward(Interest, chaseSpeed, dt, 0.3f);
                    if (TryCatch()) return;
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

        private void PickWander()
        {
            Vector2 r = Random.insideUnitCircle * wanderRadius;
            wanderTo = post + new Vector3(r.x, Random.Range(-1.5f, 1.5f), r.y);
        }
    }
}
