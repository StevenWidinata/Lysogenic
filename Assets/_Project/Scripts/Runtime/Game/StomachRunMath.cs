using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>The stomach's finale in numbers (Phase 26.4; starting values, tuned in playtests).</summary>
    public static class StomachRunMath
    {
        /// <summary>Share of the stomach's cells to take before the finale can start (as for the other organs).</summary>
        public const float Threshold = 0.6f;
        /// <summary>From the meal landing to the flood starting up, seconds.</summary>
        public const float HeadStart = 3.5f;
        /// <summary>The flood climbs at this share of your own top speed: a slow germ gets a slower flood, not a harder run.</summary>
        public const float Pace = 0.65f;
        /// <summary>Further below you than this, metres, it catches up a little, so it's never out of mind.</summary>
        public const float Far = 16f;
        public const float FarBoost = 1.45f;
        /// <summary>It stops this far below the way out, and stays there this long before it drains and you start again.</summary>
        public const float CrestBelowExit = 2.5f, CrestSeconds = 6f;
        /// <summary>Close enough to the way out to be out, metres.</summary>
        public const float OutWithin = 6f;
        /// <summary>What taking the stomach does: sugar and fat are worth this many times as much, in every zone.</summary>
        public const int FoodAfter = 2;

        /// <summary>How fast the flood climbs, m/s, when it's <paramref name="gap"/> metres below someone who swims at <paramref name="speed"/>.</summary>
        public static float Rise(float gap, float speed) => Mathf.Max(1f, speed * Pace * (gap > Far ? FarBoost : 1f));

        /// <summary>
        /// What a sinking lump of food does to the water at <paramref name="offset"/> from its middle: it shoves you out of
        /// its way, and down a little with it. Nothing outside <paramref name="reach"/>.
        /// </summary>
        public static Vector3 Shove(Vector3 offset, float reach)
        {
            float d = offset.magnitude;
            if (d >= reach) return Vector3.zero;
            float k = 1f - d / reach;
            var side = new Vector3(offset.x, 0f, offset.z);
            if (side.sqrMagnitude < 0.01f) side = Vector3.right;
            return (side.normalized * 7f + Vector3.down * 5f) * Mathf.Sqrt(k);
        }
    }
}
