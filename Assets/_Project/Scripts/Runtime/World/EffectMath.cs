using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>Pure maths for the effects (Phase 20.5), unit-tested.</summary>
    public static class EffectMath
    {
        /// <summary>An impact star's size through its short life: bursts past full size, holds a beat, snaps shut.</summary>
        public static float Star(float t)
        {
            if (t <= 0f || t >= 1f) return 0f;
            if (t < 0.25f) return Mathf.Lerp(0.2f, 1.15f, 1f - (1f - t / 0.25f) * (1f - t / 0.25f));
            if (t < 0.6f) return Mathf.Lerp(1.15f, 1f, (t - 0.25f) / 0.35f);
            float u = (t - 0.6f) / 0.4f;
            return 1f - u * u;
        }

        /// <summary>A ring's radius as it spreads, 0 to 1: fast, then slowing.</summary>
        public static float RingRadius(float t)
        {
            float u = 1f - Mathf.Clamp01(t);
            return 1f - u * u * u;
        }

        /// <summary>How thick it's drawn meanwhile: it thins away to nothing rather than fading.</summary>
        public static float RingThickness(float t) => 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));

        /// <summary>
        /// The scan's sweep over something round: where along its height the band is (-1 to 1), going up and back down
        /// <paramref name="passes"/> times over a whole scan.
        /// </summary>
        public static float SweepHeight(float progress, float passes = 2f) =>
            -Mathf.Cos(Mathf.Clamp01(progress) * passes * 2f * Mathf.PI) * 0.92f;

        /// <summary>How wide that band is there, hugging a ball of radius 1.</summary>
        public static float SweepWidth(float height) => Mathf.Sqrt(Mathf.Max(0.02f, 1f - height * height));

        /// <summary>
        /// The speed that takes something from <paramref name="from"/> to <paramref name="to"/> in
        /// <paramref name="seconds"/>, for the alarm's signal beads.
        /// </summary>
        public static Vector3 Reach(Vector3 from, Vector3 to, float seconds) => (to - from) / Mathf.Max(0.01f, seconds);

        /// <summary>A direction within <paramref name="spread"/> (0 straight, 1 anywhere) of <paramref name="along"/>.</summary>
        public static Vector3 Spray(Vector3 along, float spread, Vector3 random)
        {
            Vector3 d = Vector3.Lerp(along.sqrMagnitude > 1e-6f ? along.normalized : random, random, Mathf.Clamp01(spread));
            return d.sqrMagnitude > 1e-6f ? d.normalized : Vector3.up;
        }
    }
}
