using System.Collections.Generic;
using Lysogenic.World;
using NUnit.Framework;
using UnityEngine;

namespace Lysogenic.Tests
{
    /// <summary>Phase 25.5: the heart's wiring stays on the walls, joins up, and goes round the openings.</summary>
    public sealed class StrandMathTests
    {
        [Test]
        public void AFoldRunsOutToNothingAtBothEnds()
        {
            Assert.That(StrandMath.FoldShape(0f), Is.EqualTo(0f).Within(1e-3f));
            Assert.That(StrandMath.FoldShape(1f), Is.EqualTo(0f).Within(1e-3f));
            Assert.That(StrandMath.FoldShape(0.5f), Is.EqualTo(1f).Within(1e-3f));
            Assert.That(StrandMath.FoldShape(0.25f), Is.GreaterThan(0.75f));
        }

        private static readonly Vector3 Centre = new(3f, -2f, 5f);

        [Test]
        public void AStrandStaysOnTheWallAndEndsWhereItShould()
        {
            List<Vector3> p = StrandMath.AlongWall(Centre, 14f, Vector3.up, new Vector3(1f, -1f, 0.2f), 0.7f, 0.05f, 1f, null);
            foreach (Vector3 v in p) Assert.That(Vector3.Distance(v, Centre), Is.EqualTo(14f).Within(0.01f));
            Assert.That(Vector3.Distance(p[0], Centre + Vector3.up * 14f), Is.LessThan(0.01f));
            Assert.That(Vector3.Distance(p[^1], Centre + new Vector3(1f, -1f, 0.2f).normalized * 14f), Is.LessThan(0.01f));
            for (int i = 1; i < p.Count; i++) Assert.That(Vector3.Distance(p[i - 1], p[i]), Is.LessThan(1.4f), "no jumps");
        }

        [Test]
        public void ItGoesRoundAnOpeningInItsWay()
        {
            var opening = new Vector4(1f, 0f, 0f, 25f);
            // Straight through the middle of it, and nearly.
            foreach (float lift in new[] { 0f, 0.1f, 0.3f })
            {
                List<Vector3> p = StrandMath.AlongWall(Centre, 14f, new Vector3(0.3f, 1f, lift), new Vector3(0.3f, -1f, lift), 0.7f, 0.05f, 0f, new[] { opening });
                for (int i = 1; i < p.Count - 1; i++)
                    Assert.That(Vector3.Angle(p[i] - Centre, Vector3.right), Is.GreaterThanOrEqualTo(24.9f), $"point {i} of {p.Count}, lift {lift}");
            }
        }

        [Test]
        public void OppositeEndsDoNotBreakIt()
        {
            foreach (Vector3 v in StrandMath.AlongWall(Centre, 10f, Vector3.up, Vector3.down, 1f, 0f, 0f, null))
                Assert.That(float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z), Is.False);
        }
    }
}
