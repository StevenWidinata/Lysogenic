using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>The kidneys' finale in numbers (Phase 29.4; starting values, tuned in playtests).</summary>
    public static class KidneyRunMath
    {
        /// <summary>Share of the kidneys' cells to take before the finale can start (as for the other organs).</summary>
        public const float Threshold = 0.6f;
        /// <summary>The flood starts this far behind you, m, and holds still for this long, s: at the start and after every catch.</summary>
        public const float StartBehind = 14f, HeadStart = 2.5f;
        /// <summary>It comes on at this share of your own top speed: a slow germ gets a slower flood, not a harder run.</summary>
        public const float Pace = 0.7f;
        /// <summary>Further behind you than this, m, it catches up a little, so it's never out of mind.</summary>
        public const float Far = 12f;
        public const float FarBoost = 1.7f;
        /// <summary>This close behind, m, it has you.</summary>
        public const float Catches = 1f;
        public const int CatchDamage = 1;
        /// <summary>Seconds before it can start again after a miss: popping can put you right where it starts.</summary>
        public const float Breather = 6f;

        /// <summary>
        /// How fast the flood comes, m/s, when it's <paramref name="gap"/> metres behind someone who swims at
        /// <paramref name="speed"/>. The current that carries you, <paramref name="current"/> m/s, carries it as well.
        /// </summary>
        public static float Speed(float gap, float speed, float current) => Mathf.Max(1f, speed * Pace * (gap > Far ? FarBoost : 1f)) + Mathf.Max(0f, current);

        /// <summary>Which of the <paramref name="stops"/> (metres along, in order) you're washed back to from <paramref name="along"/>: the last one you got to.</summary>
        public static int StopBefore(float[] stops, float along)
        {
            int best = 0;
            for (int i = 1; i < stops.Length; i++) if (stops[i] <= along) best = i;
            return best;
        }
    }
}
