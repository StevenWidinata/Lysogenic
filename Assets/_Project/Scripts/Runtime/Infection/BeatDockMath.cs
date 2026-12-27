using UnityEngine;

namespace Lysogenic.Infection
{
    /// <summary>What one press of Dock did in a heart cell's lock.</summary>
    public enum BeatPress
    {
        /// <summary>On the beat with the spike lined up: a third of the way in.</summary>
        Hit,
        /// <summary>Between beats. It used up the beat it was nearest to.</summary>
        OffBeat,
        /// <summary>On the beat, but the spike wasn't lined up. That beat is used up too.</summary>
        NotFitting,
        /// <summary>That beat was already used.</summary>
        Spent,
    }

    /// <summary>
    /// The heart's docking twist (Phase 25.2, decided 2026-12-25, GDD section 7): line your spike up, then press Dock on
    /// three heartbeats. A miss costs that beat, never the ones you've already hit.
    /// </summary>
    public static class BeatMath
    {
        public const int Presses = 3;
        /// <summary>
        /// Seconds before and after the lub that a press still counts. More after than before: people press when they
        /// hear it, and a browser plays it a little late.
        /// </summary>
        public const float Early = 0.15f, Late = 0.2f;
        /// <summary>A racing heart narrows the window to this share of a beat each side, so hammering the key never works.</summary>
        public const float MostOfBeat = 0.25f;
        /// <summary>A press this soon after the last, in beats, is hammering, not timing: it's off the beat wherever it lands.</summary>
        public const float Rushed = 0.45f;
        /// <summary>The spike counts as lined up for this long after it last was: the beat itself jolts the receptor.</summary>
        public const float FitGrace = 0.2f;
        /// <summary>Pulling back this long lets go of the cell (Dock is the beat's key here).</summary>
        public const float PullBackTime = 0.4f;

        /// <summary>Seconds from the nearest lub: negative before it, positive after.</summary>
        public static float Offset(float phase, float secondsPerBeat)
        {
            phase = Mathf.Repeat(phase, 1f);
            return (phase < 0.5f ? phase : phase - 1f) * secondsPerBeat;
        }

        /// <param name="ease">Above 1 widens the window (the quick-lock mutation).</param>
        public static bool OnBeat(float offset, float secondsPerBeat, float ease = 1f)
        {
            float most = MostOfBeat * secondsPerBeat;
            return offset >= -Mathf.Min(Early * ease, most) && offset <= Mathf.Min(Late * ease, most);
        }
    }

    /// <summary>A heart cell's lock: three presses on the beat, each beat good for one press.</summary>
    public sealed class BeatLock
    {
        private readonly float ease;
        private float lastPhase = -1f;
        private int beats, used = -1;
        private float pressedAt = -1f;

        /// <summary>Beats hit so far, 0 to 3.</summary>
        public int Lit { get; private set; }
        public float Progress => Lit / (float)BeatMath.Presses;
        public bool IsOpen => Lit >= BeatMath.Presses;

        public BeatLock(float ease = 1f) => this.ease = Mathf.Max(0.1f, ease);

        /// <summary>Call every frame with the heart's phase, so each beat can be told from the last.</summary>
        public void Step(float phase)
        {
            // Phase only runs forwards, so a big drop is a new beat.
            if (lastPhase >= 0f && phase < lastPhase - 0.5f) beats++;
            lastPhase = phase;
        }

        public BeatPress Press(float phase, float secondsPerBeat, bool fits)
        {
            Step(phase);
            float offset = BeatMath.Offset(phase, secondsPerBeat);
            int nearest = offset < 0f ? beats + 1 : beats;
            float at = beats + phase;
            bool rushed = pressedAt >= 0f && at - pressedAt < BeatMath.Rushed;
            pressedAt = at;
            if (nearest <= used) return BeatPress.Spent;
            used = nearest;
            if (rushed || !BeatMath.OnBeat(offset, secondsPerBeat, ease)) return BeatPress.OffBeat;
            if (!fits) return BeatPress.NotFitting;
            Lit = Mathf.Min(BeatMath.Presses, Lit + 1);
            return BeatPress.Hit;
        }
    }
}
