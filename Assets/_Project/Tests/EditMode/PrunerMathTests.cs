using Lysogenic.Immune;
using Lysogenic.Infection;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    /// <summary>Phase 30.3: the Pruner's moves and patterns.</summary>
    public sealed class PrunerMathTests
    {
        [Test]
        public void ItListensFromTheStartWithASpikeMoreEachStage()
        {
            Assert.That(PrunerMath.MoveFor(1, 0), Is.EqualTo(PrunerMath.Move.Lunge));
            Assert.That(PrunerMath.MoveFor(1, 2), Is.EqualTo(PrunerMath.Move.Listen), "you learn it in stage 1");
            Assert.That(PrunerMath.MoveFor(3, 0), Is.EqualTo(PrunerMath.Move.Listen));
            for (int stage = 1; stage <= 3; stage++)
                for (int n = 0; n < 6; n++)
                {
                    string gaps = PrunerMath.PatternFor(stage, n);
                    Assert.That(new FiringLock(gaps).Spikes, Is.EqualTo(stage + 2));
                    Assert.That(gaps, Does.Contain("s").And.Contain("l"), "tapping evenly never does it");
                    Assert.That(gaps, Is.Not.EqualTo(PrunerMath.PatternFor(stage, n + 1)), "never the same twice running");
                }
            Assert.That(PrunerMath.PatternFor(3, 0).Length + 1, Is.LessThanOrEqualTo(PrunerMath.MostSpikes));
        }

        [Test]
        public void YouGetASecondTryAndTimeToStart()
        {
            Assert.That(PrunerMath.Tries, Is.GreaterThan(1));
            Assert.That(PrunerMath.WaitSeconds, Is.GreaterThan(FiringLock.GiveUp));
        }
    }
}
