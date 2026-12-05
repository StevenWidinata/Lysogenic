using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>
    /// A closed Catmull-Rom loop through control points, each with its own radius.
    /// Pre-sampled with rotation-minimising frames so a tube mesh built along it never twists.
    /// Plain C#, so it can be tested without a scene.
    /// </summary>
    public sealed class TubePath
    {
        public struct Sample
        {
            public Vector3 Position;
            public Vector3 Tangent;
            public Vector3 Normal;
            public Vector3 Binormal;
            public float Radius;
            public float Distance;
        }

        private readonly Sample[] samples;

        public float Length { get; }
        public IReadOnlyList<Sample> Samples => samples;

        public TubePath(IReadOnlyList<Vector3> points, IReadOnlyList<float> radii, int stepsPerSegment = 16)
        {
            if (points == null || points.Count < 3) throw new ArgumentException("A loop needs at least 3 points.", nameof(points));
            if (radii == null || radii.Count != points.Count) throw new ArgumentException("One radius per point.", nameof(radii));
            stepsPerSegment = Mathf.Max(2, stepsPerSegment);

            int n = points.Count;
            int count = n * stepsPerSegment;
            samples = new Sample[count];

            for (int seg = 0; seg < n; seg++)
            {
                Vector3 p0 = points[(seg - 1 + n) % n], p1 = points[seg], p2 = points[(seg + 1) % n], p3 = points[(seg + 2) % n];
                float r0 = radii[(seg - 1 + n) % n], r1 = radii[seg], r2 = radii[(seg + 1) % n], r3 = radii[(seg + 2) % n];
                for (int s = 0; s < stepsPerSegment; s++)
                {
                    float t = s / (float)stepsPerSegment;
                    ref Sample smp = ref samples[seg * stepsPerSegment + s];
                    smp.Position = CatmullRom(p0, p1, p2, p3, t);
                    smp.Radius = Mathf.Max(0.05f, CatmullRom(r0, r1, r2, r3, t));
                }
            }

            // Tangents and cumulative distance.
            float dist = 0f;
            for (int i = 0; i < count; i++)
            {
                Vector3 prev = samples[(i - 1 + count) % count].Position, next = samples[(i + 1) % count].Position;
                samples[i].Tangent = (next - prev).normalized;
                samples[i].Distance = dist;
                dist += Vector3.Distance(samples[i].Position, samples[(i + 1) % count].Position);
            }
            Length = dist;

            // Parallel transport of the normal, then spread the closing twist evenly so the seam matches.
            Vector3 t0 = samples[0].Tangent;
            Vector3 n0 = Vector3.Cross(t0, Mathf.Abs(Vector3.Dot(t0, Vector3.up)) > 0.9f ? Vector3.right : Vector3.up).normalized;
            samples[0].Normal = n0;
            for (int i = 1; i < count; i++)
                samples[i].Normal = Transport(samples[i - 1].Normal, samples[i - 1].Tangent, samples[i].Tangent);
            Vector3 closing = Transport(samples[count - 1].Normal, samples[count - 1].Tangent, t0);
            float twist = Vector3.SignedAngle(closing, n0, t0);
            for (int i = 0; i < count; i++)
            {
                float a = twist * i / count;
                samples[i].Normal = (Quaternion.AngleAxis(a, samples[i].Tangent) * samples[i].Normal).normalized;
                samples[i].Binormal = Vector3.Cross(samples[i].Tangent, samples[i].Normal).normalized;
            }
        }

        /// <summary>The frame at a distance along the loop (wraps around).</summary>
        public Sample Evaluate(float distance)
        {
            float d = Mathf.Repeat(distance, Length);
            int lo = 0, hi = samples.Length - 1;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) >> 1;
                if (samples[mid].Distance <= d) lo = mid; else hi = mid - 1;
            }
            Sample a = samples[lo], b = samples[(lo + 1) % samples.Length];
            float segLen = (lo + 1 < samples.Length ? b.Distance : Length) - a.Distance;
            float t = segLen > 1e-5f ? (d - a.Distance) / segLen : 0f;
            return Lerp(a, b, t, d);
        }

        /// <summary>The closest point on the centre line to a world position.</summary>
        public Sample Nearest(Vector3 position)
        {
            int best = 0;
            float bestSq = float.MaxValue;
            for (int i = 0; i < samples.Length; i++)
            {
                float sq = (samples[i].Position - position).sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; best = i; }
            }
            // Refine on the better of the two neighbouring segments.
            Sample s = samples[best];
            Sample prev = samples[(best - 1 + samples.Length) % samples.Length];
            Sample next = samples[(best + 1) % samples.Length];
            float tNext = Project(s.Position, next.Position, position);
            float tPrev = Project(prev.Position, s.Position, position);
            if (tNext > 0f)
                return Lerp(s, next, tNext, s.Distance + tNext * Vector3.Distance(s.Position, next.Position));
            if (tPrev < 1f)
                return Lerp(prev, s, tPrev, Mathf.Repeat(prev.Distance + tPrev * Vector3.Distance(prev.Position, s.Position), Length));
            return s;
        }

        private static float Project(Vector3 a, Vector3 b, Vector3 p)
        {
            Vector3 ab = b - a;
            float len = ab.sqrMagnitude;
            return len < 1e-8f ? 0f : Mathf.Clamp01(Vector3.Dot(p - a, ab) / len);
        }

        private static Sample Lerp(Sample a, Sample b, float t, float distance)
        {
            Vector3 tan = Vector3.Slerp(a.Tangent, b.Tangent, t).normalized;
            Vector3 nor = Vector3.Slerp(a.Normal, b.Normal, t);
            nor = (nor - Vector3.Dot(nor, tan) * tan).normalized;
            return new Sample
            {
                Position = Vector3.Lerp(a.Position, b.Position, t),
                Tangent = tan,
                Normal = nor,
                Binormal = Vector3.Cross(tan, nor),
                Radius = Mathf.Lerp(a.Radius, b.Radius, t),
                Distance = distance
            };
        }

        private static Vector3 Transport(Vector3 normal, Vector3 fromTangent, Vector3 toTangent)
        {
            Quaternion q = Quaternion.FromToRotation(fromTangent, toTangent);
            Vector3 n = q * normal;
            return (n - Vector3.Dot(n, toTangent) * toTangent).normalized;
        }

        private static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        private static float CatmullRom(float p0, float p1, float p2, float p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }
    }
}
