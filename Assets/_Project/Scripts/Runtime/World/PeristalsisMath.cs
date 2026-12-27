using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>
    /// The gut's squeeze (Phase 27.1): rings of muscle that tighten one after another and travel along it, pushing what's
    /// in front of them. A ring always goes the way food goes, never back.
    /// </summary>
    public static class PeristalsisMath
    {
        /// <summary>Metres between one ring and the next, and how fast they travel.</summary>
        public const float Spacing = 32f, WaveSpeed = 6f;
        /// <summary>How far ahead of a ring it pushes, and the current it makes there at its strongest, m/s.</summary>
        public const float Reach = 9f, PushSpeed = 5f;
        /// <summary>A ring grows out of the wall, and sinks back into it, over this much of each end.</summary>
        public const float FadeIn = 5f;

        /// <summary>How hard you're pushed <paramref name="distance"/> m along, 0 to 1, at <paramref name="time"/>.</summary>
        public static float Push(float distance, float time, float length)
        {
            float ahead = Mathf.Repeat(distance - WaveSpeed * time, Spacing);
            if (ahead >= Reach) return 0f;
            return Mathf.Sin(ahead / Reach * Mathf.PI) * Tightness(distance - ahead, length);
        }

        /// <summary>Where the ring numbered <paramref name="index"/> is, m along (it starts again at the beginning).</summary>
        public static float RingAt(int index, float time, float length) => Mathf.Repeat(WaveSpeed * time, Spacing) + index * Spacing;

        public static int Rings(float length) => Mathf.CeilToInt(length / Spacing);

        /// <summary>How tight a ring is there: 1 along the way, nothing at either end or beyond it.</summary>
        public static float Tightness(float distance, float length) =>
            Mathf.Clamp01(Mathf.Min(distance, length - distance) / FadeIn);
    }
}
