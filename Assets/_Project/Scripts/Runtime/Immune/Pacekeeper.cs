using Lysogenic.Audio;
using Lysogenic.Body;
using Lysogenic.Infection;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>
    /// The heart boss (Phase 25.3, decided 2026-12-25, GDD 6.12): a macrophage that lives on the heart's wiring, in its
    /// own round room under the left ventricle. While you're in there it sets the beat, faster with every stage, and it
    /// only ever strikes on a lub, so you can hear every attack coming:
    /// <list type="bullet">
    /// <item><b>Lunge</b> (every stage): a line shows where; it goes on the second lub.</item>
    /// <item><b>Wave</b> (stage 2 on): it swells for three lubs, then a <see cref="PressureWave"/> goes through the
    /// blood. Hold on to a wall and it passes over you.</item>
    /// <item><b>Skip</b> (stage 3): a lunge, but the heart misses a beat right before, so a dash on the beat you
    /// expected is a beat too early.</item>
    /// </list>
    /// Its health, stages, glowing nucleus and what each kit can do to it are every boss's (<see cref="Boss"/>).
    /// </summary>
    public sealed class Pacekeeper : Boss
    {
        public const string Id = "pacekeeper";
        public const string WaveSource = "the Pacekeeper's wave";
        /// <summary>With no heartbeat to follow (a test room, the rhythm frozen), it strikes after this long.</summary>
        private const float NoBeatWarn = 2f;

        [Header("Pacekeeper")]
        [SerializeField] private PressureWave wave;

        private PacekeeperMath.Move move;
        private BodyRhythm paced;
        private int beatsLeft;
        private float warnLength = 1f;

        /// <summary>The Pacekeeper, if it's the boss here.</summary>
        public static new Pacekeeper Current => Boss.Current as Pacekeeper;

        public override string SaveId => Id;
        public override string Title => "The Pacekeeper";
        public override string Name => "the Pacekeeper";
        public override int RewardMaterial => PacekeeperMath.RewardMaterial;
        public override string NotebookPage => NotebookCatalog.PacekeeperPage;
        public override string AfterBeaten => "The heart settles back to its own beat.";
        public override DustKeeperMath.Move Pose => move == PacekeeperMath.Move.Wave ? DustKeeperMath.Move.Breath : DustKeeperMath.Move.Lunge;

        public PacekeeperMath.Move CurrentMove => move;
        public PressureWave Wave => wave;
        /// <summary>Lubs still to come before it strikes, counting a skipped one.</summary>
        public int BeatsLeft => IsWarning ? beatsLeft : 0;
        private bool Lunges => move != PacekeeperMath.Move.Wave;

        /// <summary>Seconds until it strikes, by the beat as it's going now.</summary>
        public float TimeLeft
        {
            get
            {
                if (!IsWarning) return 0f;
                BodyRhythm r = Rhythm;
                return r == null ? Mathf.Max(0f, NoBeatWarn - ModeTime) : PacekeeperMath.TimeLeft(beatsLeft, r.HeartPhase, BeatSeconds);
            }
        }

        private static BodyRhythm Rhythm => BodyRhythm.Current != null && !BodyRhythm.Current.Still ? BodyRhythm.Current : null;
        private static float BeatSeconds => 60f / Mathf.Max(30f, Rhythm != null ? Rhythm.HeartRate : 72f);

        public override float AttackLength => Lunges ? lungeDistance : 0f;
        public override float WarnProgress => IsWarning ? Mathf.Clamp01(1f - TimeLeft / warnLength) : 0f;
        public override bool AimLocked => IsWarning && Lunges && TimeLeft <= PacekeeperMath.LockBeats * BeatSeconds;
        /// <summary>It swells with every beat, and holds its breath for the wave.</summary>
        public override float LookSwell => 1f + 0.05f * BodyRhythm.SampleCurrent(RhythmChannel.HeartPulse)
            + (IsWarning && !Lunges ? 0.16f * WarnProgress : 0f);

        /// <summary>The arena's wave (the builder, and tests).</summary>
        public void ConfigureArena(PressureWave arenaWave) => wave = arenaWave;

        /// <summary>Tests and tuning: how near it starts to warn, how far it lunges and how long it stalls.</summary>
        public void ConfigureLunge(float range, float distance, float stall)
        {
            lungeRange = range;
            lungeDistance = distance;
            stallTime = stall;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            Pace(null);
            if (wave != null) wave.Stop();
        }

        /// <summary>It sets the heart's pace while you're in its room, and lets go when you leave or beat it.</summary>
        private void LateUpdate()
        {
            Pace(!IsPopped && PlayerInArena ? BodyRhythm.Current : null);
            if (IsPopped && wave != null && wave.Running) wave.Stop();
        }

        private void Pace(BodyRhythm r)
        {
            if (paced != r)
            {
                if (paced != null)
                {
                    paced.ClearModifier(this);
                    paced.Beat -= CountBeat;
                    paced.BeatSkipped -= CountBeat;
                }
                paced = r;
                if (paced != null)
                {
                    paced.Beat += CountBeat;
                    paced.BeatSkipped += CountBeat;
                }
            }
            if (paced != null) paced.SetModifier(this, PacekeeperMath.HeartSpeed(Stage), 1f);
        }

        private void CountBeat()
        {
            if (!IsWarning) return;
            beatsLeft = Mathf.Max(0, beatsLeft - 1);
            // The beat before the strike is the one that goes missing.
            if (move == PacekeeperMath.Move.Skip && beatsLeft == 2 && paced != null) paced.SkipNextBeat();
        }

        protected override void PickMove(int index)
        {
            Pace(BodyRhythm.Current);
            move = PacekeeperMath.MoveFor(Stage, index);
            BodyRhythm r = Rhythm;
            float phase = r != null ? r.HeartPhase : 0f;
            beatsLeft = PacekeeperMath.BeatsToCount(move, phase);
            // For the skip that's one ordinary lub, the missing one, then the strike.
            warnLength = r != null ? Mathf.Max(0.1f, PacekeeperMath.TimeLeft(beatsLeft, phase, BeatSeconds)) : NoBeatWarn;
        }

        protected override void CallOff() => beatsLeft = 0;

        protected override void Warn(float dt)
        {
            Stop(dt);
            ImmuneTarget player = ImmuneTarget.Current;
            if (!AimLocked && player != null && player.Visibility > 0f) AimAt(player.transform.position);
            Face(aim, dt, 10f);
            if (Rhythm != null ? beatsLeft > 0 : ModeTime < NoBeatWarn) return;
            if (Lunges) { StartLunge(); return; }
            if (wave != null) wave.Run(transform.position, WaveSource);
            SetMode(Mode.Lunge);
            Sound.PlayNear(Sfx.Slam, transform.position, 1f, 70f);
        }

        protected override void Strike(float dt)
        {
            if (Lunges) { LungeAlong(dt); return; }
            // The wave is the attack: it holds still until it has crossed the room.
            Stop(dt);
            if (wave == null || !wave.Running) StartStall();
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
            if (!Lunges && IsWarning) return "<b>It's swelling with the beat: grip a wall before the wave!</b>";
            if (!Lunges && IsStriking) return "<b>Wave! Hold on to the wall.</b>";
            if (move == PacekeeperMath.Move.Skip && IsWarning) return "<b>It's about to skip a beat: wait for the thump after the gap, then dash.</b>";
            return null;
        }
    }
}
