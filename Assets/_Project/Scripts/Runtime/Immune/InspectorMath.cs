using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>
    /// The liver boss's numbers (Phase 28.3; starting values). Health, stages and the jobs of each kit are the dust
    /// keeper's (<see cref="DustKeeperMath"/>); its own is the inspection, which only the right food gets you through.
    /// </summary>
    public static class InspectorMath
    {
        /// <summary>
        /// Lunge: along a line. Inspect: it asks for one food, then looks the whole room over; dressed as it you pass, and
        /// it keeps the food. Frisk: it looks half way through its warning, then lunges at wherever you are.
        /// </summary>
        public enum Move { Lunge, Inspect, Frisk }

        private static readonly Move[][] Patterns =
        {
            new[] { Move.Lunge, Move.Lunge, Move.Inspect },
            new[] { Move.Lunge, Move.Inspect },
            new[] { Move.Frisk, Move.Lunge, Move.Inspect },
        };

        public const int RewardMaterial = 16;

        /// <summary>Its <paramref name="index"/>th attack (from 0) in <paramref name="stage"/>.</summary>
        public static Move MoveFor(int stage, int index)
        {
            Move[] p = Patterns[Mathf.Clamp(stage, 1, Patterns.Length) - 1];
            return p[Mathf.Abs(index) % p.Length];
        }

        /// <summary>What it asks for at its <paramref name="n"/>th inspection: never the same twice running, so there's time for one to drift back.</summary>
        public static FoodChest.Nutrient AsksFor(int n) => (FoodChest.Nutrient)(Mathf.Abs(n) % 3);

        /// <summary>Seconds it warns for: time to see what it wants and cross the room for it.</summary>
        public static float WarnSeconds(Move move) => move switch { Move.Lunge => 1.5f, Move.Inspect => 5.5f, _ => 7f };
        /// <summary>How far into a frisk's warning it looks, s.</summary>
        public const float FriskLookAt = 5.2f;
        /// <summary>The aim is set this long before a lunge.</summary>
        public const float LockSeconds = 0.45f;
        /// <summary>How fast its look crosses the room, m/s, and the plates it takes from whoever doesn't pass.</summary>
        public const float LookSpeed = 26f;
        public const int LookDamage = 1;
        /// <summary>Seconds the light takes to fade once it has crossed the room.</summary>
        public const float LookFade = 0.5f;
    }
}
