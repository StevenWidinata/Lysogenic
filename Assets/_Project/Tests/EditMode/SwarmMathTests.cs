using Lysogenic.Infection;
using NUnit.Framework;
using UnityEngine;

namespace Lysogenic.Tests
{
    public sealed class SwarmMathTests
    {
        [Test]
        public void SlotsAreUnitDirections()
        {
            for (int i = 0; i < 30; i++)
                Assert.That(SwarmMath.SlotDirection(i, 30).magnitude, Is.EqualTo(1f).Within(1e-4f));
        }

        [Test]
        public void NoTwoSlotsCrowdTogether()
        {
            const int n = 30;
            for (int i = 0; i < n; i++)
            for (int j = i + 1; j < n; j++)
                Assert.That(Vector3.Angle(SwarmMath.SlotDirection(i, n), SwarmMath.SlotDirection(j, n)), Is.GreaterThan(10f), $"{i} and {j}");
        }

        [Test]
        public void TheCloudIsWiderThanItIsTall()
        {
            float maxY = 0f;
            for (int i = 0; i < 30; i++) maxY = Mathf.Max(maxY, Mathf.Abs(SwarmMath.SlotDirection(i, 30).y));
            Assert.That(maxY, Is.LessThan(0.95f));
        }
    }
}
