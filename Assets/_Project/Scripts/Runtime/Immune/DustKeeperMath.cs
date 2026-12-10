using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>
    /// The lungs boss's numbers (decided 2026-12-10, GDD 6.12; starting values, tuned in playtests). 18 health in three
    /// stages of 6. Only a hit on its glowing nucleus hurts: a ram's damage doubled, so 2 for a plain ram. Each of the
    /// arena's six cells taken unseen knocks off a ninth (2), so all six leave only the last stage.
    /// </summary>
    public static class DustKeeperMath
    {
        public const int Health = 18, Stages = 3, PerStage = Health / Stages;
        /// <summary>What an arena cell taken (or colony planted) unseen knocks off: a ninth.</summary>
        public const int SneakDamage = Health / 9;
        public const int RewardExp = 60, RewardMaterial = 8;

        /// <summary>The stage it's in at <paramref name="health"/>: 1 from full to two thirds, 2 to one third, then 3.</summary>
        public static int StageFor(int health) =>
            health <= 0 ? Stages : Mathf.Clamp(Stages - (health - 1) / PerStage, 1, Stages);

        /// <summary>Its health at the top of <paramref name="stage"/>: 18, 12 or 6.</summary>
        public static int StageTop(int stage) => (Stages - Mathf.Clamp(stage, 1, Stages) + 1) * PerStage;

        /// <summary>Where it heals to when you leave or are popped: the top of the stage you reached.</summary>
        public static int HealTo(int health) => health <= 0 ? 0 : StageTop(StageFor(health));

        // ---- Phase 17.3 (decided 2026-12-10): the slam, the big breath and the arena getting harder ----

        /// <summary>Its moves, in the order each stage uses them.</summary>
        public enum Move { Lunge, Slam, Breath }

        private static readonly Move[][] Patterns =
        {
            new[] { Move.Lunge },
            new[] { Move.Lunge, Move.Slam },
            new[] { Move.Lunge, Move.Slam, Move.Breath },
        };

        /// <summary>
        /// Its <paramref name="index"/>th attack (from 0) in <paramref name="stage"/>: stage 1 lunges only, stage 2
        /// alternates lunge and slam, stage 3 goes lunge, slam, big breath.
        /// </summary>
        public static Move MoveFor(int stage, int index)
        {
            Move[] p = Patterns[Mathf.Clamp(stage, 1, Stages) - 1];
            return p[Mathf.Abs(index) % p.Length];
        }

        /// <summary>The slam: it rears back for this long (the wall glows where it'll hit), then the ring runs.</summary>
        public const float SlamWarn = 1.2f;
        /// <summary>Seconds the shock ring takes to run from where it hit to the far side of the arena.</summary>
        public const float RingTime = 2f;
        /// <summary>How wide the ring's band is, degrees of the arena's wall (about 3.8 m on its 18 m wall).</summary>
        public const float RingBand = 12f;
        /// <summary>Plates the slam knocks off someone crawling in the ring (a neutrophil's lunge costs 1).</summary>
        public const int SlamPlates = 1;

        /// <summary>Where the ring's front is <paramref name="seconds"/> after the slam, in degrees from where it hit (0 to 180).</summary>
        public static float RingFront(float seconds) => 180f * Mathf.Clamp01(seconds / RingTime);

        /// <summary>Something <paramref name="angle"/> degrees from where it hit is in the ring's band when the front is at <paramref name="front"/>.</summary>
        public static bool InRing(float angle, float front) => angle <= front && angle >= front - RingBand;

        /// <summary>The big breath: it pulls for this long, starting on an inhale.</summary>
        public const float BreathTime = 3f;
        /// <summary>A short warning (mouth opening) before the breath, which then waits for an inhale.</summary>
        public const float BreathWarn = 1.2f;
        /// <summary>The longest it waits for an inhale before breathing anyway (a held breath, a cough).</summary>
        public const float BreathWaitMax = 6f;
        /// <summary>The pull as a share of your top swim speed: swimming straight away (or dashing) escapes, drifting doesn't.</summary>
        public const float BreathPullShare = 0.8f;

        /// <summary>How fast the big breath pulls someone whose top swim speed is <paramref name="topSwimSpeed"/>, m/s.</summary>
        public static float BreathPull(float topSwimSpeed) => Mathf.Max(0f, topSwimSpeed) * BreathPullShare;

        /// <summary>How much faster the arena breathes in <paramref name="stage"/>, while you're in it: 1, 1.3, 1.6.</summary>
        public static float BreathSpeed(int stage) => Mathf.Clamp(stage, 1, Stages) switch { 2 => 1.3f, 3 => 1.6f, _ => 1f };

        /// <summary>Mucus blobs on its wall in <paramref name="stage"/>: none, 2, then 4. They stay until it's beaten.</summary>
        public static int MucusFor(int stage) => Mathf.Clamp(stage, 1, Stages) switch { 2 => 2, 3 => 4, _ => 0 };
        public const int MaxMucus = 4;

        // ---- Phase 17.4 (decided 2026-12-10): a job for every kit ----

        /// <summary>
        /// Sneaks (arena cells taken and colonies planted while it isn't hunting you) that weaken it, cells and colonies
        /// together: 6 ninths, which leave exactly the last stage.
        /// </summary>
        public const int SneakCap = 6;

        /// <summary>Copy hits within <see cref="SwarmWindow"/> seconds that make it stop and stall (its nucleus open).</summary>
        public const int SwarmHits = 6;
        public const float SwarmWindow = 3f;

        /// <summary>A copy's hit at <paramref name="hitAt"/> still counts towards a swarm at <paramref name="now"/>.</summary>
        public static bool InSwarmWindow(float hitAt, float now) => now - hitAt <= SwarmWindow;

        /// <summary>Whether another sneak can weaken it after <paramref name="sneaks"/> so far.</summary>
        public static bool CanSneak(int sneaks) => sneaks < SneakCap;
    }
}
