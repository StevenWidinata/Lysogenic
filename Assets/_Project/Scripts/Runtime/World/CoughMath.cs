using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>
    /// The shape of a coughing fit: for each blast, a sharp breath in, the blast out, a short gasp. Plain C#, so it can
    /// be tested without a scene.
    /// </summary>
    public static class CoughMath
    {
        public const float Inhale = 0.9f, Blast = 0.8f, Recover = 0.4f;
        public const float Cycle = Inhale + Blast + Recover;

        public struct Frame
        {
            /// <summary>How full the lungs are, 0..1.</summary>
            public float Fullness;
            /// <summary>Air in (+) or out (-), -1..1.</summary>
            public float Flow;
            /// <summary>How hard the blast is pushing right now, 0..1 (0 outside a blast).</summary>
            public float Blast;
            /// <summary>Which blast this is, from 0.</summary>
            public int Index;
            public bool InBlast;
        }

        public static float Duration(int blasts) => Mathf.Max(1, blasts) * Cycle;

        public static Frame At(float time, int blasts)
        {
            blasts = Mathf.Max(1, blasts);
            var f = new Frame();
            if (time >= Duration(blasts))
            {
                f.Fullness = 0.3f;
                f.Index = blasts - 1;
                return f;
            }
            time = Mathf.Max(0f, time);
            f.Index = Mathf.Min(blasts - 1, (int)(time / Cycle));
            float u = time - f.Index * Cycle;
            if (u < Inhale)
            {
                float from = f.Index == 0 ? 0.5f : 0.3f;
                f.Fullness = Mathf.Lerp(from, 1f, Mathf.SmoothStep(0f, 1f, u / Inhale));
                f.Flow = 0.6f;
            }
            else if (u < Inhale + Blast)
            {
                float x = (u - Inhale) / Blast;
                f.InBlast = true;
                // A hard attack, then it tails off.
                f.Blast = x < 0.15f ? x / 0.15f : Mathf.Pow(1f - (x - 0.15f) / 0.85f, 1.5f);
                f.Fullness = Mathf.Lerp(1f, 0.1f, Mathf.Sqrt(x));
                f.Flow = -1f;
            }
            else
            {
                float x = (u - Inhale - Blast) / Recover;
                f.Fullness = Mathf.Lerp(0.1f, 0.3f, x);
                f.Flow = 0.15f;
            }
            return f;
        }
    }
}
