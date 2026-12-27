using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>
    /// A Catmull-Rom curve through control points, each with its own radius: a closed loop, or an open run with two
    /// ends (a vessel between two junctions). Pre-sampled with rotation-minimising frames so a tube mesh built along
    /// it never twists. Plain C#, so it can be tested without a scene.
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
        public bool Closed { get; }
        public IReadOnlyList<Sample> Samples => samples;

        public TubePath(IReadOnlyList<Vector3> points, IReadOnlyList<float> radii, int stepsPerSegment = 16, bool closed = true)
        {
            int minPoints = closed ? 3 : 2;
            if (points == null || points.Count < minPoints)
                throw new ArgumentException(closed ? "A loop needs at least 3 points." : "An open path needs at least 2 points.", nameof(points));
            if (radii == null || radii.Count != points.Count) throw new ArgumentException("One radius per point.", nameof(radii));
            stepsPerSegment = Mathf.Max(2, stepsPerSegment);
            Closed = closed;

            int n = points.Count;
            int segments = closed ? n : n - 1;
            int count = segments * stepsPerSegment + (closed ? 0 : 1);
            samples = new Sample[count];

            for (int seg = 0; seg < segments; seg++)
            {
                Vector3 p0 = Point(points, seg - 1), p1 = Point(points, seg), p2 = Point(points, seg + 1), p3 = Point(points, seg + 2);
                float r0 = Radius(radii, seg - 1), r1 = Radius(radii, seg), r2 = Radius(radii, seg + 1), r3 = Radius(radii, seg + 2);
                for (int s = 0; s < stepsPerSegment; s++)
                {
                    float t = s / (float)stepsPerSegment;
                    ref Sample smp = ref samples[seg * stepsPerSegment + s];
                    smp.Position = CatmullRom(p0, p1, p2, p3, t);
                    smp.Radius = Mathf.Max(0.05f, CatmullRom(r0, r1, r2, r3, t));
                }
            }
            if (!closed)
            {
                samples[count - 1].Position = points[n - 1];
                samples[count - 1].Radius = Mathf.Max(0.05f, radii[n - 1]);
            }

            // Tangents and cumulative distance. An open path's ends look one way only.
            float dist = 0f;
            for (int i = 0; i < count; i++)
            {
                Vector3 prev = samples[closed ? (i - 1 + count) % count : Mathf.Max(0, i - 1)].Position;
                Vector3 next = samples[closed ? (i + 1) % count : Mathf.Min(count - 1, i + 1)].Position;
                samples[i].Tangent = (next - prev).normalized;
                samples[i].Distance = dist;
                if (closed || i < count - 1)
                    dist += Vector3.Distance(samples[i].Position, samples[(i + 1) % count].Position);
            }
            Length = dist;

            // Parallel transport of the normal. A loop then spreads its closing twist evenly so the seam matches.
            Vector3 t0 = samples[0].Tangent;
            Vector3 n0 = Vector3.Cross(t0, Mathf.Abs(Vector3.Dot(t0, Vector3.up)) > 0.9f ? Vector3.right : Vector3.up).normalized;
            samples[0].Normal = n0;
            for (int i = 1; i < count; i++)
                samples[i].Normal = Transport(samples[i - 1].Normal, samples[i - 1].Tangent, samples[i].Tangent);
            float twist = 0f;
            if (closed)
            {
                Vector3 closing = Transport(samples[count - 1].Normal, samples[count - 1].Tangent, t0);
                twist = Vector3.SignedAngle(closing, n0, t0);
            }
            for (int i = 0; i < count; i++)
            {
                float a = twist * i / count;
                samples[i].Normal = (Quaternion.AngleAxis(a, samples[i].Tangent) * samples[i].Normal).normalized;
                samples[i].Binormal = Vector3.Cross(samples[i].Tangent, samples[i].Normal).normalized;
            }

            Vector3 Point(IReadOnlyList<Vector3> pts, int i)
            {
                if (closed) return pts[(i % n + n) % n];
                // Past an open end, mirror the neighbour so the curve leaves the end point straight.
                if (i < 0) return 2f * pts[0] - pts[1];
                if (i >= n) return 2f * pts[n - 1] - pts[n - 2];
                return pts[i];
            }

            float Radius(IReadOnlyList<float> rs, int i) => closed ? rs[(i % n + n) % n] : rs[Mathf.Clamp(i, 0, n - 1)];
        }

        /// <summary>The frame at a distance along the path. A loop wraps around; an open path stops at its ends.</summary>
        public Sample Evaluate(float distance)
        {
            float d = Closed ? Mathf.Repeat(distance, Length) : Mathf.Clamp(distance, 0f, Length);
            int lo = 0, hi = samples.Length - 1;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) >> 1;
                if (samples[mid].Distance <= d) lo = mid; else hi = mid - 1;
            }
            if (!Closed && lo >= samples.Length - 1) return samples[samples.Length - 1];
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
            // Refine on the better of the two neighbouring segments (an open path has only one at each end).
            int last = samples.Length - 1;
            Sample s = samples[best];
            bool hasNext = Closed || best < last, hasPrev = Closed || best > 0;
            if (hasNext)
            {
                Sample next = samples[(best + 1) % samples.Length];
                float tNext = Project(s.Position, next.Position, position);
                if (tNext > 0f) return Lerp(s, next, tNext, s.Distance + tNext * Vector3.Distance(s.Position, next.Position));
            }
            if (hasPrev)
            {
                Sample prev = samples[(best - 1 + samples.Length) % samples.Length];
                float tPrev = Project(prev.Position, s.Position, position);
                if (tPrev < 1f)
                {
                    float d = prev.Distance + tPrev * Vector3.Distance(prev.Position, s.Position);
                    return Lerp(prev, s, tPrev, Closed ? Mathf.Repeat(d, Length) : d);
                }
            }
            return s;
        }

        /// <summary>
        /// How far past the nearer end a position lies, along the path's direction there (0 if it's beside the path,
        /// or the path is a loop). Lets an open vessel stop pushing once you've swum out of its mouth.
        /// </summary>
        public float BeyondEnds(Vector3 position) => Closed ? 0f : BeyondEnds(position, Nearest(position));

        /// <summary>
        /// The same, when you already have the <see cref="Nearest"/> sample. Only an end that is the nearest part of the
        /// path counts: a vessel that curves round behind its own start is still beside itself there, not past the end.
        /// </summary>
        public float BeyondEnds(Vector3 position, Sample nearest)
        {
            if (Closed) return 0f;
            Sample first = samples[0], last = samples[samples.Length - 1];
            if (nearest.Distance <= first.Distance + 0.01f) return Mathf.Max(0f, Vector3.Dot(first.Position - position, first.Tangent));
            if (nearest.Distance >= last.Distance - 0.01f) return Mathf.Max(0f, Vector3.Dot(position - last.Position, last.Tangent));
            return 0f;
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
