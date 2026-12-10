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
    }
}
