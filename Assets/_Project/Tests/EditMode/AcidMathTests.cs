using Lysogenic.World;
using NUnit.Framework;
using UnityEngine;

namespace Lysogenic.Tests
{
    /// <summary>Phase 26.1: the acid's clock, its burn, the squeeze, and where a crumb floats.</summary>
    public sealed class AcidMathTests
    {
        [Test]
        public void ItGoesUpAndDownOnceACycleWithoutJumps()
        {
            float last = AcidMath.Fill(0f), top = 0f;
            for (float t = 0f; t <= AcidMath.Cycle * 2f; t += 0.05f)
            {
                float f = AcidMath.Fill(t);
                Assert.That(f, Is.InRange(0f, 1f));
                Assert.That(Mathf.Abs(f - last), Is.LessThan(0.01f), $"a jump at {t:0.0} s");
                last = f;
                top = Mathf.Max(top, f);
            }
            Assert.That(top, Is.EqualTo(1f));
            foreach (AcidMath.Stage s in System.Enum.GetValues(typeof(AcidMath.Stage)))
                Assert.That(AcidMath.StageAt(AcidMath.StartOf(s) + 0.01f), Is.EqualTo(s));
        }

        [Test]
        public void ItGrowlsOnlyJustBeforeItComesUp()
        {
            Assert.That(AcidMath.Warning(0f), Is.False);
            Assert.That(AcidMath.Warning(AcidMath.LowSeconds - AcidMath.WarnSeconds + 0.1f), Is.True);
            Assert.That(AcidMath.Warning(AcidMath.LowSeconds + 0.1f), Is.False);
            Assert.That(AcidMath.StageAt(AcidMath.LowSeconds - 0.1f), Is.EqualTo(AcidMath.Stage.Low), "time to move first");
        }

        [Test]
        public void ABriefDipCostsNothingAndStayingInCostsAPlateAtATime()
        {
            float burn = 0f;
            int burnt = 0, plates = 0;
            for (float t = 0f; t < 1.2f; t += 0.02f) plates += AcidMath.Step(ref burn, ref burnt, true, 0.02f) ? 1 : 0;
            Assert.That(plates, Is.EqualTo(0));
            for (float t = 0f; t < 1f; t += 0.02f) AcidMath.Step(ref burn, ref burnt, false, 0.02f);
            Assert.That(burn, Is.EqualTo(0f), "it wears off");
            for (float t = 0f; t < 6.9f; t += 0.02f) plates += AcidMath.Step(ref burn, ref burnt, true, 0.02f) ? 1 : 0;
            Assert.That(plates, Is.EqualTo(4), "1.5 s, then every 1.75 s");
        }

        [Test]
        public void TheSqueezeComesAndGoes()
        {
            Assert.That(AcidMath.Squeeze(5f), Is.EqualTo(0f));
            Assert.That(AcidMath.Squeeze(AcidMath.SqueezeEvery - AcidMath.SqueezeSeconds * 0.5f), Is.EqualTo(1f).Within(0.01f));
            Assert.That(AcidMath.Squeeze(AcidMath.SqueezeEvery + 0.1f), Is.EqualTo(0f));
        }

        [Test]
        public void ACrumbFloatsAtTheAcidsHeightAndStopsAtItsEnds()
        {
            var path = new[] { new Vector3(0f, -10f, 0f), new Vector3(4f, -2f, 0f), new Vector3(4f, 6f, 8f) };
            Assert.That(AcidMath.AtHeight(path, -20f), Is.EqualTo(path[0]));
            Assert.That(AcidMath.AtHeight(path, 20f), Is.EqualTo(path[2]));
            for (float y = -10f; y <= 6f; y += 0.5f) Assert.That(AcidMath.AtHeight(path, y).y, Is.EqualTo(y).Within(0.001f));
            Assert.That(AcidMath.AtHeight(path, -6f).x, Is.EqualTo(2f).Within(0.001f));
        }
    }
}
