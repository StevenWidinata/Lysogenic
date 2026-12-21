using Lysogenic.Audio;
using Lysogenic.Combat;
using Lysogenic.Infection;
using Lysogenic.Progression;
using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>
    /// The killer T cell: calm and precise. It goes from one infected cell to the next (sleeping ones too), checks
    /// each one, and destroys it: no copies, no respawn point. It only recognises cells opened by a spike the body
    /// has learned, so cells you took with a fresh spike are safe from it, and it only fights you while the spike
    /// you're wearing is learned (or after you hit it). Its weak spot is open while it checks a cell: a ram then
    /// stops the check, saves the cell, and turns it on you.
    /// It fights with a <b>precise strike</b> (GDD 6.10): it turns to face you and a thin yellow aiming line locks
    /// on, then it jabs fast and straight along it (in its way, you lose two plates); after the jab it recovers for a
    /// moment with its weak spot open.
    /// </summary>
    public sealed class TCell : ImmuneAgent
    {
        public override Audio.Sfx NoticeSound => Audio.Sfx.TCellNotice;

        [Header("T cell")]
        [SerializeField] private float walkSpeed = 2.6f;
        [SerializeField] private float chaseSpeed = 4.4f;
        [Tooltip("Seconds it spends checking a cell before destroying it.")]
        [SerializeField] private float inspectTime = 3f;
        [SerializeField] private float loseTime = 2.5f;
        [Header("Precise strike")]
        [Tooltip("It starts aiming when you're this close, m.")]
        [SerializeField] private float strikeRange = 6f;
        [Tooltip("Seconds of aiming (the thin line) before it jabs.")]
        [SerializeField] private float aimTime = 1f;
        [Tooltip("Share of the aiming it spends following you; after that the line is fixed.")]
        [SerializeField, Range(0f, 1f)] private float aimShare = 0.6f;
        [SerializeField] private float jabSpeed = 22f;
        [Tooltip("How far a jab goes, m.")]
        [SerializeField] private float jabDistance = 7f;
        [Tooltip("Plates a jab knocks off you.")]
        [SerializeField] private int jabDamage = 2;
        [SerializeField] private float jabPush = 9f;
        [Tooltip("Seconds it recovers after a jab, with its weak spot open.")]
        [SerializeField] private float recoverTime = 1f;
        [Tooltip("The end of the aiming (seconds) when a dash is a perfect dodge.")]
        [SerializeField] private float perfectWindow = 0.3f;

        private HostCell target;
        private float unseenFor;
        private Vector3 aim = Vector3.forward;
        private float jabbed;
        private bool struck;
        private bool provoked;

        protected override int DefaultToughness => 4;
        public override int ExpWorth => 20;

        /// <summary>The infected cell it's heading for or checking.</summary>
        public HostCell Target => target;
        /// <summary>0..1 while it checks a cell.</summary>
        public float InspectProgress => State == Mode.Inspect ? Mathf.Clamp01(ModeTime / inspectTime) : 0f;
        /// <summary>It fights you: the spike you're wearing is learned, or you hit it and it hasn't lost you yet.</summary>
        public bool Hostile => provoked || PlayerSpikeLearned();
        /// <summary>When your ram last stopped it checking one of your cells.</summary>
        public float SavedCellAt { get; private set; } = -100f;
        public float AimTime => aimTime;
        public override Vector3? Prey => State == Mode.Inspect && target != null ? target.transform.position : base.Prey;
        public override bool WeakSpotOpen => (State == Mode.Inspect || IsRecovering) && !IsPopped;
        public override Vector3 AttackDirection => aim;
        public override float AttackLength => jabDistance;
        public override float WarnProgress => IsWarning ? Mathf.Clamp01(ModeTime / aimTime) : 0f;
        public override bool AimLocked => IsWarning && CombatMath.AimLocked(ModeTime, aimTime, aimShare);
        /// <summary>Thinner than the neutrophil's: it's precise.</summary>
        public override float AimLineWidth => AimLocked ? 0.12f : 0.05f;
        protected override bool CaresAboutPlayer => Hostile;

        /// <summary>Tests and tuning: the strike's timings.</summary>
        public void ConfigureStrike(float range, float aiming, float distance, float recover)
        {
            strikeRange = range;
            aimTime = aiming;
            jabDistance = distance;
            recoverTime = recover;
        }

        public override bool ThreatensPerfectDodge(Vector3 at)
        {
            if (IsWarning) return CombatMath.InPerfectWindow(ModeTime, aimTime, perfectWindow) && OnTheLine(at, 2f);
            if (IsStriking) return (at - transform.position).sqrMagnitude < 4f * 4f && OnTheLine(at, 1.5f);
            return false;
        }

        private bool OnTheLine(Vector3 at, float slack) =>
            CombatMath.OnLine(transform.position, aim, jabDistance, bodyRadius, at, slack);

        protected override void OnRammed()
        {
            // You started it: it fights back whatever spike you wear, until it loses you.
            provoked = true;
            if (State == Mode.Inspect)
            {
                // The check stops (it starts again from nothing later): the cell is saved, for now.
                SavedCellAt = Time.time;
                SetMode(Mode.Search);
            }
        }

        protected override void Think(float dt)
        {
            // Calm again (it lost you, or you were popped): it goes back to only caring about learned spikes.
            if (State == Mode.Patrol || State == Mode.Inspect) provoked = false;

            switch (State)
            {
                case Mode.Windup: Aim(dt); return;
                case Mode.Lunge: Jab(dt); return;
                case Mode.Stall: Recover(dt); return;
                case Mode.Rest:
                    Stop(dt);
                    if (ModeTime > 2f) SetMode(Mode.Patrol);
                    return;
            }

            if (Awareness >= 1f && SeesPlayer && Hostile && State != Mode.Chase) { SetMode(Mode.Chase); unseenFor = 0f; }

            if (State == Mode.Chase)
            {
                // You swapped to a spike it doesn't know (and never hit it): you're nothing to it now.
                if (!Hostile)
                {
                    Awareness = 0f;
                    SetMode(Mode.Patrol);
                    return;
                }
                unseenFor = SeesPlayer ? 0f : unseenFor + dt;
                ImmuneTarget player = ImmuneTarget.Current;
                if (SeesPlayer && player != null && (player.transform.position - transform.position).sqrMagnitude < Sq(strikeRange))
                {
                    StartAiming(player.transform.position);
                    return;
                }
                MoveToward(Interest, chaseSpeed, dt, 0.3f);
                if (TryCatch()) return;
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
                    TryCatch();
                    if (ModeTime >= inspectTime)
                    {
                        if (target.ClearOut()) Sound.PlayNear(Sfx.Swallowed, target.transform.position, 0.4f);
                        target = null;
                        // A calm pause after each one (and a moment for you, if you were inside).
                        SetMode(Mode.Rest);
                    }
                    break;

                case Mode.Investigate:
                    // Noise: go and look, but a known infected cell is the real job.
                    if (target != null) { SetMode(Mode.Patrol); break; }
                    MoveToward(Interest, walkSpeed * 1.3f, dt);
                    TryCatch();
                    if ((Interest - transform.position).sqrMagnitude < Sq(2f + bodyRadius) || ModeTime > 10f) SetMode(Mode.Patrol);
                    break;

                default:
                    if (target == null)
                    {
                        // Nothing to do: hold still and look around slowly.
                        Stop(dt);
                        Face(Quaternion.Euler(0f, 25f * dt, 0f) * Forward, dt, 20f);
                        TryCatch();
                        break;
                    }
                    Vector3 at = target.ExitPoint;
                    MoveToward(at, walkSpeed, dt, 1f);
                    TryCatch();
                    if ((at - transform.position).sqrMagnitude < Sq(1.2f + bodyRadius)) SetMode(Mode.Inspect);
                    break;
            }
        }

        protected override void OnCaughtPlayer() => SetMode(Mode.Rest);

        private void StartAiming(Vector3 at)
        {
            Vector3 to = at - transform.position;
            aim = to.sqrMagnitude > 1e-4f ? to.normalized : Forward;
            SetMode(Mode.Windup);
            Sound.PlayNear(Sfx.Warn, transform.position, 0.5f, 30f);
        }

        /// <summary>Beat one: it turns to face you and the thin line follows you, then it's set.</summary>
        private void Aim(float dt)
        {
            Stop(dt);
            ImmuneTarget player = ImmuneTarget.Current;
            if (!AimLocked && player != null && player.Visibility > 0f)
            {
                Vector3 to = player.transform.position - transform.position;
                if (to.sqrMagnitude > 1e-4f) aim = to.normalized;
            }
            Face(aim, dt, 14f);
            if (ModeTime < aimTime) return;
            jabbed = 0f;
            struck = false;
            SetMode(Mode.Lunge);
            Sound.PlayNear(Sfx.Ram, transform.position, 0.6f, 30f);
        }

        /// <summary>Beat two: one fast, straight jab along the line. In its way, you lose two plates.</summary>
        private void Jab(float dt)
        {
            transform.rotation = Quaternion.LookRotation(aim, Vector3.up);
            float step = jabSpeed * dt;
            float moved = SlideBy(aim * step);
            jabbed += step;
            ImmuneTarget player = ImmuneTarget.Current;
            if (!struck && player != null
                && (player.transform.position - transform.position).sqrMagnitude <= Sq(bodyRadius + player.Radius + 0.15f)
                && player.Strike(jabDamage, ScanName, transform.position, jabPush))
            {
                struck = true;
                Sound.Play(Sfx.Hurt, 0.8f);
            }
            if (jabbed >= jabDistance || moved < step * 0.3f) SetMode(Mode.Stall);
        }

        /// <summary>Beat three: a short recovery with its weak spot open.</summary>
        private void Recover(float dt)
        {
            Stop(dt);
            if (ModeTime < recoverTime) return;
            // Still after you (it gives up in the chase if it can't find you); else back to its rounds.
            if (Hostile) { SetMode(Mode.Chase); unseenFor = 0f; }
            else SetMode(Mode.Patrol);
        }

        private static bool PlayerSpikeLearned()
        {
            BodyClock clock = BodyClock.Current;
            ImmuneTarget player = ImmuneTarget.Current;
            if (clock == null || player == null) return false;
            // T cells hunt infected cells and the viruses that open them; the bacterium has neither (decided 2026-12-10).
            if (PlayerSpecies.BuildsColonies) return false;
            ReceptorShape spike = player.Docker != null ? player.Docker.Spike : ReceptorShape.Wedge;
            return Disguise.Recognises(clock.Memory, spike);
        }

        private bool Recognises(HostCell c)
        {
            if (c.State != HostCell.CellState.Occupied && c.State != HostCell.CellState.Sleeping) return false;
            if (Zone != null && c.Zone != Zone) return false;
            BodyClock clock = BodyClock.Current;
            // While New shape is on, the cells you opened don't look like yours either.
            return clock != null && Disguise.Recognises(clock.Memory, c.InfectedWith);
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
