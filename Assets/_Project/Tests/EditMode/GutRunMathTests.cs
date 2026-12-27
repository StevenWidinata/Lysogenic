using Lysogenic.Game;
using Lysogenic.World;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    /// <summary>Phase 27.5: the clock is tight but gives you time to reach and clear each patch.</summary>
    public sealed class GutRunMathTests
    {
        [Test]
        public void AWonPatchBuysTimeButNotEndlessly()
        {
            Assert.That(GutRunMath.AfterPatch(10f), Is.EqualTo(30f));
            Assert.That(GutRunMath.AfterPatch(35f), Is.EqualTo(GutRunMath.MostSeconds));
        }

        [Test]
        public void EvenOnePhageClearsAPatchInLessThanItEarns()
        {
            Assert.That(GutCrowdMath.ClearSeconds(1), Is.LessThan(GutRunMath.SecondsPerPatch * 0.6f));
            Assert.That(GutCrowdMath.ClearSeconds(GutRunMath.Phages) + GutCrowdMath.Bare, Is.LessThan(6f));
        }
    }
}
