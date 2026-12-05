using Lysogenic.Body;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    public sealed class RhythmMathTests
    {
        private const float Eps = 1e-3f;

        [Test]
        public void CrossedSeesAMarkInsideOneStep()
        {
            Assert.That(RhythmMath.Crossed(0.30f, 0.45f, 0.4f), Is.True);
            Assert.That(RhythmMath.Crossed(0.30f, 0.35f, 0.4f), Is.False);
        }

        [Test]
        public void CrossedHandlesWrappingPastOne()
        {
            Assert.That(RhythmMath.Crossed(0.95f, 0.05f, 0f), Is.True, "a new beat");
            Assert.That(RhythmMath.Crossed(0.95f, 0.05f, 0.98f), Is.True);
            Assert.That(RhythmMath.Crossed(0.95f, 0.05f, 0.5f), Is.False);
            Assert.That(RhythmMath.Crossed(0.5f, 0.5f, 0.5f), Is.False, "no time passed");
        }

        [Test]
        public void CycleAt60PerMinuteWrapsOncePerSecond()
        {
            var c = new RhythmCycle(60f);
            int wraps = 0;
            for (int i = 0; i < 305; i++) // 3.05 s, clear of the wrap boundaries
            {
                float before = c.Advance(0.01f);
                if (before > c.Phase) wraps++;
            }
            Assert.That(wraps, Is.EqualTo(3));
        }

        [Test]
        public void CycleRateEasesTowardTargetWithoutJumping()
        {
            var c = new RhythmCycle(60f) { RateSharpness = 1.2f };
            c.TargetRate = 120f;
            c.Advance(0.1f);
            Assert.That(c.Rate, Is.GreaterThan(60f).And.LessThan(80f));
            for (int i = 0; i < 1000; i++) c.Advance(0.01f);
            Assert.That(c.Rate, Is.EqualTo(120f).Within(0.1f));
        }

        [Test]
        public void HeartPulsePeaksOnTheLubAndRestsBetweenBeats()
        {
            Assert.That(RhythmMath.HeartPulse(0f), Is.EqualTo(1f).Within(Eps));
            Assert.That(RhythmMath.HeartPulse(RhythmMath.DubAt), Is.EqualTo(0.6f).Within(0.02f));
            Assert.That(RhythmMath.HeartPulse(0.6f), Is.LessThan(0.01f));
            Assert.That(RhythmMath.HeartPulse(0.99f), Is.GreaterThan(0.8f), "the lub wraps round the loop");
        }

        [Test]
        public void LungsFillDuringTheInhaleAndEmptyAfter()
        {
            const float inhale = 0.4f;
            Assert.That(RhythmMath.BreathFullness(0f, inhale), Is.EqualTo(0f).Within(Eps));
            Assert.That(RhythmMath.BreathFullness(inhale, inhale), Is.EqualTo(1f).Within(Eps));
            Assert.That(RhythmMath.BreathFullness(0.2f, inhale), Is.EqualTo(0.5f).Within(Eps));
            Assert.That(RhythmMath.BreathFullness(0.999f, inhale), Is.LessThan(0.01f));
        }

        [Test]
        public void AirFlowsInOnTheInhaleAndOutOnTheExhale()
        {
            const float inhale = 0.4f;
            Assert.That(RhythmMath.BreathFlow(0.2f, inhale), Is.EqualTo(1f).Within(Eps));
            Assert.That(RhythmMath.BreathFlow(0.7f, inhale), Is.EqualTo(-1f).Within(Eps));
            Assert.That(RhythmMath.BreathFlow(0f, inhale), Is.EqualTo(0f).Within(Eps));
        }

        [Test]
        public void ValveOpensJustAfterTheBeatThenShuts()
        {
            Assert.That(RhythmMath.ValveOpen(0f, 0.45f), Is.EqualTo(0f));
            Assert.That(RhythmMath.ValveOpen(0.2f, 0.45f), Is.EqualTo(1f).Within(Eps));
            Assert.That(RhythmMath.ValveOpen(0.7f, 0.45f), Is.EqualTo(0f));
        }
    }
}
