using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>
    /// The gut boss's numbers (Phase 27.4; starting values). Health, stages and the jobs of each kit are the dust
    /// keeper's (<see cref="DustKeeperMath"/>); its own is the spray, which only the Squatters can take for you.
    /// </summary>
    public static class GardenerMath
    {
        /// <summary>
        /// Lunge: along a line. Weed: a spray through the whole room; sit among the Squatters and they take it for you,
        /// and that patch is gone. Mow: it sprays half way through its warning, then lunges at wherever you hid.
        /// </summary>
        public enum Move { Lunge, Weed, Mow }

        private static readonly Move[][] Patterns =
        {
            new[] { Move.Lunge, Move.Lunge, Move.Weed },
            new[] { Move.Lunge, Move.Weed },
            new[] { Move.Mow, Move.Lunge, Move.Weed },
        };

        public const int RewardMaterial = 14;

        /// <summary>Its <paramref name="index"/>th attack (from 0) in <paramref name="stage"/>.</summary>
        public static Move MoveFor(int stage, int index)
        {
            Move[] p = Patterns[Mathf.Clamp(stage, 1, Patterns.Length) - 1];
            return p[Mathf.Abs(index) % p.Length];
        }

        /// <summary>Seconds it warns for: time to cross half the room to a patch before a spray.</summary>
        public static float WarnSeconds(Move move) => move switch { Move.Lunge => 1.5f, Move.Weed => 3.2f, _ => 5f };
        /// <summary>How far into a mow's warning the spray comes, s.</summary>
        public const float MowSprayAt = 3.2f;
        /// <summary>The aim is set this long before a lunge.</summary>
        public const float LockSeconds = 0.45f;
        /// <summary>How fast the spray spreads, m/s, and the plates it takes.</summary>
        public const float SpraySpeed = 26f;
        public const int SprayDamage = 1;
        /// <summary>Seconds the cloud takes to thin out once it has crossed the room.</summary>
        public const float SprayFade = 0.5f;
    }
}
