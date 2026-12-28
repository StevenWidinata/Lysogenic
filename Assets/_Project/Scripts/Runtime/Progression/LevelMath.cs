using Lysogenic.Combat;
using UnityEngine;

namespace Lysogenic.Progression
{
    /// <summary>
    /// Pure maths for exp and levels (GDD 6.11), unit-tested. A level raises a little of everything (speed, ram
    /// shove and daze, plate regrowth), adds a point of ram damage every few levels and a shell plate at set levels
    /// (5 up to 8). Starting numbers, tuned in playtests.
    /// </summary>
    public static class LevelMath
    {
        /// <summary>The highest level (a placeholder until the whole campaign is laid out).</summary>
        public const int MaxLevel = 30;
        /// <summary>The level the heart gate asks for (decided 2026-12-09).</summary>
        public const int HeartGateLevel = 5;
        /// <summary>The level the stomach gate asks for (26.1, a starting number).</summary>
        public const int StomachGateLevel = 7;
        /// <summary>The level the intestines' gate asks for (27.1, a starting number).</summary>
        public const int IntestinesGateLevel = 9;
        /// <summary>The level the liver's gate asks for (28.1, a starting number).</summary>
        public const int LiverGateLevel = 11;
        /// <summary>The level the kidneys' gate asks for (29.1, a starting number).</summary>
        public const int KidneysGateLevel = 13;
        /// <summary>The level the brain's gate asks for (30.1, a starting number).</summary>
        public const int BrainGateLevel = 15;
        /// <summary>Levels that each add a shell plate: 5 at the start, 8 at the most.</summary>
        public static readonly int[] PlateLevels = { 3, 6, 10 };
        /// <summary>Every this many levels, rams do one more damage.</summary>
        public const int LevelsPerRamDamage = 5;

        /// <summary>Sneaking pays a little (about a fifth of a fight): getting into a cell, you or your copies.</summary>
        public const int ExpForInfection = 2;
        /// <summary>Slipping past an immune cell that never noticed you, once per cell per visit.</summary>
        public const int ExpForSlipPast = 3;

        public const float SpeedPerLevel = 0.02f;
        public const float RegrowPerLevel = 0.05f;
        public const float RamPushPerLevel = 0.04f;

        /// <summary>Exp from level <paramref name="level"/> to the next: 20, 30, 40...</summary>
        public static int ExpToNext(int level) => 10 + 10 * Mathf.Max(1, level);

        /// <summary>Total exp needed to reach <paramref name="level"/> (0 for level 1; 140 for level 5).</summary>
        public static int TotalFor(int level)
        {
            int n = Mathf.Clamp(level, 1, MaxLevel) - 1;
            return 10 * n + 5 * n * (n + 1);
        }

        /// <summary>The level <paramref name="exp"/> total exp reaches.</summary>
        public static int LevelFor(int exp)
        {
            int level = 1;
            while (level < MaxLevel && exp >= TotalFor(level + 1)) level++;
            return level;
        }

        /// <summary>0..1 of the way from this level to the next (1 at the top level).</summary>
        public static float Progress(int exp)
        {
            int level = LevelFor(exp);
            if (level >= MaxLevel) return 1f;
            return Mathf.Clamp01((exp - TotalFor(level)) / (float)ExpToNext(level));
        }

        /// <summary>Shell plates levels add on top of the 5 you start with.</summary>
        public static int ExtraPlates(int level)
        {
            int n = 0;
            foreach (int at in PlateLevels) if (level >= at) n++;
            return n;
        }

        public static float SpeedFactor(int level) => 1f + SpeedPerLevel * (Mathf.Max(1, level) - 1);
        public static float RegrowFactor(int level) => 1f + RegrowPerLevel * (Mathf.Max(1, level) - 1);

        /// <summary>A ram at <paramref name="level"/>: a little more shove and daze each level, a point of damage every few.</summary>
        public static RamStats Ram(RamStats basic, int level)
        {
            int l = Mathf.Max(1, level);
            float push = 1f + RamPushPerLevel * (l - 1);
            return new RamStats(basic.Damage + l / LevelsPerRamDamage, basic.Knockback * push, basic.Stun * push, basic.Spread);
        }

        /// <summary>
        /// Exp for popping an immune cell worth <paramref name="worth"/> that you've already popped
        /// <paramref name="timesBefore"/> times at its post this visit: full, then half, then nothing.
        /// </summary>
        public static int PopReward(int worth, int timesBefore) => timesBefore switch
        {
            <= 0 => Mathf.Max(0, worth),
            1 => Mathf.Max(0, worth) / 2,
            _ => 0,
        };
    }
}
