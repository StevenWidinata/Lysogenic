using Lysogenic.Audio;
using Lysogenic.Infection;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>
    /// The stomach boss (Phase 26.3, GDD 6.12): a mast cell stuffed with histamine, the signal that tells a real stomach
    /// to make acid. It has a round room of its own off the stomach's body, and while you're in there the acid answers to
    /// it instead of to the clock:
    /// <list type="bullet">
    /// <item><b>Lunge</b> (every stage): a line shows where.</item>
    /// <item><b>Flare</b> (stage 2 on): it swells, then the acid comes up past the middle of the room. Get above it, or
    /// under a coat of mucus, until it drains.</item>
    /// <item><b>Flood</b> (stage 3): the acid comes up while it's still warning, and then it lunges.</item>
    /// </list>
    /// Its health, stages, glowing nucleus and what each kit can do to it are every boss's (<see cref="Boss"/>).
    /// </summary>
    public sealed class Grumbler : Boss
    {
        public const string Id = "grumbler";

        private GrumblerMath.Move move;
        private AcidTide driven;
        private bool acidUp;
        private float flareLeft, stallNormally = -1f;

        /// <summary>The Grumbler, if it's the boss here.</summary>
        public static new Grumbler Current => Boss.Current as Grumbler;

        public override string SaveId => Id;
        public override string Title => "The Grumbler";
        public override string Name => "the Grumbler";
        public override int RewardMaterial => GrumblerMath.RewardMaterial;
        public override string NotebookPage => NotebookCatalog.GrumblerPage;
        public override string AfterBeaten => "The acid goes back to its own hours.";
        public override DustKeeperMath.Move Pose => move == GrumblerMath.Move.Flare ? DustKeeperMath.Move.Breath : DustKeeperMath.Move.Lunge;

        public GrumblerMath.Move CurrentMove => move;
        /// <summary>It has the acid up now.</summary>
        public bool AcidUp => acidUp;
        private bool Lunges => move != GrumblerMath.Move.Flare;

        /// <summary>Seconds until it strikes.</summary>
        public float TimeLeft => IsWarning ? Mathf.Max(0f, GrumblerMath.WarnSeconds(move) - ModeTime) : 0f;

        public override float AttackLength => Lunges ? lungeDistance : 0f;
        public override float WarnProgress => IsWarning ? Mathf.Clamp01(ModeTime / GrumblerMath.WarnSeconds(move)) : 0f;
        public override bool AimLocked => IsWarning && Lunges && TimeLeft <= GrumblerMath.LockSeconds;
        /// <summary>It swells up with temper before the acid comes.</summary>
        public override float LookSwell => 1f + (IsWarning && move != GrumblerMath.Move.Lunge ? 0.18f * WarnProgress : 0f);

        /// <summary>Tests and tuning: how near it starts to warn, how far it lunges and how long it stalls.</summary>
        public void ConfigureLunge(float range, float distance, float stall)
        {
            lungeRange = range;
            lungeDistance = distance;
            stallTime = stallNormally = stall;
        }

        /// <summary>Where the acid is in its room when it's down or up, in the world.</summary>
        public float AcidHeight(bool up) => ArenaCentre.y + ArenaRadius * GrumblerMath.Level(Stage, up);

        protected override void OnDisable()
        {
            base.OnDisable();
            Drive(null);
        }

        /// <summary>The acid is its while you're in its room, and goes back to the clock when you leave or beat it.</summary>
        private void LateUpdate()
        {
            if (!IsWarning && !IsStriking) acidUp = false;
            Drive(!IsPopped && PlayerInArena ? AcidTide.Current : null);
        }

        private void Drive(AcidTide acid)
        {
            if (driven != null && driven != acid) driven.LetGo();
            driven = acid;
            if (driven != null) driven.Drive(AcidHeight(acidUp), acidUp ? GrumblerMath.RiseSpeed : GrumblerMath.DrainSpeed);
        }

        protected override void PickMove(int index)
        {
            if (stallNormally < 0f) stallNormally = stallTime;
            move = GrumblerMath.MoveFor(Stage, index);
            stallTime = stallNormally + (move == GrumblerMath.Move.Lunge ? 0f : GrumblerMath.DrainSeconds);
        }

        protected override void CallOff() => acidUp = false;

        protected override void Warn(float dt)
        {
            Stop(dt);
            ImmuneTarget player = ImmuneTarget.Current;
            if (!AimLocked && player != null && player.Visibility > 0f) AimAt(player.transform.position);
            Face(aim, dt, 10f);
            if (move == GrumblerMath.Move.Flood && !acidUp) BringItUp();
            if (TimeLeft > 0f) return;
            if (Lunges) { StartLunge(); return; }
            BringItUp();
            flareLeft = GrumblerMath.FlareSeconds;
            SetMode(Mode.Lunge);
        }

        private void BringItUp()
        {
            acidUp = true;
            Sound.PlayNear(Sfx.Slam, transform.position, 1f, 70f);
        }

        protected override void Strike(float dt)
        {
            if (Lunges) { LungeAlong(dt); return; }
            // The acid is the attack: it holds still until it's had its say.
            Stop(dt);
            flareLeft -= dt;
            if (flareLeft <= 0f) StartStall();
        }

        public override bool ThreatensPerfectDodge(Vector3 at)
        {
            if (!Lunges) return false;
            if (IsWarning) return TimeLeft <= perfectWindow && OnTheLine(at, 3f);
            if (IsStriking) return (at - transform.position).sqrMagnitude < Sq(bodyRadius + 3f) && OnTheLine(at, 2.5f);
            return false;
        }

        public override string MoveHint()
        {
            if (IsBeaten) return null;
            if (move == GrumblerMath.Move.Flare && IsWarning) return "<b>It's losing its temper: get to the top of the room!</b>";
            if (move == GrumblerMath.Move.Flare && IsStriking) return "<b>Stay above the acid, or hide in the mucus, until it drains.</b>";
            if (move == GrumblerMath.Move.Flood && IsWarning) return "<b>The acid's coming, and so is it: climb, then dodge.</b>";
            return null;
        }
    }
}
