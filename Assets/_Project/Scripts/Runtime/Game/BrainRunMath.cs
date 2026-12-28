using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>The brain's finale in numbers (Phase 30.4; starting values, tuned in playtests).</summary>
    public static class BrainRunMath
    {
        /// <summary>Share of the brain's cells to take before the finale can start (as for the other organs).</summary>
        public const float Threshold = 0.6f;
        /// <summary>Seams (tight junctions) that hold the barrier shut. A spark breaks one.</summary>
        public const int Seams = 3;
        /// <summary>Seconds a signal's spark stays with you once it lets you go.</summary>
        public const float SparkSeconds = 12f;
        /// <summary>Go this long without breaking one and a broken seam mends, s; the last few seconds are counted down.</summary>
        public const float MendSeconds = 75f, MendWarning = 15f;
        /// <summary>Microglia sweeping about in front of it: this many at first, and one more for each seam broken.</summary>
        public const int FirstGuards = 2, MostGuards = FirstGuards + Seams - 1;
        /// <summary>Seconds of spark a touch snips off, and seconds before another can: a slip costs you some of it, not the lap.</summary>
        public const float SnipSeconds = 4f, SnipAgain = 1.2f;
        /// <summary>How near one has to come to snip at your spark, m.</summary>
        public const float GuardReach = 1.4f;
        /// <summary>How far in front of the barrier they sweep, m; how far to each side; and how fast they go round.</summary>
        public const float GuardsOff = 5.5f, GuardSweep = 4.5f, GuardPace = 1.2f;
        /// <summary>Seconds before it can start again after popping.</summary>
        public const float Breather = 6f;
        /// <summary>With the brain yours, alarms everywhere calm down this many times faster.</summary>
        public const float CalmAfter = 1.5f;

        public static int GuardsFor(int broken) => Mathf.Clamp(FirstGuards + broken, FirstGuards, MostGuards);

        /// <summary>Where guard <paramref name="i"/> is at <paramref name="t"/> seconds, across the front of the barrier: each sweeps along a line of its own, through the middle.</summary>
        public static Vector2 GuardAt(int i, float t)
        {
            float turn = i * Mathf.PI / MostGuards;
            return new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * (GuardSweep * Mathf.Sin(GuardPace * t + i * 1.7f));
        }
    }
}
