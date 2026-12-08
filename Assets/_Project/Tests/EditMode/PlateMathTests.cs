using Lysogenic.Combat;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    public sealed class PlateMathTests
    {
        [Test]
        public void YouStartWithFivePlates() => Assert.That(PlateMath.StartingPlates, Is.EqualTo(5));

        [Test]
        public void AHitKnocksPlatesOffButNeverBelowNone()
        {
            Assert.That(PlateMath.AfterHit(5, 2), Is.EqualTo(3));
            Assert.That(PlateMath.AfterHit(1, 2), Is.EqualTo(0));
            Assert.That(PlateMath.AfterHit(3, 0), Is.EqualTo(3));
            Assert.That(PlateMath.AfterHit(3, -2), Is.EqualTo(3), "a negative hit heals nothing");
        }

        [Test]
        public void YoureOnlyPoppedWithNoPlatesLeft()
        {
            Assert.That(PlateMath.IsPopped(0), Is.True);
            Assert.That(PlateMath.IsPopped(1), Is.False);
        }

        [Test]
        public void PlatesGrowBackOneAtATimeAsProgressBuildsUp()
        {
            (int plates, float progress) = PlateMath.Regrow(2, 5, 0f, 0.25f, 2f);
            Assert.That(plates, Is.EqualTo(2));
            Assert.That(progress, Is.EqualTo(0.5f).Within(1e-5f));

            (plates, progress) = PlateMath.Regrow(plates, 5, progress, 0.25f, 3f);
            Assert.That(plates, Is.EqualTo(3), "a whole plate once progress passes 1");
            Assert.That(progress, Is.EqualTo(0.25f).Within(1e-5f), "the rest carries over");
        }

        [Test]
        public void RegrowthStopsAtTheMostPlates()
        {
            (int plates, float progress) = PlateMath.Regrow(4, 5, 0.5f, 1f, 10f);
            Assert.That(plates, Is.EqualTo(5));
            Assert.That(progress, Is.EqualTo(0f), "nothing banked once you're full");

            (plates, progress) = PlateMath.Regrow(5, 5, 0f, 1f, 1f);
            Assert.That(plates, Is.EqualTo(5));
            Assert.That(progress, Is.EqualTo(0f));
        }

        [Test]
        public void NoTimeOrNoRateGrowsNothing()
        {
            Assert.That(PlateMath.Regrow(2, 5, 0.3f, 0f, 5f), Is.EqualTo((2, 0.3f)));
            Assert.That(PlateMath.Regrow(2, 5, 0.3f, 1f, 0f), Is.EqualTo((2, 0.3f)));
        }
    }
}
