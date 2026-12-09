using Lysogenic.Combat;
using Lysogenic.Progression;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    public sealed class LevelMathTests
    {
        [Test]
        public void EachLevelTakesTenMoreExpThanTheLast()
        {
            Assert.That(LevelMath.TotalFor(1), Is.EqualTo(0));
            Assert.That(LevelMath.TotalFor(2), Is.EqualTo(20));
            Assert.That(LevelMath.TotalFor(3), Is.EqualTo(50));
            Assert.That(LevelMath.TotalFor(4), Is.EqualTo(90));
            Assert.That(LevelMath.TotalFor(5), Is.EqualTo(140));
            for (int l = 1; l < 10; l++)
                Assert.That(LevelMath.TotalFor(l + 1) - LevelMath.TotalFor(l), Is.EqualTo(LevelMath.ExpToNext(l)));
        }

        [Test]
        public void YourLevelFollowsYourExp()
        {
            Assert.That(LevelMath.LevelFor(0), Is.EqualTo(1));
            Assert.That(LevelMath.LevelFor(19), Is.EqualTo(1));
            Assert.That(LevelMath.LevelFor(20), Is.EqualTo(2));
            Assert.That(LevelMath.LevelFor(139), Is.EqualTo(4));
            Assert.That(LevelMath.LevelFor(LevelMath.TotalFor(LevelMath.HeartGateLevel)), Is.EqualTo(5), "the heart gate's level");
            Assert.That(LevelMath.LevelFor(int.MaxValue / 2), Is.EqualTo(LevelMath.MaxLevel), "it stops at the top");
        }

        [Test]
        public void ProgressIsTheShareOfTheWayToTheNextLevel()
        {
            Assert.That(LevelMath.Progress(0), Is.EqualTo(0f));
            Assert.That(LevelMath.Progress(35), Is.EqualTo(0.5f).Within(1e-4f), "halfway from 20 to 50");
            Assert.That(LevelMath.Progress(LevelMath.TotalFor(LevelMath.MaxLevel)), Is.EqualTo(1f));
        }

        [Test]
        public void PlatesComeAtLevelsThreeSixAndTenUpToEight()
        {
            Assert.That(LevelMath.ExtraPlates(1), Is.EqualTo(0));
            Assert.That(LevelMath.ExtraPlates(2), Is.EqualTo(0));
            Assert.That(LevelMath.ExtraPlates(3), Is.EqualTo(1));
            Assert.That(LevelMath.ExtraPlates(6), Is.EqualTo(2));
            Assert.That(LevelMath.ExtraPlates(10), Is.EqualTo(3));
            Assert.That(PlateMath.StartingPlates + LevelMath.ExtraPlates(LevelMath.MaxLevel), Is.EqualTo(8), "never more than 8");
        }

        [Test]
        public void ALevelRaisesALittleOfEverything()
        {
            Assert.That(LevelMath.SpeedFactor(1), Is.EqualTo(1f));
            Assert.That(LevelMath.SpeedFactor(6), Is.EqualTo(1.1f).Within(1e-4f));
            Assert.That(LevelMath.RegrowFactor(1), Is.EqualTo(1f));
            Assert.That(LevelMath.RegrowFactor(5), Is.EqualTo(1.2f).Within(1e-4f));

            var wedge = new RamStats(2, 3f, 0.8f, 0f);
            RamStats one = LevelMath.Ram(wedge, 1);
            Assert.That(one.Damage, Is.EqualTo(2));
            Assert.That(one.Knockback, Is.EqualTo(3f));
            RamStats four = LevelMath.Ram(wedge, 4);
            Assert.That(four.Damage, Is.EqualTo(2), "no extra damage yet");
            Assert.That(four.Knockback, Is.GreaterThan(3f), "but a bigger shove");
            Assert.That(four.Stun, Is.GreaterThan(0.8f), "and a longer daze");
            Assert.That(LevelMath.Ram(wedge, 5).Damage, Is.EqualTo(3), "a point of damage at level 5");
        }

        [Test]
        public void AReturningCellPaysFullThenHalfThenNothing()
        {
            Assert.That(LevelMath.PopReward(10, 0), Is.EqualTo(10));
            Assert.That(LevelMath.PopReward(10, 1), Is.EqualTo(5));
            Assert.That(LevelMath.PopReward(10, 2), Is.EqualTo(0));
            Assert.That(LevelMath.PopReward(25, 5), Is.EqualTo(0));
        }

        [Test]
        public void GainingExpLevelsYouUpAndLoadingASaveDoesntCountAsGaining()
        {
            Experience.Restore(0);
            int levelled = 0, gainedTotal = 0;
            void OnLevel(int l) => levelled = l;
            void OnGain(int a, string w) => gainedTotal += a;
            Experience.LevelledUp += OnLevel;
            Experience.Gained += OnGain;
            try
            {
                Experience.Gain(15, "test");
                Assert.That(Experience.Level, Is.EqualTo(1));
                Assert.That(Experience.ToNextLevel, Is.EqualTo(5));
                Experience.Gain(40, "test");
                Assert.That(Experience.Level, Is.EqualTo(3), "55 exp is past 50");
                Assert.That(levelled, Is.EqualTo(3));
                Assert.That(gainedTotal, Is.EqualTo(55));

                levelled = 0;
                Experience.Restore(150);
                Assert.That(Experience.Level, Is.EqualTo(5));
                Assert.That(levelled, Is.EqualTo(0), "a save loading isn't a level-up");
            }
            finally
            {
                Experience.LevelledUp -= OnLevel;
                Experience.Gained -= OnGain;
                Experience.Restore(0);
            }
        }
    }
}
