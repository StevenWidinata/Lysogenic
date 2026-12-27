using System.Collections.Generic;
using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>How a strand of the heart's wiring lies along a round room's wall (Phase 25.5).</summary>
    public static class StrandMath
    {
        /// <summary>
        /// Points along the wall of a sphere from direction <paramref name="from"/> to <paramref name="to"/>, about
        /// <paramref name="step"/> m apart, wandering a little sideways and going round anything in
        /// <paramref name="avoid"/> (a direction, and how many degrees to keep from it in w).
        /// </summary>
        public static List<Vector3> AlongWall(Vector3 centre, float radius, Vector3 from, Vector3 to, float step, float wander, float seed,
            IReadOnlyList<Vector4> avoid)
        {
            from.Normalize();
            to.Normalize();
            float angle = Vector3.Angle(from, to);
            int n = Mathf.Max(2, Mathf.CeilToInt(angle * Mathf.Deg2Rad * radius / Mathf.Max(0.1f, step)));
            Vector3 side = Vector3.Cross(from, to);
            if (side.sqrMagnitude < 1e-6f) side = Vector3.Cross(from, Mathf.Abs(from.y) < 0.9f ? Vector3.up : Vector3.right);
            side.Normalize();
            var points = new List<Vector3>(n + 1);
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                Vector3 d = Quaternion.AngleAxis(angle * t, side) * from;
                // Nothing at the ends, so strands meet where they should.
                d = (d + side * (Mathf.Sin(t * 9f + seed) * wander * Mathf.Sin(t * Mathf.PI))).normalized;
                if (i > 0 && i < n) d = KeepClear(d, avoid);
                points.Add(centre + d * radius);
            }
            return points;
        }

        /// <summary><paramref name="d"/>, moved out of any opening it falls in to that opening's edge.</summary>
        public static Vector3 KeepClear(Vector3 d, IReadOnlyList<Vector4> avoid)
        {
            if (avoid == null) return d;
            foreach (Vector4 a in avoid)
            {
                Vector3 axis = ((Vector3)a).normalized;
                float off = Vector3.Angle(axis, d);
                if (off >= a.w) continue;
                Vector3 round = Vector3.Cross(axis, d);
                if (round.sqrMagnitude < 1e-6f) round = Vector3.Cross(axis, Mathf.Abs(axis.y) < 0.9f ? Vector3.up : Vector3.right);
                d = Quaternion.AngleAxis(a.w, round.normalized) * axis;
            }
            return d;
        }

        /// <summary>How thick a fold is <paramref name="t"/> of the way along it, 0 to 1: full for most of it, nothing at the ends.</summary>
        public static float FoldShape(float t) => Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI)), 0.6f);

        public static float Length(IReadOnlyList<Vector3> points)
        {
            float l = 0f;
            for (int i = 1; i < points.Count; i++) l += Vector3.Distance(points[i - 1], points[i]);
            return l;
        }
    }
}
