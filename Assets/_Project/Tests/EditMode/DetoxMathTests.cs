using Lysogenic.World;
using NUnit.Framework;
using UnityEngine;

namespace Lysogenic.Tests
{
    /// <summary>Phase 28.1: the liver breaks down what stays put, warns first, and leaves whatever keeps moving alone.</summary>
    public sealed class DetoxMathTests
    {
        private static int PlatesLost(float seconds, float speed, bool among = true)
        {
            Vector3 stood = Vector3.zero, at = Vector3.zero;
            float still = 0f;
            int lost = 0;
            for (float t = 0f; t < seconds; t += 0.05f)
            {
                at += Vector3.forward * speed * 0.05f;
                if (DetoxMath.Tick(ref stood, ref still, at, among, 0.05f)) lost++;
            }
            return lost;
        }

        [Test]
        public void StoppingCostsAPlateAndThenAnotherSooner()
        {
            Assert.That(PlatesLost(DetoxMath.First - 0.5f, 0f), Is.EqualTo(0));
            Assert.That(PlatesLost(DetoxMath.First + 0.5f, 0f), Is.EqualTo(1));
            Assert.That(PlatesLost(DetoxMath.First + DetoxMath.Next + 0.5f, 0f), Is.EqualTo(2));
        }

        [Test]
        public void EvenASlowCrawlerIsLeftAloneAndSoIsAnyoneOutOfReach()
        {
            Assert.That(PlatesLost(60f, 1f), Is.EqualTo(0));
            Assert.That(PlatesLost(60f, 0f, among: false), Is.EqualTo(0));
        }

        [Test]
        public void YouAreWarnedForSecondsFirst()
        {
            Assert.That(DetoxMath.Hold(DetoxMath.Notice), Is.EqualTo(0f));
            Assert.That(DetoxMath.Hold(DetoxMath.First), Is.EqualTo(1f));
            Assert.That(DetoxMath.First - DetoxMath.Notice, Is.GreaterThanOrEqualTo(3f));
        }
    }
}
