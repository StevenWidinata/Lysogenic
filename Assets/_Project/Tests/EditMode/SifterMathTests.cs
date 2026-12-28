using Lysogenic.Immune;
using Lysogenic.World;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    /// <summary>Phase 29.3: the Sifter's moves and orders, and that there's time to follow them.</summary>
    public sealed class SifterMathTests
    {
        [Test]
        public void ItSiftsFromTheStartWithAWaveMoreEachStage()
        {
            Assert.That(SifterMath.MoveFor(1, 0), Is.EqualTo(SifterMath.Move.Lunge));
            Assert.That(SifterMath.MoveFor(1, 2), Is.EqualTo(SifterMath.Move.Sift), "you learn it in stage 1");
            Assert.That(SifterMath.MoveFor(3, 0), Is.EqualTo(SifterMath.Move.Sift));
            for (int stage = 1; stage <= 3; stage++)
                for (int n = 0; n < 6; n++)
                {
                    Assert.That(SifterMath.OrderFor(stage, n).Length, Is.EqualTo(stage));
                    foreach (Size s in SifterMath.OrderFor(stage, n)) Assert.That(s, Is.Not.EqualTo(Size.Usual));
                }
            Assert.That(SifterMath.OrderFor(3, 0).Length, Is.LessThanOrEqualTo(SifterMath.MostWaves));
        }

        [Test]
        public void OneSizeNeverGetsYouThroughEverySift()
        {
            for (int stage = 1; stage <= 3; stage++)
                foreach (Size stay in new[] { Size.Small, Size.Big })
                {
                    bool caught = false;
                    for (int n = 0; n < 3; n++) foreach (Size s in SifterMath.OrderFor(stage, n)) caught |= s != stay;
                    Assert.That(caught, Is.True, $"stage {stage}, always {stay}");
                }
        }

        [Test]
        public void EachWaveIsGoneBeforeTheNextAndTheresTimeToChange()
        {
            float across = 36f / SifterMath.WaveSpeed;
            Assert.That(SifterMath.WaveGap, Is.GreaterThan(across + 0.1f));
            Assert.That(SifterMath.WaveGap, Is.GreaterThan(BodySize.ChangeSeconds + 1f), "to see it, press and change");
            Assert.That(SifterMath.WarnSeconds(SifterMath.Move.Sift, 3), Is.GreaterThan(SifterMath.WarnSeconds(SifterMath.Move.Sift, 1)));
        }
    }
}
