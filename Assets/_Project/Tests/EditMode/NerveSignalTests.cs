using Lysogenic.World;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    /// <summary>Phase 30.1: a signal leaps from gap to gap, but only ever forwards, and gets there on time.</summary>
    public sealed class NerveSignalTests
    {
        [Test]
        public void ItNeverGoesBackAndKeepsTime()
        {
            float before = 0f, slowest = 100f, fastest = 0f;
            for (float t = 0.01f; t < 5f; t += 0.01f)
            {
                float d = NerveSignal.DistanceAt(t), speed = (d - before) / 0.01f;
                Assert.That(d, Is.GreaterThan(before));
                slowest = System.Math.Min(slowest, speed);
                fastest = System.Math.Max(fastest, speed);
                before = d;
            }
            Assert.That(before, Is.EqualTo(NerveSignal.Speed * 5f).Within(1.5f));
            Assert.That(slowest, Is.LessThan(NerveSignal.Speed * 0.6f), "a hitch at each gap");
            Assert.That(fastest, Is.GreaterThan(NerveSignal.Speed * 1.4f), "and a leap between them");
        }
    }
}
