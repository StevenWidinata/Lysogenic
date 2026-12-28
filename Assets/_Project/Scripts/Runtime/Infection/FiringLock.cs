using UnityEngine;

namespace Lysogenic.Infection
{
    /// <summary>What a press did to a neuron's lock.</summary>
    public enum FiringPress { NotYet, NotFitting, Right, TooSoon, TooLate, Open }

    /// <summary>
    /// Phase 30.2: a neuron's lock. The cell fires its pattern, a few spikes with quick and long gaps between them; then you
    /// tap the same pattern back. Only quick or long counts, not the exact time. Get one wrong and it fires again from the
    /// start. Starting numbers.
    /// </summary>
    public sealed class FiringLock
    {
        /// <summary>The gaps as the cell fires them, seconds.</summary>
        public const float Quick = 0.35f, Long = 0.95f;
        /// <summary>A gap shorter than this is quick. Within <see cref="Slack"/> of it, either will do.</summary>
        public const float Split = 0.62f, Slack = 0.07f;
        /// <summary>A gap longer than this is giving up.</summary>
        public const float GiveUp = 1.9f;
        /// <summary>Seconds before it fires, and after its last spike before it listens.</summary>
        public const float Before = 0.7f, After = 0.45f;

        private readonly string gaps;
        private readonly float slack;
        private float clock, lastPress;

        /// <param name="gaps">One letter a gap: 's' quick, 'l' long.</param>
        /// <param name="ease">Above 1, more forgiving.</param>
        public FiringLock(string gaps, float ease = 1f)
        {
            this.gaps = gaps;
            slack = Slack * Mathf.Max(0.1f, ease);
        }

        public int Spikes => gaps.Length + 1;
        /// <summary>It has fired, and it's your turn.</summary>
        public bool Listening { get; private set; }
        /// <summary>Spikes you've copied.</summary>
        public int Copied { get; private set; }
        public bool IsOpen => Copied >= Spikes;
        public float Progress => (float)Copied / Spikes;
        /// <summary>Spikes it has fired this time round.</summary>
        public int Fired { get; private set; }
        /// <summary>Tries that went wrong.</summary>
        public int Misses { get; private set; }

        /// <summary>When it fires spike <paramref name="i"/>, seconds after it starts.</summary>
        public static float SpikeAt(string gaps, int i)
        {
            float t = Before;
            for (int k = 0; k < i; k++) t += gaps[k] == 'l' ? Long : Quick;
            return t;
        }

        /// <summary>True on the step it fires a spike. <paramref name="gaveUp"/> on the step you've waited too long.</summary>
        public bool Step(float dt, out bool gaveUp)
        {
            gaveUp = false;
            if (IsOpen) return false;
            clock += dt;
            if (Listening)
            {
                if (Copied > 0 && clock - lastPress > GiveUp) { gaveUp = true; Again(); }
                return false;
            }
            if (Fired < Spikes)
            {
                if (clock < SpikeAt(gaps, Fired)) return false;
                Fired++;
                return true;
            }
            if (clock >= SpikeAt(gaps, Spikes - 1) + After) { Listening = true; clock = 0f; }
            return false;
        }

        public FiringPress Press(bool fits)
        {
            if (IsOpen || !Listening) return FiringPress.NotYet;
            // Turning too far costs you nothing but the time.
            if (!fits) return FiringPress.NotFitting;
            if (Copied > 0)
            {
                float gap = clock - lastPress;
                bool wantsLong = gaps[Copied - 1] == 'l';
                if (wantsLong && gap < Split - slack) { Again(); return FiringPress.TooSoon; }
                if (!wantsLong && gap > Split + slack) { Again(); return FiringPress.TooLate; }
            }
            lastPress = clock;
            Copied++;
            return IsOpen ? FiringPress.Open : FiringPress.Right;
        }

        private void Again()
        {
            Misses++;
            Listening = false;
            Copied = Fired = 0;
            clock = 0f;
        }
    }
}
