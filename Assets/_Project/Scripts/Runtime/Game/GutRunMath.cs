using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>The numbers for the gut's finale (Phase 27.5); starting values, tuned in playtests.</summary>
    public static class GutRunMath
    {
        /// <summary>Share of the gut's cells to take before the finale can start (as for the other organs).</summary>
        public const float Threshold = 0.6f;
        /// <summary>Seconds on the clock at the start, and more for every patch won.</summary>
        public const float StartSeconds = 32f, SecondsPerPatch = 20f;
        /// <summary>The clock never holds more than this.</summary>
        public const float MostSeconds = 45f;
        /// <summary>Phages that come to you as it starts, if you have fewer.</summary>
        public const int Phages = 3;
        /// <summary>How hard the gut squeezes meanwhile, compared with usual: it's trying to flush you all out.</summary>
        public const float Squeeze = 1.4f;
        /// <summary>After running out of time, it starts again this close to a patch that's still to win, m.</summary>
        public const float AgainWithin = 18f;
        /// <summary>What taking the gut does: with its bacteria on your side you're this much less visible, everywhere.</summary>
        public const float VisibilityAfter = 0.85f;

        /// <param name="time">Multiplies the seconds, by difficulty.</param>
        public static float AfterPatch(float left, float time = 1f) => Mathf.Min(MostSeconds * time, left + SecondsPerPatch * time);
    }
}
