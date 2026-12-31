using Lysogenic.Combat;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Progression;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Movement
{
    /// <summary>
    /// The player's body language, all by code (Phase 20.3). Getting about: the virus bobs on each stroke and walks on
    /// its legs, the shape-shifter's bean swims in waves, and the bacterium turns like a corkscrew and crawls in
    /// twitches. On top of that the body acts out what's going on (<see cref="Move"/>): freezing, docking, eating,
    /// planting, the ram, the dash, being hit, struggling. It squashes thin in tight gaps and springs back after.
    /// The shapes are in <see cref="MotionMath"/>. The collider never moves or turns; only this visual does.
    /// </summary>
    public sealed class PlayerVisual : MonoBehaviour
    {
        private const float DashShown = 0.3f, TwirlShown = 0.34f, LashShown = 0.4f, HitShown = 0.55f;
        /// <summary>Seconds after you let go that it still turns the way it's coasting.</summary>
        private const float CoastShown = 0.6f;

        [SerializeField] private SwimController swimmer;
        [SerializeField] private CrawlController crawler;
        [SerializeField] private DockingController docker;
        [SerializeField] private Transform[] legs = new Transform[0];
        [SerializeField] private float turnSharpness = 7f;
        [SerializeField] private float upSharpness = 9f;
        [SerializeField] private float modeBlendSpeed = 6f;

        [Header("Swimming")]
        [SerializeField] private float stretchAtFullSpeed = 0.18f;
        [SerializeField] private float legTrailAngle = 150f;
        [SerializeField] private float legFlapAngle = 22f;
        [Tooltip("How far the virus bobs on each stroke, m.")]
        [SerializeField] private float strokeBob = 0.05f;
        [Tooltip("Turns a second the bacterium makes about its length at full speed.")]
        [SerializeField] private float corkscrew = 0.9f;

        [Header("Crawling")]
        [SerializeField] private Vector3 crawlSquash = new(1.1f, 0.82f, 1.06f);
        [SerializeField] private float legStepAngle = 28f;
        [Tooltip("How far back and forth the bacterium jerks as it crawls, m.")]
        [SerializeField] private float twitchReach = 0.4f;

        [Header("Tight gaps")]
        [Tooltip("How much longer and thinner the body gets in the tightest gap.")]
        [SerializeField] private float squeezeStretch = 0.4f;

        private readonly TightSpot tightSpot = new();
        private Vector3 facing = Vector3.forward, up = Vector3.up;
        /// <summary>The last way it faced along the level, for settling back to when it floats.</summary>
        private Vector3 heading = Vector3.forward;
        private float crawlBlend, steeredAt = -100f;
        private Renderer[] renderers = new Renderer[0];
        private bool hidden;
        private SpikeRam ram;
        private Dash dash;
        private ImmuneTarget target;

        private BodyPose pose = BodyPose.Rest;
        private BodySpring squeeze, pop;
        private float actBlend, roll, moveStartedAt;
        private float jabSide = 1f, lastJabAt = -100f, landedShown = -100f, knockShown = -100f, freeShown = -100f;
        private float lastPush;
        private Vector3 dashDirection = Vector3.forward, tumbleAxis = Vector3.right;
        private bool sawPop;

        /// <summary>What the body is acting out right now.</summary>
        public BodyMove Move { get; private set; }
        /// <summary>0..1: how hard it's swimming (the flagellum and the coat follow it).</summary>
        public float SwimEffort { get; private set; }
        /// <summary>0..1: how far it has gone still.</summary>
        public float Stillness { get; private set; }
        /// <summary>0..1: how tight the gap it's in is.</summary>
        public float Tightness => tightSpot.Tightness;
        /// <summary>How much longer than usual the squeeze has made it (below 0 while it pops back).</summary>
        public float Squeezed => squeeze.Value;

        private void Awake()
        {
            if (transform.parent != null) facing = heading = transform.parent.forward;
            renderers = GetComponentsInChildren<Renderer>(true);
            if (docker == null) docker = GetComponentInParent<DockingController>();
            ram = GetComponentInParent<SpikeRam>();
            dash = GetComponentInParent<Dash>();
            target = GetComponentInParent<ImmuneTarget>();
        }

        private void OnEnable()
        {
            if (dash != null) dash.Dashed += OnDashed;
        }

        private void OnDisable()
        {
            if (dash != null) dash.Dashed -= OnDashed;
        }

        public void Configure(SwimController swimController, CrawlController crawlController, Transform[] legPivots)
        {
            swimmer = swimController;
            crawler = crawlController;
            legs = legPivots;
        }

        private void OnDashed(Vector3 direction) => dashDirection = direction;

        private void LateUpdate()
        {
            if (swimmer == null) return;
            float dt = Time.deltaTime;
            ShowOrHide();

            bool held = swimmer.IsHeld;
            bool riding = swimmer.Riding != null || held;
            bool crawling = !riding && crawler != null && crawler.IsCrawling;
            crawlBlend = Mathf.MoveTowards(crawlBlend, crawling ? 1f : 0f, modeBlendSpeed * dt);

            // Popped: you're somewhere else with every plate back. Nothing carries over but a little "here I am".
            if (target != null && target.Pops > 0 && Time.time - target.LastPoppedAt < 0.1f)
            {
                if (!sawPop) { pose = BodyPose.Rest; pop = default; pop.Velocity = 7f; squeeze = default; }
                sawPop = true;
            }
            else sawPop = false;

            BodyMove move = CurrentMove();
            if (move != Move) moveStartedAt = Time.time;
            Move = move;
            Kicks();

            Turn(held, riding, crawling, dt);

            BodyPose want = PoseFor(move);
            // Quick: a ram's whole wind-up is a tenth of a second. Slower to let go, so moves melt back into swimming.
            pose = BodyPose.Lerp(pose, want, 1f - Mathf.Exp(-(move == BodyMove.None ? 14f : 38f) * dt));
            actBlend = Mathf.MoveTowards(actBlend, move == BodyMove.None ? 0f : 1f, 9f * dt);
            Stillness = Mathf.MoveTowards(Stillness, move == BodyMove.Freeze ? 1f : 0f, 4f * dt);

            tightSpot.Step(dt, swimmer.transform, facing, up, riding);
            squeeze.Step(tightSpot.Tightness * squeezeStretch, tightSpot.Tightness > squeeze.Value ? 260f : 190f, 13f, dt);
            pop.Step(0f, 260f, 13f, dt);

            SwimEffort = riding || crawling ? 0f
                : Mathf.Clamp01((swimmer.Velocity - swimmer.Flow).magnitude / swimmer.Settings.maxSpeed);
            Place(riding, dt);
            PoseLegs(riding);
        }

        /// <summary>Inside a cell (or a resting cell, or a colony) there's nothing to see.</summary>
        private void ShowOrHide()
        {
            bool inside = docker != null && (docker.IsInside || docker.IsRestingInside || docker.IsInColonyInside);
            if (inside == hidden) return;
            hidden = inside;
            // Mutation parts can be added after Awake, so look again each time.
            renderers = GetComponentsInChildren<Renderer>(true);
            foreach (Renderer r in renderers) r.enabled = !inside;
            if (!inside) pop.Velocity += 6f; // out you pop
        }

        // ---- What's going on ----

        private static float Since(float at) => Time.time - at;

        private BodyMove CurrentMove()
        {
            if (hidden) return BodyMove.None;
            if (target != null)
            {
                if (target.IsSwallowed) return BodyMove.Swallowed;
                // (A hit that popped you isn't acted out: you're already back at a resting cell.)
                float hitAt = Mathf.Max(target.LastStruckAt, target.LastSpatOutAt);
                if (Since(hitAt) < HitShown && target.LastPoppedAt < hitAt) return BodyMove.Hit;
            }
            if (ram != null)
            {
                if (ram.IsWindingUp) return BodyMove.WindUp;
                if (ram.IsRamming) return BodyMove.Lunge;
                if (Since(ram.LastLashAt) < LashShown) return BodyMove.Lash;
            }
            if (dash != null && Since(dash.LastDashAt) < (PerfectDash ? TwirlShown : DashShown)) return BodyMove.Dash;
            if (docker != null)
            {
                if (docker.State == DockingController.Phase.Entering) return BodyMove.Enter;
                if (docker.State == DockingController.Phase.Docking) return BodyMove.Dock;
                if (docker.IsResting || docker.IsInColony) return BodyMove.SlipIn;
                if (docker.IsPlanting) return BodyMove.Plant;
                if (docker.IsAbsorbing) return BodyMove.Eat;
            }
            if (target != null)
            {
                if (target.InMucus) return BodyMove.Mucus;
                if (target.IsFrozen) return BodyMove.Freeze;
            }
            return BodyMove.None;
        }

        private bool PerfectDash => dash.LastPerfectAt >= dash.LastDashAt;

        private BodyPose PoseFor(BodyMove move)
        {
            float ease = Mathf.SmoothStep(0f, 1f, Since(moveStartedAt) / 0.25f);
            ReceptorShape spike = docker != null ? docker.Spike : ReceptorShape.Wedge;
            switch (move)
            {
                case BodyMove.Swallowed: return MotionMath.Swallowed(Time.time, ease);
                case BodyMove.Hit: return MotionMath.Hit(Since(Mathf.Max(target.LastStruckAt, target.LastSpatOutAt)) / HitShown);
                case BodyMove.WindUp: return MotionMath.WindUp(ComboMath.Pose(ram.Move, spike), ram.WindUpProgress);
                case BodyMove.Lunge:
                    float t = Since(ram.LastRamAt) / ram.LungeTime;
                    if (!SpikeRam.QuickJab || ram.Move != ComboMove.Hit) return MotionMath.Lunge(ComboMath.Pose(ram.Move, spike), t);
                    if (ram.LastRamAt > lastJabAt) { lastJabAt = ram.LastRamAt; jabSide = -jabSide; }
                    return MotionMath.Jab(t, jabSide);
                case BodyMove.Lash: return MotionMath.Lash(Since(ram.LastLashAt) / LashShown, ram.LashSide);
                case BodyMove.Dash: return MotionMath.Dash(Since(dash.LastDashAt) / (PerfectDash ? TwirlShown : DashShown), PerfectDash);
                case BodyMove.Enter: return MotionMath.HopIn(docker.EntryProgress);
                case BodyMove.Dock: return MotionMath.Dock(Time.time, docker.Lock, docker.Fits, docker.SpikeTurning, docker.Suspicion, ease);
                case BodyMove.SlipIn: return MotionMath.SlipIn(docker.SlipInProgress);
                case BodyMove.Plant: return MotionMath.Plant(Time.time, docker.PlantProgress, ease);
                case BodyMove.Eat: return MotionMath.Eat(Time.time, docker.AbsorbProgress, ease);
                case BodyMove.Mucus: return MotionMath.Mucus(Time.time, MucusPatch.Holding != null ? MucusPatch.Holding.Progress : 0f, ease);
                case BodyMove.Freeze: return MotionMath.Freeze(Time.time, ease);
            }
            return BodyPose.Rest;
        }

        /// <summary>One-off knocks to the springy squash: a ram landing, each shove inside a macrophage, bursting out of it.</summary>
        private void Kicks()
        {
            if (ram != null && ram.LastHitAt > landedShown)
            {
                landedShown = ram.LastHitAt;
                pop.Velocity -= 9f; // flattened against what you hit, then springing long
            }
            if (target == null) return;
            if (target.LastStruckAt > knockShown || target.LastSpatOutAt > knockShown)
            {
                knockShown = Mathf.Max(target.LastStruckAt, target.LastSpatOutAt);
                // Head over heels, away from the hit.
                Vector3 axis = Vector3.Cross(up, target.LastKnock);
                tumbleAxis = axis.sqrMagnitude > 1e-3f ? axis.normalized : Vector3.Cross(up, facing).normalized;
                if (tumbleAxis.sqrMagnitude < 0.5f) tumbleAxis = Vector3.right;
                pop.Velocity -= 6f;
            }
            if (target.LastBrokeFreeAt > freeShown)
            {
                freeShown = target.LastBrokeFreeAt;
                pop.Velocity += 10f;
            }
            float push = target.IsSwallowed ? target.Struggle.Progress : 0f;
            if (push > lastPush + 0.05f) pop.Velocity += 6f;
            lastPush = push;
        }

        // ---- Putting it together ----

        private void Turn(bool held, bool riding, bool crawling, float dt)
        {
            Vector3 wantUp = crawling ? crawler.SurfaceNormal : Vector3.up;
            up = SurfaceMath.StepToward(up, wantUp, 1f - Mathf.Exp(-upSharpness * dt), facing);

            // What to face: where you're attacking or dashing, the ride's direction, the way you're walking, or the way
            // you're swimming. A hit turns you head over heels but not round.
            Vector3 want;
            float sharp = turnSharpness;
            if (Move == BodyMove.WindUp || Move == BodyMove.Lunge || Move == BodyMove.Lash) { want = ram.Direction; sharp = 24f; }
            else if (Move == BodyMove.Dash) { want = dashDirection; sharp = 24f; }
            else if (Move == BodyMove.Hit) want = Vector3.zero;
            else if (Move == BodyMove.Freeze) { want = Level(); sharp = 4f; }
            else if (held) want = docker != null && docker.IsBusy ? docker.Facing : facing;
            else if (riding) want = swimmer.Riding.Velocity;
            else if (crawling) want = crawler.MoveDirection.sqrMagnitude > 0.01f ? crawler.MoveDirection : Vector3.ProjectOnPlane(facing, up);
            else if (swimmer.Intent.sqrMagnitude > 0.01f) want = swimmer.Intent;
            else
            {
                // Coasting: follow through. Just floating: level out, rather than turning after every breath of air.
                if (Since(steeredAt) < CoastShown) want = swimmer.Velocity - swimmer.Flow;
                else { want = Level(); sharp = 3f; }
            }
            if (want.sqrMagnitude > 0.04f)
                facing = Vector3.Slerp(facing, want.normalized, 1f - Mathf.Exp(-sharp * dt));
            if (swimmer.Intent.sqrMagnitude > 0.01f) steeredAt = Time.time;
            Vector3 flat = Vector3.ProjectOnPlane(facing, up);
            if (flat.sqrMagnitude > 0.1f) heading = flat.normalized;
        }

        private Vector3 Level()
        {
            Vector3 flat = Vector3.ProjectOnPlane(heading, up);
            return flat.sqrMagnitude > 0.01f ? flat.normalized : facing;
        }

        private void Place(bool riding, float dt)
        {
            string species = PlayerSpecies.CurrentId;
            bool shifter = species == SpeciesCatalog.ShapeShifter, bacterium = species == SpeciesCatalog.Bacterium;
            float swim = SwimEffort * (1f - crawlBlend) * (1f - actBlend);
            float walk = crawler != null ? Mathf.Clamp01(crawler.SurfaceSpeed / crawler.Settings.crawlSpeed) : 0f;
            walk *= crawlBlend * (1f - actBlend);
            float stride = crawler != null ? crawler.StridePhase : 0f;
            float pulse = Mathf.Sin(swimmer.StrokePhase * Mathf.PI * 2f), after = Mathf.Cos(swimmer.StrokePhase * Mathf.PI * 2f);
            float step = Mathf.Sin(stride * Mathf.PI * 2f);

            // Getting about, each species its own way.
            Vector3 offset = Vector3.zero, turn = Vector3.zero;
            float stretch = 1f + stretchAtFullSpeed * SwimEffort;
            Vector3 wave = Vector3.one;
            if (bacterium)
            {
                // Real ones turn about their length as the flagellum spins. Stop, and it rolls back the right way up.
                bool trying = swimmer.Intent.sqrMagnitude > 0.01f || Since(steeredAt) < CoastShown;
                if (trying && swim > 0.05f) roll = Mathf.Repeat(roll + 360f * corkscrew * swim * dt, 360f);
                else roll = Mathf.MoveTowardsAngle(roll, 0f, 260f * dt);
                turn = new Vector3(after * 3f, pulse * 3f, 0f) * swim;
                float snap = MotionMath.TwitchSnap(stride);
                offset.z = MotionMath.Twitch(stride) * twitchReach * walk;
                stretch += 0.22f * snap * walk - 0.05f * walk;
                turn.y += (Mathf.FloorToInt(crawler != null ? crawler.StrideCount : 0f) % 2 == 0 ? 8f : -8f) * snap * walk;
            }
            else
            {
                roll = Mathf.MoveTowardsAngle(roll, 0f, 260f * dt);
                if (shifter)
                {
                    // A wave runs down the bean: it snakes, and swells one way as it thins the other.
                    turn = new Vector3(after * 5f, pulse * 10f, -pulse * 7f) * swim + new Vector3(0f, step * 8f, 0f) * walk;
                    float w = after * 0.08f * swim;
                    wave = new Vector3(1f + w, 1f - w, 1f);
                    stretch += 0.06f * pulse * swim + 0.13f * step * walk;
                }
                else
                {
                    // Up on the push, nose following. Walking, it rocks from foot to foot.
                    offset.y = strokeBob * pulse * swim + 0.03f * Mathf.Abs(step) * walk;
                    turn = new Vector3(-after * 6f, 0f, 0f) * swim + new Vector3(0f, 0f, step * 6f) * walk;
                    stretch += 0.07f * pulse * swim;
                }
            }

            Vector3 scale = Vector3.Lerp(MotionMath.Stretch(stretch), Vector3.Scale(crawlSquash, MotionMath.Stretch(1f + (stretch - 1f) * walk)), crawlBlend);
            scale = Vector3.Scale(Vector3.Scale(scale, wave), pose.Scale);
            scale = Vector3.Scale(scale, MotionMath.Stretch(1f + squeeze.Value));
            scale = Vector3.Scale(scale, MotionMath.Stretch(1f + Mathf.Clamp(pop.Value, -0.45f, 0.6f)));
            transform.localScale = scale * BodySize.Shown;
            // Feet on the wall, whatever your size.
            offset.y += 0.35f * (BodySize.Shown - 1f) * crawlBlend;

            // The way it faces.
            Vector3 upHint = Mathf.Abs(Vector3.Dot(facing.normalized, up)) > 0.95f && transform.parent != null
                ? transform.parent.forward : up;
            Quaternion look = facing.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(facing, upHint) : transform.rotation;

            float clock = Time.time;
            Vector3 shiver = new Vector3(Mathf.Sin(clock * 83f), Mathf.Sin(clock * 71f + 1f), Mathf.Sin(clock * 77f + 2f)) * (0.022f * pose.Shake);
            Vector3 angles = turn + pose.Turn;
            angles.z += roll + 2.5f * pose.Shake * Mathf.Sin(clock * 90f);
            Quaternion rotation = look * Quaternion.Euler(0f, 0f, pose.Spin) * Quaternion.Euler(angles);
            if (Move == BodyMove.Hit)
                rotation = Quaternion.AngleAxis(MotionMath.Tumble(Since(knockShown) / HitShown), tumbleAxis) * rotation;
            transform.rotation = rotation;
            Vector3 home = transform.parent != null ? transform.parent.position : transform.position;
            transform.position = home + look * (offset + pose.Offset + shiver);
        }

        private void PoseLegs(bool riding)
        {
            float pulse = Mathf.Sin(swimmer.StrokePhase * Mathf.PI * 2f);
            float walk01 = crawler != null ? Mathf.Clamp01(crawler.SurfaceSpeed / crawler.Settings.crawlSpeed) : 0f;
            float stride = crawler != null ? crawler.StridePhase : 0f;
            for (int i = 0; i < legs.Length; i++)
            {
                if (legs[i] == null) continue;
                float side = i % 2 == 0 ? 1f : -1f;

                // Swimming: legs trail behind and flap with each stroke.
                float spread = riding ? 55f : Mathf.Lerp(18f, 10f, SwimEffort);
                float flap = riding ? 0f : pulse * legFlapAngle * Mathf.Lerp(0.4f, 1f, SwimEffort);
                float trail = riding ? 100f : legTrailAngle;
                Quaternion swim = Quaternion.Euler(trail + flap, side * spread, 0f);

                // Crawling: lower pair reaches forward-down, upper pair back-down; diagonal pairs step together.
                bool lower = i < 2;
                float diagonal = (i == 0 || i == 3) ? 0f : 0.5f;
                float step = Mathf.Sin((stride + diagonal) * Mathf.PI * 2f) * legStepAngle * walk01;
                float pitch = (lower ? 62f : 112f) + step;
                float splay = lower ? 55f : 32f;
                Quaternion crawl = Quaternion.AngleAxis(side * splay, Vector3.forward) * Quaternion.Euler(pitch, 0f, 0f);

                Quaternion leg = Quaternion.Slerp(swim, crawl, crawlBlend);
                // Swept straight back, folded in, or kicking about.
                leg = Quaternion.Slerp(leg, Quaternion.Euler(168f, side * 6f, 0f), pose.Sweep);
                leg = Quaternion.Slerp(leg, Quaternion.Euler(lower ? 75f : 105f, side * 14f, 0f), pose.Tuck);
                float t = Time.time * 16f + i * 1.7f;
                leg = Quaternion.Slerp(leg, Quaternion.Euler(105f + 50f * Mathf.Sin(t), side * (40f + 25f * Mathf.Cos(t * 0.8f)), 0f), pose.Flail);
                legs[i].localRotation = leg;
                legs[i].localScale = Vector3.one * Mathf.Lerp(1f, 0.62f, pose.Tuck);
            }
        }

        /// <summary>
        /// Feels how much room there is round the body, so it can squeeze through tight gaps anywhere without each one
        /// being marked: the free distance between opposite sides, here and just ahead, the narrowest counting.
        /// </summary>
        private sealed class TightSpot
        {
            private const float Every = 0.05f, Reach = 2f, Ahead = 0.6f;
            private readonly RaycastHit[] hits = new RaycastHit[16];
            private float nextAt;

            public float Tightness { get; private set; }

            public void Step(float dt, Transform self, Vector3 facing, Vector3 up, bool off)
            {
                if (off) { Tightness = 0f; return; }
                nextAt -= dt;
                if (nextAt > 0f) return;
                nextAt = Every;
                Vector3 f = facing.sqrMagnitude > 1e-4f ? facing.normalized : Vector3.forward;
                Vector3 right = Vector3.Cross(Mathf.Abs(Vector3.Dot(f, up)) > 0.95f ? Vector3.right : up, f).normalized;
                Vector3 above = Vector3.Cross(f, right);
                Vector3 at = self.position;
                float gap = Mathf.Min(Gap(at, right, self), Gap(at, above, self));
                if (Free(at, f, Ahead, self) >= Ahead)
                {
                    at += f * Ahead;
                    gap = Mathf.Min(gap, Mathf.Min(Gap(at, right, self), Gap(at, above, self)));
                }
                Tightness = MotionMath.Tightness(gap);
            }

            /// <summary>Wall to wall along <paramref name="axis"/>; endless unless there's something on both sides.</summary>
            private float Gap(Vector3 at, Vector3 axis, Transform self)
            {
                float a = Free(at, axis, Reach, self);
                if (a >= Reach) return float.MaxValue;
                float b = Free(at, -axis, Reach, self);
                return b >= Reach ? float.MaxValue : a + b;
            }

            private float Free(Vector3 from, Vector3 direction, float reach, Transform self)
            {
                int n = Physics.RaycastNonAlloc(from, direction, hits, reach, ~0, QueryTriggerInteraction.Ignore);
                float d = reach;
                for (int i = 0; i < n; i++)
                    if (!hits[i].collider.transform.IsChildOf(self)) d = Mathf.Min(d, hits[i].distance);
                return d;
            }
        }
    }
}
