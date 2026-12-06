using Lysogenic.World;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    public sealed class CoughMathTests
    {
        [Test]
        public void AFitOfThreeBlastsTakesAboutSixSeconds()
        {
            Assert.That(CoughMath.Duration(3), Is.InRange(5.5f, 7f));
        }

        [Test]
        public void EachBlastFollowsADeepBreathIn()
        {
            int blastsSeen = 0;
            bool wasIn = false;
            float fullestBeforeBlast = 0f;
            for (float t = 0f; t < CoughMath.Duration(3); t += 0.01f)
            {
                CoughMath.Frame f = CoughMath.At(t, 3);
                if (f.InBlast && !wasIn)
                {
                    blastsSeen++;
                    Assert.That(fullestBeforeBlast, Is.GreaterThan(0.95f), "lungs full before blast " + blastsSeen);
                    fullestBeforeBlast = 0f;
                }
                if (!f.InBlast) fullestBeforeBlast = System.Math.Max(fullestBeforeBlast, f.Fullness);
                if (f.InBlast) Assert.That(f.Flow, Is.LessThan(0f), "air goes out during a blast");
                else Assert.That(f.Blast, Is.EqualTo(0f));
                wasIn = f.InBlast;
            }
            Assert.That(blastsSeen, Is.EqualTo(3));
        }

        [Test]
        public void BlastsHitHardThenTailOff()
        {
            float peak = CoughMath.At(CoughMath.Inhale + CoughMath.Blast * 0.15f, 3).Blast;
            float late = CoughMath.At(CoughMath.Inhale + CoughMath.Blast * 0.9f, 3).Blast;
            Assert.That(peak, Is.EqualTo(1f).Within(0.01f));
            Assert.That(late, Is.LessThan(0.2f));
        }

        [Test]
        public void AfterTheFitItsQuiet()
        {
            CoughMath.Frame f = CoughMath.At(CoughMath.Duration(3) + 1f, 3);
            Assert.That(f.Blast, Is.EqualTo(0f));
            Assert.That(f.InBlast, Is.False);
        }
    }
}
