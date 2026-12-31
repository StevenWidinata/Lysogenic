using Lysogenic.Immune;
using NUnit.Framework;
using UnityEngine;

namespace Lysogenic.Tests
{
    /// <summary>The rules of the immune cells' own combos (Phase 33.2).</summary>
    public sealed class ChainMathTests
    {
        [Test]
        public void ANeutrophilSlashesThreeTimesWhileYouAreInReach()
        {
            Assert.That(ChainMath.SlashesAgain(1, 0, false, 5f, 13f), Is.True);
            Assert.That(ChainMath.SlashesAgain(2, 1, false, 5f, 13f), Is.True);
            Assert.That(ChainMath.SlashesAgain(3, 0, false, 5f, 13f), Is.False, "three, then it tires");
            Assert.That(ChainMath.SlashesAgain(1, 0, false, 14f, 13f), Is.False, "you got away");
        }

        [Test]
        public void TwoThatLandAreEnoughForIt() => Assert.That(ChainMath.SlashesAgain(2, 2, false, 5f, 13f), Is.False);

        [Test]
        public void ABrokenChainIsOverAndLeavesItOpenForLonger()
        {
            Assert.That(ChainMath.SlashesAgain(1, 0, true, 5f, 13f), Is.False);
            Assert.That(ChainMath.Rest(2f, true), Is.GreaterThan(ChainMath.Rest(2f, false)));
            Assert.That(ChainMath.Rest(2f, false), Is.EqualTo(2f));
        }

        [Test]
        public void ASlamReachesItsRingAndYourOwnSize()
        {
            Assert.That(ChainMath.InSlam(Vector3.zero, 4f, new Vector3(4.4f, 0f, 0f), 0.45f), Is.True);
            Assert.That(ChainMath.InSlam(Vector3.zero, 4f, new Vector3(4.5f, 0f, 0f), 0.45f), Is.False);
        }
    }
}
