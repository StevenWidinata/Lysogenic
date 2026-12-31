using Lysogenic.Game;
using NUnit.Framework;
using UnityEngine;

namespace Lysogenic.Tests
{
    /// <summary>The ultimate's bar: what it says and where it sits, on small screens too.</summary>
    public sealed class UltimateBarTests
    {
        [TestCase(0f, "0%")]
        [TestCase(0.25f, "25%")]
        [TestCase(0.999f, "99%")]
        [TestCase(1f, "Ready")]
        public void ItSaysHowFullItIsAndNeverFullTooSoon(float charge, string says) =>
            Assert.That(UltimateBar.Amount(charge), Is.EqualTo(says));

        [Test]
        public void TenthsAddedUpReadAsWholeSteps()
        {
            float charge = 0f;
            for (int i = 1; i <= 9; i++)
            {
                charge += 0.1f;
                Assert.That(UltimateBar.Amount(charge), Is.EqualTo($"{i * 10}%"));
            }
        }

        [TestCase(1920f, 1080f)]
        [TestCase(1280f, 720f)]
        [TestCase(960f, 600f)]
        [TestCase(700f, 500f)]
        public void ItStaysOnScreenAndClearOfTheAlert(float w, float h)
        {
            UltimateBar.Place(w, h, out Rect skill, out Rect ultimate);
            Assert.That(ultimate.width, Is.GreaterThanOrEqualTo(150f));
            Assert.That(ultimate.xMin, Is.GreaterThanOrEqualTo(0f));
            Assert.That(ultimate.yMax, Is.LessThanOrEqualTo(h));
            Assert.That(ultimate.xMax, Is.LessThanOrEqualTo(w - 236f), "the alert is bottom right");
            if (skill.width > 0f) Assert.That(skill.xMax, Is.LessThan(ultimate.xMin));
        }
    }
}
