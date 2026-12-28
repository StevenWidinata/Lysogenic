using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>
    /// The brain's boss's numbers (Phase 30.3; starting values). Health, stages and the jobs of each kit are the dust
    /// keeper's (<see cref="DustKeeperMath"/>); its own is listening for a firing pattern
    /// (<see cref="Infection.FiringLock"/> has the timing).
    /// </summary>
    public static class PrunerMath
    {
        /// <summary>Lunge: along a line. Listen: it fires a pattern, and prunes whoever doesn't fire it back.</summary>
        public enum Move { Lunge, Listen }

        private static readonly Move[][] Moves =
        {
            new[] { Move.Lunge, Move.Lunge, Move.Listen },
            new[] { Move.Lunge, Move.Listen },
            new[] { Move.Listen, Move.Lunge },
        };

        // 's' a quick gap, 'l' a long one.
        private static readonly string[][] Patterns =
        {
            new[] { "sl", "ls" },
            new[] { "lsl", "ssl", "lss" },
            new[] { "lssl", "slsl", "ssll" },
        };

        /// <summary>The most spikes in one pattern.</summary>
        public const int MostSpikes = 5;
        public const int RewardMaterial = 20;
        /// <summary>Goes at each pattern before it prunes.</summary>
        public const int Tries = 2;
        /// <summary>Seconds it waits for your first tap.</summary>
        public const float WaitSeconds = 2.5f;
        /// <summary>Seconds a lunge warns for, and how long before it the aim is set.</summary>
        public const float WarnSeconds = 1.5f, LockSeconds = 0.45f;
        /// <summary>How fast the pruning crosses the room, m/s, and the plates it takes.</summary>
        public const float WaveSpeed = 26f;
        public const int WaveDamage = 1;

        /// <summary>Its <paramref name="index"/>th attack (from 0) in <paramref name="stage"/>.</summary>
        public static Move MoveFor(int stage, int index)
        {
            Move[] p = Moves[Mathf.Clamp(stage, 1, Moves.Length) - 1];
            return p[Mathf.Abs(index) % p.Length];
        }

        /// <summary>The gaps of the <paramref name="n"/>th pattern it fires: a spike more each stage.</summary>
        public static string PatternFor(int stage, int n)
        {
            string[] p = Patterns[Mathf.Clamp(stage, 1, Patterns.Length) - 1];
            return p[Mathf.Abs(n) % p.Length];
        }
    }
}
