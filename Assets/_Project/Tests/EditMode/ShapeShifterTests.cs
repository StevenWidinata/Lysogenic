using Lysogenic.Combat;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Progression;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    /// <summary>Phase 16.2: the shape-shifter's catalogue entry, its quick jab and its disguises (GDD 3.3).</summary>
    public sealed class ShapeShifterTests
    {
        [TearDown]
        public void TearDown()
        {
            Disguise.Clear();
            Experience.Restore(0);
            PlayerSpecies.Restore(null, 0f);
        }

        [Test]
        public void TheShapeShifterIsPlayableFromLevelThree()
        {
            SpeciesInfo s = SpeciesCatalog.Find(SpeciesCatalog.ShapeShifter);
            Assert.That(s.Built, Is.True);
            Assert.That(s.Attack, Is.EqualTo(BasicAttack.QuickJab));
            Assert.That(s.AttackName, Is.EqualTo("Quick jab"));
            Assert.That(SpeciesCatalog.Find(SpeciesCatalog.Virus).AttackName, Is.EqualTo("Spike ram"));
            Assert.That(SpeciesCatalog.CanPlay(SpeciesCatalog.ShapeShifter, 2), Is.False);
            Assert.That(SpeciesCatalog.Next(SpeciesCatalog.Virus, 3), Is.EqualTo(SpeciesCatalog.ShapeShifter));
            Assert.That(SpeciesCatalog.Next(SpeciesCatalog.ShapeShifter, 3), Is.EqualTo(SpeciesCatalog.Virus), "back round to the virus");

            Experience.Restore(LevelMath.TotalFor(3));
            Assert.That(PlayerSpecies.Switch(SpeciesCatalog.ShapeShifter), Is.True);
            Assert.That(PlayerSpecies.PlateBonus, Is.EqualTo(-1), "4 plates against the virus's 5");
            Assert.That(PlayerSpecies.SpeedFactor, Is.EqualTo(1.25f));
            Assert.That(SpikeRam.QuickJab, Is.True);
        }

        [Test]
        public void TheQuickJabIsOnePointWithAnySpike()
        {
            foreach (ReceptorShape spike in System.Enum.GetValues(typeof(ReceptorShape)))
            {
                RamStats jab = CombatMath.Hit(spike, true);
                Assert.That(jab.Damage, Is.EqualTo(1), spike.ToString());
                Assert.That(jab.Spread, Is.EqualTo(0f), "it never spreads");
                Assert.That(jab.Knockback, Is.LessThan(CombatMath.Ram(ReceptorShape.Block).Knockback), "a light shove");
                Assert.That(CombatMath.Hit(spike, false).Damage, Is.EqualTo(CombatMath.Ram(spike).Damage), "the virus keeps its ram");
            }
            Assert.That(LevelMath.Ram(CombatMath.Jab, LevelMath.LevelsPerRamDamage).Damage, Is.EqualTo(2), "levels make it stronger too");
        }

        [Test]
        public void ShiftLosesTheAntibodiesForAFewSeconds()
        {
            Assert.That(Disguise.AntibodiesLostAt(10f), Is.False);
            Disguise.LoseAntibodies(4f, 10f);
            Assert.That(Disguise.AntibodiesLostAt(13.9f), Is.True);
            Assert.That(Disguise.AntibodiesLostAt(14.1f), Is.False);
            Assert.That(Disguise.IsFresh(12f), Is.False, "Shift doesn't make spikes fresh");
        }

        [Test]
        public void NewShapeMakesEverySpikeFreshForAWhile()
        {
            var memory = new SpikeMemory();
            memory.Set(ReceptorShape.Wedge, 0.9f);
            memory.Set(ReceptorShape.Block, 0.1f);
            Assert.That(Disguise.Recognises(memory, ReceptorShape.Wedge, 5f), Is.True);
            Assert.That(Disguise.Recognises(memory, ReceptorShape.Block, 5f), Is.False, "never learned");

            Disguise.WearNewShape(20f, 5f);
            Assert.That(Disguise.Recognises(memory, ReceptorShape.Wedge, 24.9f), Is.False, "learned, but it counts as fresh");
            Assert.That(Disguise.AntibodiesLostAt(24.9f), Is.True);
            Assert.That(Disguise.Recognises(memory, ReceptorShape.Wedge, 25.1f), Is.True, "worn off");

            Disguise.WearNewShape(5f, 6f);
            Assert.That(Disguise.FreshUntil, Is.EqualTo(25f), "a shorter one never cuts it short");
            Disguise.Clear();
            Assert.That(Disguise.IsFresh(6f), Is.False);
        }
    }
}
