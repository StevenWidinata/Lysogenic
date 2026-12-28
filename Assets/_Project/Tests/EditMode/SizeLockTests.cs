using Lysogenic.Infection;
using Lysogenic.World;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    public sealed class SizeLockTests
    {
        [Test]
        public void ItWantsTheOtherSizeHalfwayAndSticksToIt([Values(Size.Small, Size.Big)] Size first)
        {
            var size = new SizeLock(first);
            Assert.That(size.Wants, Is.EqualTo(first));
            Assert.That(size.Step(0.49f), Is.False);
            Assert.That(size.Step(0.5f), Is.True, "it says so once");
            Assert.That(size.Step(0.6f), Is.False);
            Assert.That(size.Step(0.2f), Is.False, "the lock drained while you were changing");
            Assert.That(size.Wants, Is.EqualTo(BodySize.After(first)));
            Assert.That(size.Wants, Is.Not.EqualTo(Size.Usual));
        }

        [Test]
        public void ThereIsTimeToBeSlowAtIt()
        {
            // The kidneys' numbers: 1.8 to 1.9 s to fill, 13 s of patience, and two seconds wrong at each size.
            var meter = new DockingMeter(1.9f, 13f);
            DockOutcome got = DockOutcome.Ongoing;
            for (float t = 0f; t < 20f && got == DockOutcome.Ongoing; t += 0.02f)
                got = meter.Step(0.02f, t > 2f && (meter.Lock < 0.5f && t < 4f || t > 5f));
            Assert.That(got, Is.EqualTo(DockOutcome.Entered));
        }
    }
}
