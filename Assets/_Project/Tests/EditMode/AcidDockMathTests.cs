using Lysogenic.Infection;
using Lysogenic.World;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    /// <summary>Phase 26.2: acid close below a stomach cell loosens it, and there's time to use that.</summary>
    public sealed class AcidDockMathTests
    {
        [Test]
        public void TheCloserTheAcidTheLooserUntilItsCovered()
        {
            Assert.That(AcidDockMath.Looseness(float.PositiveInfinity), Is.EqualTo(0f), "any other cell");
            Assert.That(AcidDockMath.Looseness(AcidDockMath.Reach), Is.EqualTo(0f));
            Assert.That(AcidDockMath.Looseness(4f), Is.EqualTo(0.5f).Within(0.01f));
            Assert.That(AcidDockMath.Looseness(0f), Is.EqualTo(1f));
            Assert.That(AcidDockMath.Looseness(-0.1f), Is.EqualTo(0f), "clamped shut");
            Assert.That(AcidDockMath.LockRate(0f), Is.EqualTo(1f));
            Assert.That(AcidDockMath.LockRate(1f), Is.EqualTo(AcidDockMath.FastestLock));
            Assert.That(AcidDockMath.SuspicionRate(1f), Is.EqualTo(AcidDockMath.LeastSuspicion));
        }

        [Test]
        public void ItSaysHowLongUntilTheAcidIsHere()
        {
            float rising = AcidMath.StartOf(AcidMath.Stage.Rising);
            Assert.That(AcidMath.SecondsUntil(rising, 0.5f, 20f), Is.EqualTo(AcidMath.RiseSeconds / 2f).Within(0.2f));
            Assert.That(AcidMath.SecondsUntil(rising, 0.5f, 3f), Is.EqualTo(-1f), "not for a while");
            Assert.That(AcidMath.SecondsUntil(AcidMath.StartOf(AcidMath.Stage.High), 0.5f, 3f), Is.EqualTo(0f), "covered already");
        }

        [Test]
        public void ADockStartedAsTheAcidComesCanBeatIt()
        {
            // Halfway up, with the acid as far below as it starts to help: a lined-up spike gets in before it's covered.
            const float low = -45f, high = -6f, lockTime = 2.2f;
            foreach (float height in new[] { -30f, -22f, -14f })
            {
                float clock = AcidMath.StartOf(AcidMath.Stage.Rising);
                float Above() => height - (low + (high - low) * AcidMath.Fill(clock));
                while (Above() > AcidDockMath.Reach) clock += 0.02f;
                var meter = new DockingMeter(lockTime, 9f);
                var done = DockOutcome.Ongoing;
                for (; done == DockOutcome.Ongoing && Above() >= 0f; clock += 0.02f)
                {
                    float loose = AcidDockMath.Looseness(Above());
                    done = meter.Step(0.02f, true, AcidDockMath.LockRate(loose), AcidDockMath.SuspicionRate(loose));
                }
                Assert.That(done, Is.EqualTo(DockOutcome.Entered), $"at {height} m, with {Above():0.0} m to spare");
            }
        }
    }
}
