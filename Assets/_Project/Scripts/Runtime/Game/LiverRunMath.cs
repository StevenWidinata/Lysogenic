using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>The numbers for the liver's finale (Phase 28.4); starting values, tuned in playtests.</summary>
    public static class LiverRunMath
    {
        /// <summary>Share of the liver's cells to take before the finale can start (as for the other organs).</summary>
        public const float Threshold = 0.6f;
        /// <summary>Seconds until the medicine is at full strength, and how many more every store you feed buys.</summary>
        public const float StartSeconds = 40f, SecondsPerStore = 32f;
        /// <summary>The clock never holds more than this.</summary>
        public const float MostSeconds = 50f;
        /// <summary>How near a store you have to come to hand over what you're wearing, m.</summary>
        public const float FeedWithin = 4f;
        /// <summary>After running out of time, it starts again this close to the store that's next, m.</summary>
        public const float AgainWithin = 14f;
        /// <summary>The liver breaks things down this many times faster while the medicine is in it, dressed or not.</summary>
        public const float Rush = 2f;
        /// <summary>How fast the beads of medicine go, m/s, and how near one has to pass to knock your disguise off.</summary>
        public const float BeadSpeed = 5f, BeadReach = 1.3f;
        /// <summary>What taking the liver does: it feeds you between meals, so your skill is ready again this much sooner.</summary>
        public const float SkillWaitAfter = 0.7f;

        /// <param name="time">Multiplies the seconds, by difficulty.</param>
        public static float AfterStore(float left, float time = 1f) => Mathf.Min(MostSeconds * time, left + SecondsPerStore * time);
    }
}
