using UnityEngine;

namespace Lysogenic.Core
{
    /// <summary>
    /// New Game+ (Phase 31.5): how much harder each new body is. You keep what you've grown, so the immune system gets a head
    /// start: it knows the last shape you wore, notices you sooner, takes an extra hit to pop, and brings the fever,
    /// antibodies and T cells on earlier. It stops growing after a few rounds. Bosses keep their numbers, which their stages
    /// are built on.
    /// </summary>
    public static class RoundMath
    {
        /// <summary>It gets no harder after this many finished games.</summary>
        public const int Hardest = 4;
        /// <summary>How well the new body knows the last shape you wore (0..1): past the point where antibodies grip it.</summary>
        public const float Remembered = 0.6f;

        /// <summary>Games finished before this one: 0 in a first game. Set when a game starts or loads.</summary>
        public static int Round { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Round = 0;

        private static int Capped(int round) => Mathf.Clamp(round, 0, Hardest);

        /// <summary>Multiplies how fast an immune cell notices you.</summary>
        public static float Notice(int round) => 1f + 0.12f * Capped(round);

        /// <summary>Extra rams it takes to pop an immune cell.</summary>
        public static int ExtraHits(int round) => (Capped(round) + 1) / 2;

        /// <summary>Days sooner that each stage of the body's defence arrives.</summary>
        public static float DaysSooner(int round) => round <= 0 ? 0f : Mathf.Min(1.5f, 0.75f + 0.25f * Capped(round));
    }
}
