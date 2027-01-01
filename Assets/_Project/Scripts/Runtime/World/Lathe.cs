using System.Collections.Generic;
using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>
    /// Small round things made in code: a profile turned about the up axis, like a pot on a wheel. Points are (radius,
    /// height), going round the outside from the bottom to the top.
    /// </summary>
    public static class Lathe
    {
        /// <param name="facets">Flat sides, like a cut crystal, instead of a smooth turn.</param>
        public static Mesh Make(string name, IReadOnlyList<Vector2> profile, int sides = 20, bool facets = false)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<int>();
            for (int s = 0; s + 1 < profile.Count; s++)
            {
                Vector2 a = profile[s], b = profile[s + 1], along = b - a;
                if (along.sqrMagnitude < 1e-10f) continue;
                Vector2 outward = new Vector2(along.y, -along.x).normalized;
                for (int i = 0; i < sides; i++)
                {
                    float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides, mid = (a0 + a1) * 0.5f;
                    int at = v.Count;
                    v.Add(Turn(a, a0)); v.Add(Turn(a, a1)); v.Add(Turn(b, a0)); v.Add(Turn(b, a1));
                    n.Add(Turn(outward, facets ? mid : a0)); n.Add(Turn(outward, facets ? mid : a1));
                    n.Add(Turn(outward, facets ? mid : a0)); n.Add(Turn(outward, facets ? mid : a1));
                    // A point on the axis closes to one triangle.
                    if (b.x > 1e-5f) { t.Add(at); t.Add(at + 2); t.Add(at + 3); }
                    if (a.x > 1e-5f) { t.Add(at); t.Add(at + 3); t.Add(at + 1); }
                }
            }
            var m = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>A ring lying flat: <paramref name="radius"/> to the middle of a band <paramref name="thick"/> across.</summary>
        public static Mesh Ring(string name, float radius, float thick, int sides = 28)
        {
            const int round = 10;
            var p = new Vector2[round + 1];
            for (int i = 0; i <= round; i++)
            {
                float a = i * Mathf.PI * 2f / round;
                p[i] = new Vector2(radius + Mathf.Cos(a) * thick * 0.5f, Mathf.Sin(a) * thick * 0.5f);
            }
            return Make(name, p, sides);
        }

        private static Vector3 Turn(Vector2 p, float angle) => new(p.x * Mathf.Cos(angle), p.y, p.x * Mathf.Sin(angle));
    }
}
