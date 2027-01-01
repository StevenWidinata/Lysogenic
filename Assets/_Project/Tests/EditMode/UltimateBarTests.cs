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

        // Screen width, plates: five for a virus, up to nine for a grown bacterium.
        [TestCase(1920f, 5)]
        [TestCase(1280f, 6)]
        [TestCase(1280f, 9)]
        [TestCase(1024f, 6)]
        [TestCase(800f, 8)]
        [TestCase(640f, 5)]
        [TestCase(360f, 5)]
        public void ACardAlongTheTopNeverSitsOnYourPlates(float screen, int plates)
        {
            var corner = new Rect(16f, 16f, plates * 36f + 96f, 66f);
            float top = 14f;
            Lysogenic.Dev.PlatesHud.TopCard(screen, corner, 620f, ref top, out float x, out float w);
            Assert.That(new Rect(x, top, w, 44f).Overlaps(corner), Is.False);
            Assert.That(x, Is.GreaterThanOrEqualTo(0f));
            Assert.That(x + w, Is.LessThanOrEqualTo(screen));
            Assert.That(w, Is.GreaterThanOrEqualTo(Mathf.Min(420f, screen - 40f)), "room to read");
        }
    }
}
