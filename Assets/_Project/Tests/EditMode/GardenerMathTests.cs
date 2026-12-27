using Lysogenic.Immune;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    /// <summary>Phase 27.4: the Gardener's moves, and that there's time to reach shelter and to get out again.</summary>
    public sealed class GardenerMathTests
    {
        [Test]
        public void ItSpraysFromTheStartAndMowsAtTheEnd()
        {
            Assert.That(GardenerMath.MoveFor(1, 0), Is.EqualTo(GardenerMath.Move.Lunge));
            Assert.That(GardenerMath.MoveFor(1, 2), Is.EqualTo(GardenerMath.Move.Weed), "you learn the spray in stage 1");
            Assert.That(GardenerMath.MoveFor(2, 1), Is.EqualTo(GardenerMath.Move.Weed));
            Assert.That(GardenerMath.MoveFor(3, 0), Is.EqualTo(GardenerMath.Move.Mow));
            Assert.That(GardenerMath.MoveFor(3, 3), Is.EqualTo(GardenerMath.Move.Mow), "round again");
        }

        [Test]
        public void TheresTimeToHideAndTimeToLeave()
        {
            // Half way across its room at a swimmer's 7 m/s.
            Assert.That(18f / 7f, Is.LessThan(GardenerMath.WarnSeconds(GardenerMath.Move.Weed)));
            float crossed = 36f / GardenerMath.SpraySpeed, lunge = GardenerMath.WarnSeconds(GardenerMath.Move.Mow) - GardenerMath.MowSprayAt;
            Assert.That(crossed, Is.LessThan(lunge), "the spray is past before the lunge");
            Assert.That(lunge - 18f / GardenerMath.SpraySpeed, Is.GreaterThan(1f), "a second to get out of the patch");
        }
    }
}
