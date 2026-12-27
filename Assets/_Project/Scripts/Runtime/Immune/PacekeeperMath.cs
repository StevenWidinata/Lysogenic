using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>
    /// The heart boss's numbers (Phase 25.3; starting values, tuned in playtests). Its health, stages and the jobs each
    /// kit has are the dust keeper's (<see cref="DustKeeperMath"/>); what's its own is that everything it does lands on
    /// the lub, and it sets how fast that comes.
    /// </summary>
    public static class PacekeeperMath
    {
        /// <summary>
        /// Lunge: along a line, on the lub. Wave: a wall of pressure through the blood that hits anyone swimming and
        /// passes over anyone gripping a wall. Skip: a lunge, but the heart misses a beat first and it goes on the next.
        /// </summary>
        public enum Move { Lunge, Wave, Skip }

        private static readonly Move[][] Patterns =
        {
            new[] { Move.Lunge },
            new[] { Move.Lunge, Move.Wave },
            new[] { Move.Skip, Move.Wave, Move.Lunge },
        };

        public const int RewardMaterial = 10;

        /// <summary>Its <paramref name="index"/>th attack (from 0) in <paramref name="stage"/>.</summary>
        public static Move MoveFor(int stage, int index)
        {
            Move[] p = Patterns[Mathf.Clamp(stage, 1, Patterns.Length) - 1];
            return p[Mathf.Abs(index) % p.Length];
        }

        /// <summary>How much faster the heart beats in each stage while you're in its arena: about 83, 94 and 108 a minute.</summary>
        public static float HeartSpeed(int stage) => Mathf.Clamp(stage, 1, 3) switch { 2 => 1.3f, 3 => 1.5f, _ => 1.15f };

        /// <summary>Lubs from the start of a warning to the strike, counting the one it strikes on (and a skipped one).</summary>
        public static int WarnBeats(Move move) => move == Move.Lunge ? 2 : 3;

        /// <summary>A lub closer than this share of a beat when it starts to warn doesn't count: you'd get no warning.</summary>
        public const float TooSoon = 0.35f;

        /// <summary>How many lubs to count from a warning that starts at <paramref name="phase"/> of the beat.</summary>
        public static int BeatsToCount(Move move, float phase) => WarnBeats(move) + (phase > 1f - TooSoon ? 1 : 0);

        /// <summary>Seconds until the strike, with <paramref name="beatsLeft"/> lubs still to come.</summary>
        public static float TimeLeft(int beatsLeft, float phase, float secondsPerBeat) =>
            Mathf.Max(0f, (beatsLeft - Mathf.Clamp01(phase)) * secondsPerBeat);

        /// <summary>The aim is set this many beats before it goes.</summary>
        public const float LockBeats = 0.8f;

        /// <summary>The wave: how fast it spreads, m/s, how thick it is, and the plates it knocks off.</summary>
        public const float WaveSpeed = 14f, WaveThickness = 1.6f, WavePush = 6f;
        public const int WavePlates = 1;

        /// <summary>Something <paramref name="distance"/> from its middle is in the wave when the front is at <paramref name="front"/>.</summary>
        public static bool InWave(float distance, float front) => distance <= front && distance >= front - WaveThickness;
    }
}
