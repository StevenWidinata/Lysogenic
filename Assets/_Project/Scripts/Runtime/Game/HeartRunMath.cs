using Lysogenic.Core;
using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>
    /// The heart's finale in numbers (Phase 25.4; starting values, tuned in playtests): how many beats you get to cross
    /// each chamber before its valve opens, once.
    /// </summary>
    public static class HeartRunMath
    {
        /// <summary>Share of the heart's cells to take before the finale can start (as for the lungs).</summary>
        public const float Threshold = 0.6f;
        /// <summary>The heart beats this much faster during the run.</summary>
        public const float HeartSpeed = 1.15f;
        /// <summary>Beats come in fours, so the count is easy to hear: three, two, one, go.</summary>
        public const int Bar = 4;
        /// <summary>You're expected to manage this share of your top speed on the way across.</summary>
        public const float Pace = 0.85f;
        /// <summary>And this long to find your bearings, seconds.</summary>
        public const float Bearings = 0.5f;
        /// <summary>What taking the heart does: everything raises the alert this much as fast, in every zone.</summary>
        public const float AlertGainAfter = 0.7f;
        /// <summary>How long the backwash takes to carry you to the start of the chamber, seconds.</summary>
        public const float WashTime = 0.9f;

        /// <summary>
        /// Beats until the valve opens for someone with <paramref name="distance"/> metres to go at
        /// <paramref name="speed"/> m/s: whole bars, at least one. A slow germ gets more of them, not a harder run.
        /// </summary>
        public static int BeatsFor(float distance, float speed, float beatsPerMinute)
        {
            float seconds = distance / Mathf.Max(0.5f, speed * Pace) + Bearings;
            int beats = Mathf.CeilToInt(seconds * beatsPerMinute / 60f);
            return Mathf.Max(1, Mathf.CeilToInt(beats / (float)Bar)) * Bar;
        }

        /// <summary>The same at difficulty <paramref name="d"/>: a gentle heart gives you at least a whole bar more, a fierce one expects you to be faster.</summary>
        public static int BeatsFor(float distance, float speed, float beatsPerMinute, ImmuneDifficulty d)
        {
            int beats = BeatsFor(distance, speed * DifficultyMath.RunPace(d), beatsPerMinute);
            return d == ImmuneDifficulty.Gentle ? Mathf.Max(beats, BeatsFor(distance, speed, beatsPerMinute) + Bar) : beats;
        }

        /// <summary>The count on screen: "Go" while the valve is open for you, else the beats left.</summary>
        public static string Count(int beatsLeft) => beatsLeft <= 0 ? "Go" : beatsLeft.ToString();
    }
}
