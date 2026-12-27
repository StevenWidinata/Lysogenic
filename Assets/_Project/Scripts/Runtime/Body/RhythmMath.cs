using UnityEngine;

namespace Lysogenic.Body
{
    /// <summary>
    /// One repeating cycle (a heartbeat or a breath). Rate is in cycles per minute and eases toward its target,
    /// so the heart speeds up over a couple of seconds instead of jumping. Phase runs 0..1 and wraps.
    /// </summary>
    public sealed class RhythmCycle
    {
        public float TargetRate;
        public float Rate { get; private set; }
        public float Phase { get; private set; }
        /// <summary>How fast the rate follows its target. 1.2 = about two seconds to settle.</summary>
        public float RateSharpness = 1.2f;

        public RhythmCycle(float rate, float phase = 0f)
        {
            TargetRate = Rate = Mathf.Max(0f, rate);
            Phase = Mathf.Repeat(phase, 1f);
        }

        /// <summary>Moves time on. Returns the phase before the step, for <see cref="RhythmMath.Crossed"/>.</summary>
        public float Advance(float dt)
        {
            Rate = Mathf.Lerp(Rate, Mathf.Max(0f, TargetRate), 1f - Mathf.Exp(-RateSharpness * dt));
            float before = Phase;
            Phase = Mathf.Repeat(Phase + Rate / 60f * dt, 1f);
            return before;
        }
    }

    /// <summary>The shapes of the body's rhythms. Pure functions of phase (0..1), so they're unit-tested.</summary>
    public static class RhythmMath
    {
        /// <summary>Where in the heart cycle the second sound ("dub") lands.</summary>
        public const float DubAt = 0.16f;

        /// <summary>True if going from phase <paramref name="before"/> to <paramref name="after"/> passed <paramref name="mark"/>, wrapping at 1.</summary>
        public static bool Crossed(float before, float after, float mark)
        {
            if (Mathf.Approximately(before, after)) return false;
            return after >= before
                ? before < mark && mark <= after
                : mark > before || mark <= after;
        }

        /// <summary>Lub-dub: a strong spike at phase 0 and a softer one at <paramref name="dubAt"/>, 0 in between.</summary>
        public static float HeartPulse(float phase, float dubAt = DubAt)
        {
            float lub = Bump(phase, 0f, 0.05f);
            float dub = 0.6f * Bump(phase, dubAt, 0.045f);
            return Mathf.Max(lub, dub);
        }

        /// <summary>How full the lungs are: 0 empty, 1 full. Rises during the inhale, falls during the (longer) exhale.</summary>
        public static float BreathFullness(float phase, float inhaleShare)
        {
            phase = Mathf.Repeat(phase, 1f);
            return phase < inhaleShare
                ? Mathf.SmoothStep(0f, 1f, phase / inhaleShare)
                : 1f - Mathf.SmoothStep(0f, 1f, (phase - inhaleShare) / (1f - inhaleShare));
        }

        /// <summary>Air movement: positive while breathing in, negative while breathing out, -1..1.</summary>
        public static float BreathFlow(float phase, float inhaleShare)
        {
            phase = Mathf.Repeat(phase, 1f);
            return phase < inhaleShare
                ? Mathf.Sin(Mathf.PI * phase / inhaleShare)
                : -Mathf.Sin(Mathf.PI * (phase - inhaleShare) / (1f - inhaleShare));
        }

        /// <summary>A valve that snaps open just after the beat, holds, then shuts: 0 shut, 1 open.</summary>
        public static float ValveOpen(float phase, float openFor)
        {
            phase = Mathf.Repeat(phase, 1f);
            const float start = 0.02f;
            if (phase < start || phase > start + openFor) return 0f;
            float t = (phase - start) / openFor;
            float opening = Mathf.SmoothStep(0f, 1f, t / 0.2f);
            float closing = Mathf.SmoothStep(0f, 1f, (1f - t) / 0.3f);
            return Mathf.Min(opening, closing);
        }

        private static float Bump(float phase, float centre, float width)
        {
            float d = Mathf.Repeat(phase - centre + 0.5f, 1f) - 0.5f; // shortest way round the loop
            return Mathf.Exp(-(d / width) * (d / width));
        }
    }
}
