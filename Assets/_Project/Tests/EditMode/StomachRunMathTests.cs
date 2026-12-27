using Lysogenic.Game;
using NUnit.Framework;
using UnityEngine;

namespace Lysogenic.Tests
{
    /// <summary>Phase 26.4: the flood is always slower than you, whoever you are, and food shoves you out of its way.</summary>
    public sealed class StomachRunMathTests
    {
        [Test]
        public void TheFloodIsSlowerThanYouButNeverFarBehind()
        {
            foreach (float speed in new[] { 3.5f, 5.5f, 9f })
            {
                Assert.That(StomachRunMath.Rise(5f, speed), Is.LessThan(speed * 0.75f));
                Assert.That(StomachRunMath.Rise(40f, speed), Is.GreaterThan(StomachRunMath.Rise(5f, speed)).And.LessThan(speed));
            }
        }

        [Test]
        public void ALumpShovesYouAsideAndDown()
        {
            Vector3 push = StomachRunMath.Shove(new Vector3(0.5f, -1f, 0f), 3f);
            Assert.That(push.x, Is.GreaterThan(2f));
            Assert.That(push.y, Is.LessThan(-1f));
            Assert.That(StomachRunMath.Shove(new Vector3(0f, -1f, 0f), 3f).magnitude, Is.GreaterThan(2f), "dead under it too");
            Assert.That(StomachRunMath.Shove(new Vector3(3.1f, 0f, 0f), 3f), Is.EqualTo(Vector3.zero));
        }
    }
}
