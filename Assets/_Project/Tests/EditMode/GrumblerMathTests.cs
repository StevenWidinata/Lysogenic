using Lysogenic.Immune;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    /// <summary>Phase 26.3: the Grumbler's moves, and that there's always time to get above its acid.</summary>
    public sealed class GrumblerMathTests
    {
        [Test]
        public void EachStageAddsAMove()
        {
            Assert.That(GrumblerMath.MoveFor(1, 0), Is.EqualTo(GrumblerMath.Move.Lunge));
            Assert.That(GrumblerMath.MoveFor(1, 5), Is.EqualTo(GrumblerMath.Move.Lunge));
            Assert.That(GrumblerMath.MoveFor(2, 1), Is.EqualTo(GrumblerMath.Move.Flare));
            Assert.That(GrumblerMath.MoveFor(3, 0), Is.EqualTo(GrumblerMath.Move.Flood));
            Assert.That(GrumblerMath.MoveFor(3, 3), Is.EqualTo(GrumblerMath.Move.Flood), "round again");
        }

        [Test]
        public void ThereIsTimeToGetAboveTheAcid()
        {
            const float radius = 18f, swim = 5.5f;
            foreach (int stage in new[] { 2, 3 })
            {
                float down = GrumblerMath.Level(stage, false) * radius, up = GrumblerMath.Level(stage, true) * radius;
                Assert.That(up, Is.GreaterThan(down + 6f));
                Assert.That(up, Is.LessThan(radius * 0.5f), "and room left above it");
                float arrives = (up - down) / GrumblerMath.RiseSpeed;
                // From the puddle's edge, a second to take it in, then up.
                float climb = 1f + (up + 1f - down) / swim;
                Assert.That(climb, Is.LessThan(GrumblerMath.WarnSeconds(GrumblerMath.Move.Flare) + arrives), "a flare");
                Assert.That(arrives, Is.LessThan(GrumblerMath.WarnSeconds(GrumblerMath.Move.Flood)), "a flood is up before the lunge goes");
                Assert.That(arrives, Is.LessThan(GrumblerMath.FlareSeconds - 2f), "a flare stays up a while");
            }
        }

        [Test]
        public void TheNucleusComesClearWhileItStalls()
        {
            float drop = (GrumblerMath.Level(2, true) - GrumblerMath.Level(2, false)) * 18f;
            Assert.That(drop / GrumblerMath.DrainSpeed, Is.LessThan(GrumblerMath.DrainSeconds + 1f), "with a second and more of the stall left");
        }
    }
}
