using Lysogenic.World;
using NUnit.Framework;
using UnityEngine;

namespace Lysogenic.Tests
{
    public sealed class TubePathTests
    {
        private static TubePath Circle(float radius, int points = 12, float tubeRadius = 2f)
        {
            var p = new Vector3[points];
            var r = new float[points];
            for (int i = 0; i < points; i++)
            {
                float a = i / (float)points * Mathf.PI * 2f;
                p[i] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius;
                r[i] = tubeRadius;
            }
            return new TubePath(p, r, 16);
        }

        [Test]
        public void LengthOfCircularLoopMatchesCircumference()
        {
            TubePath path = Circle(20f);
            Assert.That(path.Length, Is.EqualTo(2f * Mathf.PI * 20f).Within(0.5f));
        }

        [Test]
        public void EvaluateWrapsAroundTheLoop()
        {
            TubePath path = Circle(20f);
            Vector3 a = path.Evaluate(5f).Position;
            Vector3 b = path.Evaluate(5f + path.Length).Position;
            Vector3 c = path.Evaluate(5f - path.Length).Position;
            Assert.That(Vector3.Distance(a, b), Is.LessThan(1e-3f));
            Assert.That(Vector3.Distance(a, c), Is.LessThan(1e-3f));
        }

        [Test]
        public void NearestFindsTheCentreLineFromInsideTheTube()
        {
            TubePath path = Circle(20f);
            TubePath.Sample s = path.Nearest(new Vector3(21f, 0.5f, 0f));
            Assert.That(s.Position.x, Is.EqualTo(20f).Within(0.1f));
            Assert.That(Mathf.Abs(s.Position.z), Is.LessThan(0.3f));
        }

        [Test]
        public void FramesStayPerpendicularAndMeetAtTheSeam()
        {
            var p = new[] { new Vector3(0, 0, 0), new Vector3(30, 8, 0), new Vector3(40, -5, 30), new Vector3(5, 12, 35) };
            TubePath path = new TubePath(p, new[] { 3f, 2f, 4f, 3f }, 24);
            foreach (TubePath.Sample s in path.Samples)
            {
                Assert.That(Mathf.Abs(Vector3.Dot(s.Normal, s.Tangent)), Is.LessThan(1e-3f));
                Assert.That(s.Normal.magnitude, Is.EqualTo(1f).Within(1e-3f));
            }
            TubePath.Sample first = path.Samples[0], last = path.Samples[path.Samples.Count - 1];
            Assert.That(Vector3.Dot(first.Normal, last.Normal), Is.GreaterThan(0.95f), "the tube must not twist at the seam");
        }

        [Test]
        public void RadiusFollowsControlPoints()
        {
            var p = new[] { new Vector3(0, 0, 0), new Vector3(20, 0, 0), new Vector3(20, 0, 20), new Vector3(0, 0, 20) };
            TubePath path = new TubePath(p, new[] { 2f, 6f, 2f, 6f }, 16);
            Assert.That(path.Samples[0].Radius, Is.EqualTo(2f).Within(1e-3f));
            Assert.That(path.Samples[16].Radius, Is.EqualTo(6f).Within(1e-3f));
        }
    }
}
