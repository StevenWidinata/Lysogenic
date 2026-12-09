using UnityEngine;

namespace Lysogenic.Combat
{
    /// <summary>
    /// How close you are to breaking out of a macrophage that swallowed you. Each fresh press of the ram key counts;
    /// with the hold setting on, holding the key fills it steadily instead. Copies of you nearby push from outside.
    /// Run out of time first and the struggle is lost. Plain C#, so it can be tested without a scene.
    /// </summary>
    public sealed class BreakFreeMeter
    {
        public const int DefaultPresses = 8;
        public const float DefaultTimeLimit = 4f;
        /// <summary>Holding fills the meter in this many seconds (the hold setting).</summary>
        public const float DefaultHoldSeconds = 2.5f;
        public const float DefaultHelpPerCopy = 0.08f;
        /// <summary>Only this many copies can push at once.</summary>
        public const int MaxHelpers = 3;

        private readonly int pressesNeeded;
        private readonly float holdSeconds;
        private readonly float helpPerCopy;

        /// <summary>0 = just swallowed, 1 = out.</summary>
        public float Progress { get; private set; }
        public float TimeLimit { get; }
        public float Elapsed { get; private set; }
        public float TimeLeft => Mathf.Max(0f, TimeLimit - Elapsed);
        public bool Free => Progress >= 1f;
        /// <summary>Time ran out before the meter filled.</summary>
        public bool Lost => !Free && Elapsed >= TimeLimit;
        public bool Over => Free || Lost;

        public BreakFreeMeter(int presses = DefaultPresses, float timeLimit = DefaultTimeLimit,
            float holdToFill = DefaultHoldSeconds, float helpPerCopyPerSecond = DefaultHelpPerCopy)
        {
            pressesNeeded = Mathf.Max(1, presses);
            TimeLimit = Mathf.Max(0.1f, timeLimit);
            holdSeconds = Mathf.Max(0.1f, holdToFill);
            helpPerCopy = Mathf.Max(0f, helpPerCopyPerSecond);
        }

        /// <summary>
        /// One frame of struggling. <paramref name="pressed"/> is a fresh press this frame, <paramref name="held"/> the
        /// key being down; <paramref name="holdMode"/> is the accessibility setting. <paramref name="helpers"/> counts
        /// copies close enough to push (up to <see cref="MaxHelpers"/>).
        /// </summary>
        public void Feed(bool pressed, bool held, bool holdMode, float dt, int helpers)
        {
            if (Over) return;
            Elapsed += Mathf.Max(0f, dt);
            float add = helpPerCopy * Mathf.Clamp(helpers, 0, MaxHelpers) * dt;
            if (holdMode) { if (held) add += dt / holdSeconds; }
            else if (pressed) add += 1f / pressesNeeded;
            Progress = Mathf.Min(1f, Progress + add);
        }

        /// <summary>One press (also how tests and other inputs push it along).</summary>
        public void Press() => Feed(true, true, false, 0f, 0);
    }
}
