using System.Collections.Generic;
using Lysogenic.Combat;
using Lysogenic.Infection;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    /// <summary>Phase 33.1: which move each click and hold makes, what it does, and what a run of hits is worth.</summary>
    public sealed class ComboMathTests
    {
        [Test]
        public void FourClicksEndInAFlurry()
        {
            int step = 0;
            var moves = new List<ComboMove>();
            for (int i = 0; i < 5; i++)
            {
                ComboMove m = ComboMath.Next(step, false, false, false);
                moves.Add(m);
                step = ComboMath.StepAfter(m, step);
            }
            Assert.That(moves, Is.EqualTo(new[] { ComboMove.Hit, ComboMove.Hit, ComboMove.Hit, ComboMove.Flurry, ComboMove.Hit }), "and then it starts again");
        }

        [Test]
        public void AHoldIsADifferentFinisherAfterEachClick()
        {
            var moves = new HashSet<ComboMove>();
            for (int step = 0; step < ComboMath.ChainLength; step++)
            {
                ComboMove m = ComboMath.Next(step, true, false, false);
                Assert.That(moves.Add(m), Is.True, $"{m} twice");
                Assert.That(ComboMath.EndsChain(m), Is.True);
                Assert.That(ComboMath.StepAfter(m, step), Is.EqualTo(0));
            }
        }

        [Test]
        public void ADashCarriesTheChainOnAndAJumpClosesIt()
        {
            Assert.That(ComboMath.Next(1, false, true, false), Is.EqualTo(ComboMove.DashStrike));
            Assert.That(ComboMath.StepAfter(ComboMove.DashStrike, 1), Is.EqualTo(2));
            Assert.That(ComboMath.StepAfter(ComboMove.DashStrike, 3), Is.EqualTo(3), "it never runs past the end");
            Assert.That(ComboMath.Next(1, false, false, true), Is.EqualTo(ComboMove.Dive));
            Assert.That(ComboMath.Next(0, true, true, true), Is.EqualTo(ComboMove.Dive), "a jump wins");
            Assert.That(ComboMath.StepAfter(ComboMove.Dive, 1), Is.EqualTo(0));
        }

        [Test]
        public void EveryFinisherHitsHarderThanAClickForEveryGerm()
        {
            foreach (RamStats basic in new[] { CombatMath.Ram(ReceptorShape.Wedge), CombatMath.Ram(ReceptorShape.Block), CombatMath.Ram(ReceptorShape.Star), CombatMath.Jab, CombatMath.Lash })
                foreach (ComboMove m in System.Enum.GetValues(typeof(ComboMove)))
                {
                    RamStats s = ComboMath.Shape(basic, m, 0);
                    if (m == ComboMove.Hit)
                    {
                        Assert.That((s.Damage, s.Knockback, s.Stun, s.Spread), Is.EqualTo((basic.Damage, basic.Knockback, basic.Stun, basic.Spread)), "a click is your own attack");
                        continue;
                    }
                    Assert.That(s.Damage, Is.GreaterThan(basic.Damage), m.ToString());
                    Assert.That(s.Stun, Is.GreaterThanOrEqualTo(basic.Stun), m.ToString());
                }
        }

        [Test]
        public void ALongRunAddsDamageAndFillsTheUltimateFaster()
        {
            Assert.That(ComboMath.BonusDamage(4), Is.EqualTo(0));
            Assert.That(ComboMath.BonusDamage(5), Is.EqualTo(1));
            Assert.That(ComboMath.BonusDamage(10), Is.EqualTo(2));
            Assert.That(ComboMath.BonusDamage(500), Is.EqualTo(3), "it stops growing");
            Assert.That(ComboMath.Shape(CombatMath.Jab, ComboMove.Hit, 10).Damage, Is.EqualTo(CombatMath.Jab.Damage + 2));
            Assert.That(ComboMath.Charge(20), Is.GreaterThan(ComboMath.Charge(1)));
            Assert.That(ComboMath.Charge(500), Is.EqualTo(0.03f).Within(1e-4f));
        }

        [Test]
        public void ARunGrowsAndEndsWhenYouStopOrGetHit()
        {
            var run = new ComboRun();
            run.Add(1, 10f);
            run.Add(2, 11f);
            Assert.That(run.HitsAt(11f), Is.EqualTo(3));
            Assert.That(run.LeftAt(11f), Is.EqualTo(1f));
            Assert.That(run.HitsAt(11f + ComboMath.RunSeconds + 0.1f), Is.EqualTo(0), "too long without a hit");
            run.Add(1, 20f);
            Assert.That(run.HitsAt(20f), Is.EqualTo(1), "a new run starts from nothing");
            run.Break();
            Assert.That(run.HitsAt(20f), Is.EqualTo(0));
            run.Add(0, 21f);
            Assert.That(run.HitsAt(21f), Is.EqualTo(0), "a hit that didn't hurt doesn't count");
        }

        [Test]
        public void TheLashReachesAllRoundForTheFinishersThatDo()
        {
            foreach (ComboMove m in new[] { ComboMove.Flurry, ComboMove.Slam, ComboMove.Dive }) Assert.That(ComboMath.Sweep(m).halfAngle, Is.EqualTo(180f), m.ToString());
            Assert.That(ComboMath.Sweep(ComboMove.Skewer).reach, Is.GreaterThan(ComboMath.Sweep(ComboMove.Hit).reach));
            Assert.That(ComboMath.Sweep(ComboMove.Hit), Is.EqualTo((CombatMath.LashReach, CombatMath.LashHalfAngle)));
        }
    }
}
