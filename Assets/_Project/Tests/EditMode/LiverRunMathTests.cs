using Lysogenic.Game;
using Lysogenic.World;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    /// <summary>Phase 28.4: the clock, and that a disguise lasts the longest trip there is.</summary>
    public sealed class LiverRunMathTests
    {
        [Test]
        public void AFedStoreBuysTimeButNotEndlessly()
        {
            Assert.That(LiverRunMath.AfterStore(10f), Is.EqualTo(10f + LiverRunMath.SecondsPerStore));
            Assert.That(LiverRunMath.AfterStore(45f), Is.EqualTo(LiverRunMath.MostSeconds));
        }

        [Test]
        public void ADisguiseLastsTheWayFromOneEndToTheOther()
        {
            // About 170 m, at a swimmer's 7 m/s.
            Assert.That(170f / 7f, Is.LessThan(FoodCoatMath.Lasts));
            Assert.That(LiverRunMath.StartSeconds, Is.GreaterThan(FoodCoatMath.Back * 2f), "time to lose one and fetch another");
        }
    }
}
