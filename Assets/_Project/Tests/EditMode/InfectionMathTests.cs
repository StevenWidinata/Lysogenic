using Lysogenic.Infection;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    public sealed class InfectionMathTests
    {
        private const float Eps = 1e-3f;

        [Test]
        public void AngleErrorUsesTheShapesSymmetry()
        {
            // A Wedge looks the same every 120 degrees, so 118 off is really 2 off.
            Assert.That(ReceptorMath.AngleError(118f, 0f, ReceptorShape.Wedge), Is.EqualTo(-2f).Within(Eps));
            Assert.That(ReceptorMath.AngleError(10f, 0f, ReceptorShape.Wedge), Is.EqualTo(10f).Within(Eps));
            // A Block every 90.
            Assert.That(ReceptorMath.AngleError(95f, 0f, ReceptorShape.Block), Is.EqualTo(5f).Within(Eps));
        }

        [Test]
        public void AngleErrorIsNeverMoreThanHalfTheSymmetry()
        {
            for (float a = -720f; a <= 720f; a += 7.3f)
            {
                float e = ReceptorMath.AngleError(a, 33f, ReceptorShape.Star);
                Assert.That(e, Is.InRange(-36f - Eps, 36f + Eps));
            }
        }

        [Test]
        public void OnlyTheSameShapeFits()
        {
            Assert.That(ReceptorMath.Fits(ReceptorShape.Wedge, ReceptorShape.Wedge), Is.True);
            Assert.That(ReceptorMath.Fits(ReceptorShape.Wedge, ReceptorShape.Block), Is.False);
        }

        [Test]
        public void FittingTheWholeTimeGetsYouIn()
        {
            var m = new DockingMeter(lockTime: 1f, suspicionTime: 5f);
            DockOutcome result = DockOutcome.Ongoing;
            for (int i = 0; i < 120 && result == DockOutcome.Ongoing; i++) result = m.Step(0.01f, fits: true);
            Assert.That(result, Is.EqualTo(DockOutcome.Entered));
            Assert.That(m.Suspicion, Is.LessThan(0.25f));
        }

        [Test]
        public void NeverFittingGetsYouThrownOff()
        {
            var m = new DockingMeter(lockTime: 1f, suspicionTime: 5f, misfitMultiplier: 2.5f);
            DockOutcome result = DockOutcome.Ongoing;
            float t = 0f;
            while (result == DockOutcome.Ongoing && t < 10f)
            {
                result = m.Step(0.01f, fits: false);
                t += 0.01f;
            }
            Assert.That(result, Is.EqualTo(DockOutcome.Rejected));
            Assert.That(t, Is.EqualTo(2f).Within(0.05f), "5 s of suspicion at 2.5x");
        }

        [Test]
        public void LosingTheFitDrainsTheLockSlowly()
        {
            var m = new DockingMeter(lockTime: 1f, suspicionTime: 100f, drainShare: 0.5f);
            for (int i = 0; i < 50; i++) m.Step(0.01f, true);
            Assert.That(m.Lock, Is.EqualTo(0.5f).Within(Eps));
            for (int i = 0; i < 20; i++) m.Step(0.01f, false);
            Assert.That(m.Lock, Is.EqualTo(0.4f).Within(Eps));
        }
    }
}
