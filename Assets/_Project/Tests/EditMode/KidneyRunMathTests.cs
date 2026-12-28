using Lysogenic.Game;
using Lysogenic.World;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    /// <summary>Phase 29.4: the flood's pace, where it washes you back to, and changing size once the kidneys are yours.</summary>
    public sealed class KidneyRunMathTests
    {
        [Test]
        public void ItsSlowerThanYouAndCatchesUpWhenYoureFarAhead()
        {
            foreach (float speed in new[] { 4f, 5.5f, 9f })
            {
                Assert.That(KidneyRunMath.Speed(5f, speed, 0f), Is.LessThan(speed * 0.8f));
                Assert.That(KidneyRunMath.Speed(30f, speed, 0f), Is.InRange(speed, speed * 1.3f), "it closes in, but not in a rush");
                Assert.That(KidneyRunMath.Speed(5f, speed, 3f), Is.EqualTo(KidneyRunMath.Speed(5f, speed, 0f) + 3f).Within(0.001f), "the current carries it too");
            }
        }

        [Test]
        public void ItWashesYouBackToTheLastChamberYouGotTo()
        {
            float[] stops = { 0f, 40f, 100f, 160f };
            Assert.That(KidneyRunMath.StopBefore(stops, 0f), Is.EqualTo(0));
            Assert.That(KidneyRunMath.StopBefore(stops, 39f), Is.EqualTo(0));
            Assert.That(KidneyRunMath.StopBefore(stops, 40f), Is.EqualTo(1));
            Assert.That(KidneyRunMath.StopBefore(stops, 159f), Is.EqualTo(2));
            Assert.That(KidneyRunMath.StopBefore(stops, 500f), Is.EqualTo(3));
        }

        [Test]
        public void OnceTheKidneysAreYoursItGoesRoundAllThreeSizesOutsideThem()
        {
            BodySize.Everywhere = false;
            BodySize.Enter(false);
            try
            {
                Assert.That(BodySize.Change(), Is.False, "not yet");
                BodySize.Everywhere = true;
                foreach (Size want in new[] { Size.Small, Size.Big, Size.Usual, Size.Small })
                {
                    Assert.That(BodySize.Change(), Is.True);
                    Assert.That(BodySize.Now, Is.EqualTo(want));
                }
                BodySize.Everywhere = false;
                Assert.That(BodySize.Now, Is.EqualTo(Size.Usual), "a new game starts you at your usual size");
            }
            finally { BodySize.Everywhere = false; }
        }
    }
}
