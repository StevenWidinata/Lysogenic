using Lysogenic.World;
using NUnit.Framework;
using UnityEngine;

namespace Lysogenic.Tests
{
    /// <summary>Phase 27.1: the gut's squeeze only ever pushes on, comes round regularly and leaves you time between.</summary>
    public sealed class PeristalsisMathTests
    {
        private const float Length = 120f;

        [Test]
        public void ItPushesJustAheadOfEachRingAndNowhereElse()
        {
            const float time = 7.3f;
            float ring = PeristalsisMath.RingAt(1, time, Length);
            Assert.That(PeristalsisMath.Push(ring + PeristalsisMath.Reach * 0.5f, time, Length), Is.EqualTo(1f).Within(0.01f));
            Assert.That(PeristalsisMath.Push(ring - 1f, time, Length), Is.EqualTo(0f), "behind it");
            Assert.That(PeristalsisMath.Push(ring + PeristalsisMath.Reach + 1f, time, Length), Is.EqualTo(0f), "too far ahead");
        }

        [Test]
        public void AtAnySpotItsStillMostOfTheTimeSoYouCanGoBack()
        {
            int pushed = 0, all = 0;
            float cycle = PeristalsisMath.Spacing / PeristalsisMath.WaveSpeed;
            for (float t = 0f; t < cycle; t += 0.02f)
            {
                all++;
                float p = PeristalsisMath.Push(60f, t, Length);
                Assert.That(p, Is.InRange(0f, 1f));
                if (p > 0f) pushed++;
            }
            Assert.That(pushed / (float)all, Is.InRange(0.15f, 0.4f));
        }

        [Test]
        public void RingsGrowOutOfTheWallAtOneEndAndSinkBackAtTheOther()
        {
            Assert.That(PeristalsisMath.Tightness(0f, Length), Is.EqualTo(0f));
            Assert.That(PeristalsisMath.Tightness(Length * 0.5f, Length), Is.EqualTo(1f));
            Assert.That(PeristalsisMath.Tightness(Length, Length), Is.EqualTo(0f));
            Assert.That(PeristalsisMath.Tightness(Length + 10f, Length), Is.EqualTo(0f));
            for (float t = 0f; t < 6f; t += 0.1f)
                Assert.That(PeristalsisMath.RingAt(PeristalsisMath.Rings(Length), t, Length), Is.GreaterThanOrEqualTo(Length), "there's never one ring too few");
        }
    }
}
