using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>
    /// The kidneys' boss's numbers (Phase 29.3; starting values). Health, stages and the jobs of each kit are the dust
    /// keeper's (<see cref="DustKeeperMath"/>); its own is the sift, waves that only spare one size each.
    /// </summary>
    public static class SifterMath
    {
        /// <summary>Lunge: along a line. Sift: one wave after another through the whole room, in the order it showed you.</summary>
        public enum Move { Lunge, Sift }

        private static readonly Move[][] Patterns =
        {
            new[] { Move.Lunge, Move.Lunge, Move.Sift },
            new[] { Move.Lunge, Move.Sift },
            new[] { Move.Sift, Move.Lunge },
        };

        private static readonly Size[][][] Orders =
        {
            new[] { new[] { Size.Small }, new[] { Size.Big } },
            new[] { new[] { Size.Small, Size.Big }, new[] { Size.Big, Size.Big }, new[] { Size.Big, Size.Small } },
            new[] { new[] { Size.Small, Size.Big, Size.Small }, new[] { Size.Big, Size.Big, Size.Small }, new[] { Size.Small, Size.Small, Size.Big } },
        };

        /// <summary>The most waves in one sift.</summary>
        public const int MostWaves = 3;
        public const int RewardMaterial = 18;

        /// <summary>Its <paramref name="index"/>th attack (from 0) in <paramref name="stage"/>.</summary>
        public static Move MoveFor(int stage, int index)
        {
            Move[] p = Patterns[Mathf.Clamp(stage, 1, Patterns.Length) - 1];
            return p[Mathf.Abs(index) % p.Length];
        }

        /// <summary>The sizes the waves of its <paramref name="n"/>th sift spare, in order: as many waves as the stage.</summary>
        public static Size[] OrderFor(int stage, int n)
        {
            Size[][] o = Orders[Mathf.Clamp(stage, 1, Orders.Length) - 1];
            return o[Mathf.Abs(n) % o.Length];
        }

        /// <summary>Seconds it warns for: longer the more there is to remember.</summary>
        public static float WarnSeconds(Move move, int waves) => move == Move.Lunge ? 1.5f : 2f + 0.6f * waves;
        /// <summary>The aim is set this long before a lunge.</summary>
        public const float LockSeconds = 0.45f;
        /// <summary>How fast a wave crosses the room, m/s, and the plates it takes from anyone the wrong size.</summary>
        public const float WaveSpeed = 26f;
        public const int WaveDamage = 1;
        /// <summary>Seconds from one wave to the next: long enough for each to be gone first.</summary>
        public const float WaveGap = 1.7f;
    }
}
