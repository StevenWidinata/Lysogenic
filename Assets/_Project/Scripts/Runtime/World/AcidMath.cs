using System.Collections.Generic;
using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>
    /// Pure maths for the stomach's acid (Phase 26.1), unit-tested. It works to a clock of its own: low for a while, up
    /// as a meal comes in, full, and down again as the stomach empties. Starting numbers, tuned in playtests.
    /// </summary>
    public static class AcidMath
    {
        public enum Stage { Low, Rising, High, Falling }

        public const float LowSeconds = 28f, RiseSeconds = 14f, HighSeconds = 12f, FallSeconds = 14f;
        public const float Cycle = LowSeconds + RiseSeconds + HighSeconds + FallSeconds;
        /// <summary>The stomach growls this long before the acid starts up.</summary>
        public const float WarnSeconds = 5f;

        /// <summary>Seconds in the acid before it takes a plate, and then between plates.</summary>
        public const float FirstBurn = 1.5f, NextBurn = 1.75f;
        /// <summary>Out of the acid, the burn wears off this many times faster than it built up.</summary>
        public const float Rinse = 2f;

        /// <summary>Seconds between the squeezes that run down the stomach (a real one's come about three a minute).</summary>
        public const float SqueezeEvery = 20f;
        public const float SqueezeSeconds = 4f;

        public static Stage StageAt(float time)
        {
            float t = Mathf.Repeat(time, Cycle);
            if (t < LowSeconds) return Stage.Low;
            if (t < LowSeconds + RiseSeconds) return Stage.Rising;
            return t < LowSeconds + RiseSeconds + HighSeconds ? Stage.High : Stage.Falling;
        }

        /// <summary>When <paramref name="stage"/> starts, in seconds into the cycle.</summary>
        public static float StartOf(Stage stage) => stage switch
        {
            Stage.Low => 0f,
            Stage.Rising => LowSeconds,
            Stage.High => LowSeconds + RiseSeconds,
            _ => LowSeconds + RiseSeconds + HighSeconds,
        };

        /// <summary>How far up it is, 0 (low) to 1 (high). It eases in and out of both ends.</summary>
        public static float Fill(float time)
        {
            float t = Mathf.Repeat(time, Cycle);
            return StageAt(t) switch
            {
                Stage.Low => 0f,
                Stage.Rising => Mathf.SmoothStep(0f, 1f, (t - LowSeconds) / RiseSeconds),
                Stage.High => 1f,
                _ => Mathf.SmoothStep(1f, 0f, (t - LowSeconds - RiseSeconds - HighSeconds) / FallSeconds),
            };
        }

        /// <summary>Seconds from <paramref name="time"/> until it's past <paramref name="fill"/> of the way up (0 if it is now), or -1 if not within <paramref name="most"/>.</summary>
        public static float SecondsUntil(float time, float fill, float most)
        {
            const float step = 0.1f;
            for (float t = 0f; t <= most; t += step)
                if (Fill(time + t) > fill) return t;
            return -1f;
        }

        /// <summary>The growl before it comes up.</summary>
        public static bool Warning(float time)
        {
            float t = Mathf.Repeat(time, Cycle);
            return t >= LowSeconds - WarnSeconds && t < LowSeconds;
        }

        /// <summary>
        /// One step of the burn: it builds while you're in the acid and wears off outside it. <paramref name="burnt"/> says
        /// how many plates' worth have gone since you went in (0 again once it has worn off). Returns true when a plate goes.
        /// </summary>
        public static bool Step(ref float burn, ref int burnt, bool inAcid, float dt)
        {
            if (!inAcid)
            {
                burn = Mathf.Max(0f, burn - dt * Rinse);
                if (burn <= 0f) burnt = 0;
                return false;
            }
            burn += dt;
            if (burn < Needed(burnt)) return false;
            burn = 0f;
            burnt++;
            return true;
        }

        /// <summary>Seconds of burning the next plate takes.</summary>
        public static float Needed(int burnt) => burnt == 0 ? FirstBurn : NextBurn;

        /// <summary>How hard the squeeze is pushing, 0 to 1.</summary>
        public static float Squeeze(float time)
        {
            float t = Mathf.Repeat(time, SqueezeEvery) - (SqueezeEvery - SqueezeSeconds);
            return t <= 0f ? 0f : Mathf.Sin(t / SqueezeSeconds * Mathf.PI);
        }

        /// <summary>The point at height <paramref name="y"/> on a path that only climbs, clamped to its ends.</summary>
        public static Vector3 AtHeight(IReadOnlyList<Vector3> path, float y)
        {
            if (y <= path[0].y) return path[0];
            for (int i = 1; i < path.Count; i++)
            {
                if (y > path[i].y) continue;
                float rise = path[i].y - path[i - 1].y;
                return rise > 1e-4f ? Vector3.Lerp(path[i - 1], path[i], (y - path[i - 1].y) / rise) : path[i];
            }
            return path[path.Count - 1];
        }
    }
}
