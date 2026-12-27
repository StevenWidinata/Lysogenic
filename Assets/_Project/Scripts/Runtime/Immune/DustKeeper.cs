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
    public sealed class DustKeeper : Boss, IFlowSource
    {
        public const string Id = "dust-keeper";

        [Tooltip("Seconds its lunge warns for.")]
        [SerializeField] private float warnTime = 1.2f;
        [SerializeField, Range(0f, 1f)] private float aimShare = 0.6f;
        [Header("Stages 2 and 3 (17.3)")]
        [SerializeField] private ShockRing ring;
        [Tooltip("Blobs on its wall, shown as the stages need them (MucusFor). Built inactive.")]
        [SerializeField] private MucusPatch[] mucus = new MucusPatch[0];
        [Tooltip("How far it lurches at the wall when it slams, m.")]
        [SerializeField] private float slamLurch = 3f;

        public const string SlamSource = "the dust keeper's slam";

        /// <summary>The dust keeper, if it's the boss here.</summary>
        public static new DustKeeper Current => Boss.Current as DustKeeper;

        private DustKeeperMath.Move move;
        private Vector3 slamDir = Vector3.up;
        private float pull;
        private BodyRhythm sped;

        public override string SaveId => Id;
        public override string Title => "The dust keeper";
        public override int RewardMaterial => DustKeeperMath.RewardMaterial;
        public override string NotebookPage => NotebookCatalog.DustKeeperPage;
        public override string AfterBeaten => "The cough can come now.";
        public override DustKeeperMath.Move Pose => move;
        protected override bool TurnsBackInStall => move == DustKeeperMath.Move.Slam;

        /// <summary>Only the lunge draws a line (the slam marks the wall, the breath shows on its body).</summary>
        public override float AttackLength => move == DustKeeperMath.Move.Lunge ? lungeDistance : 0f;
        public override float WarnProgress => IsWarning ? Mathf.Clamp01(ModeTime / WarnTime) : 0f;
        public override bool AimLocked => IsWarning && move == DustKeeperMath.Move.Lunge && CombatMath.AimLocked(ModeTime, warnTime, aimShare);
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

        /// <summary>The arena's slam ring and mucus blobs (the builder, and tests).</summary>
        public void ConfigureArena(ShockRing shockRing, MucusPatch[] blobs)
        {
            ring = shockRing;
            mucus = blobs ?? new MucusPatch[0];
        }

        /// <summary>Tests and tuning: the attack's timings.</summary>
        public void ConfigureLunge(float range, float warning, float distance, float stall)
        {
            lungeRange = range;
            warnTime = warning;
            lungeDistance = distance;
            stallTime = stall;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            FlowField.Register(this);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            FlowField.Unregister(this);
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
            SpeedBreathing(live && PlayerInArena ? DustKeeperMath.BreathSpeed(Stage) : 1f);
            int want = live ? DustKeeperMath.MucusFor(Stage) : 0;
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

        /// <summary>A slam it was warning of is called off.</summary>
        protected override void CallOff()
        {
            if (ring != null && ring.Warning) ring.Stop();
        }

        public override string MoveHint()
        {
            if (IsBeaten) return null;
            if (move == DustKeeperMath.Move.Slam && (IsWarning || IsSlamming))
                return IsWarning ? "<b>It's rearing back to slam the wall: get off the wall!</b>" : "<b>Shock ring! Stay off the wall.</b>";
            if (move == DustKeeperMath.Move.Breath && (IsWarning || IsBreathing))
                return IsWarning ? "<b>It's drawing a big breath: get ready to swim away, or grip a wall.</b>" : "<b>Big breath! Swim away from it, or hold on to a wall.</b>";
            return null;
        }

        /// <summary>The next move in this stage's order (17.3).</summary>
        protected override void PickMove(int index)
        {
            move = DustKeeperMath.MoveFor(Stage, index);
            if (move == DustKeeperMath.Move.Slam)
            {
                // It slams the wall nearest it (towards you if it's right in the middle).
                Vector3 off = transform.position - ArenaCentre;
                slamDir = off.sqrMagnitude > 1f ? off.normalized : aim;
                if (ring != null) ring.Warn(slamDir);
            }
        }

        /// <summary>Beat one: it stops and warns. The lunge aims at you, then the line is set.</summary>
        protected override void Warn(float dt)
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
                Sound.PlayNear(Sfx.Slam, transform.position, 1f, 70f);
                return;
            }

            if ((move == DustKeeperMath.Move.Breath || !AimLocked) && player != null && player.Visibility > 0f)
            {
                AimAt(player.transform.position);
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
                Sound.PlayNear(Sfx.BigBreath, transform.position, 1f, 70f);
                return;
            }

            if (ModeTime < warnTime) return;
            StartLunge();
        }

        private static bool Inhaling()
        {
            BodyRhythm r = BodyRhythm.Current;
            return r == null || r.Still || r.BreathOverridden || r.IsInhaling;
        }

        /// <summary>Beat two: whichever move it warned of.</summary>
        protected override void Strike(float dt)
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
            StartStall();
        }

        /// <summary>The big breath: it holds still and pulls (see <see cref="TrySample"/>). Reaching its mouth swallows you.</summary>
        private void Breathe(float dt)
        {
            Stop(dt);
            ImmuneTarget player = ImmuneTarget.Current;
            if (player != null && player.Visibility > 0f) Face(player.transform.position - transform.position, dt, 3f);
            if (TryCatch(0.6f)) return;
            if (ModeTime < DustKeeperMath.BreathTime) return;
            StartStall();
        }
    }
}
