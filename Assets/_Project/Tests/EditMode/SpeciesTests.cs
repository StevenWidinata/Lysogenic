using Lysogenic.Game;
using Lysogenic.Progression;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    /// <summary>The species catalogue, which one you play, and the ultimate's charge (GDD 3.3).</summary>
    public sealed class SpeciesTests
    {
        [TearDown]
        public void TearDown()
        {
            Experience.Restore(0);
            PlayerSpecies.Restore(null, 0f);
        }

        [Test]
        public void EachSpeciesHasItsOwnStatsAndKit()
        {
            SpeciesInfo virus = SpeciesCatalog.Find(SpeciesCatalog.Virus);
            SpeciesInfo shifter = SpeciesCatalog.Find(SpeciesCatalog.ShapeShifter);
            SpeciesInfo bacterium = SpeciesCatalog.Find(SpeciesCatalog.Bacterium);
            Assert.That((virus.Plates, virus.Speed, virus.Skill, virus.Ultimate), Is.EqualTo((5, 1f, "Decoys", "Lytic storm")));
            Assert.That(shifter.Plates, Is.EqualTo(4), "fast but fragile");
            Assert.That(shifter.Speed, Is.GreaterThan(virus.Speed));
            Assert.That(bacterium.Plates, Is.GreaterThan(virus.Plates), "tough");
            Assert.That(bacterium.Speed, Is.LessThan(virus.Speed));
            Assert.That((shifter.Skill, shifter.Ultimate), Is.EqualTo(("Shift", "New shape")));
            Assert.That((bacterium.Skill, bacterium.Ultimate), Is.EqualTo(("Slime shield", "Bloom")));
            foreach (SpeciesInfo s in SpeciesCatalog.All) Assert.That(s.SkillCooldown, Is.GreaterThan(0f), s.Name);
        }

        [Test]
        public void YouCanOnlySwitchToASpeciesThatsUnlockedAndBuilt()
        {
            Experience.Restore(LevelMath.TotalFor(10));
            Assert.That(PlayerSpecies.CurrentId, Is.EqualTo(SpeciesCatalog.Virus));
            Assert.That(PlayerSpecies.PlateBonus, Is.EqualTo(0));
            foreach (SpeciesInfo s in SpeciesCatalog.All)
            {
                if (s.Id == SpeciesCatalog.Virus) continue;
                Assert.That(PlayerSpecies.Switch(s.Id), Is.EqualTo(s.Built), $"{s.Name} is {(s.Built ? "" : "not ")}playable yet");
                PlayerSpecies.Restore(null, 0f);
            }
            Assert.That(SpeciesCatalog.Next(SpeciesCatalog.Virus, 1), Is.EqualTo(SpeciesCatalog.Virus), "nothing else at level 1");
            Assert.That(PlayerSpecies.Switch("nothing"), Is.False);
        }

        [Test]
        public void TheUltimateChargesUpAndIsSpentWhole()
        {
            Assert.That(PlayerSpecies.UltimateReady, Is.False);
            Assert.That(PlayerSpecies.SpendCharge(), Is.False);
            PlayerSpecies.AddCharge(PlayerSpecies.ChargePerPop * 3);
            Assert.That(PlayerSpecies.UltimateReady, Is.False, "three pops isn't enough");
            PlayerSpecies.AddCharge(PlayerSpecies.ChargePerPop);
            Assert.That(PlayerSpecies.UltimateReady, Is.True, "four is");
            PlayerSpecies.AddCharge(5f);
            Assert.That(PlayerSpecies.Charge, Is.EqualTo(1f), "it doesn't overfill");
            Assert.That(PlayerSpecies.SpendCharge(), Is.True);
            Assert.That(PlayerSpecies.Charge, Is.EqualTo(0f));
            Assert.That(1f / PlayerSpecies.ChargePerInfection, Is.EqualTo(10f).Within(0.01f), "ten cells charge it");
        }

        [Test]
        public void TheSpeciesAndChargeAreSavedAndAnOldSaveIsTheVirus()
        {
            GameState s = GameState.NewGame("Zone_Lungs", "start");
            s.species = SpeciesCatalog.Virus;
            s.ultimateCharge = 0.4f;
            GameState back = GameState.FromJson(s.ToJson());
            Assert.That(back.species, Is.EqualTo(SpeciesCatalog.Virus));
            Assert.That(back.ultimateCharge, Is.EqualTo(0.4f));

            GameState old = GameState.FromJson("{\"version\":1,\"zone\":\"Zone_Lungs\"}");
            PlayerSpecies.Restore(old.species, old.ultimateCharge);
            Assert.That(PlayerSpecies.CurrentId, Is.EqualTo(SpeciesCatalog.Virus));
            Assert.That(PlayerSpecies.Charge, Is.EqualTo(0f));
            PlayerSpecies.Restore(SpeciesCatalog.Bacterium, 2f);
            Assert.That(PlayerSpecies.CurrentId, Is.EqualTo(SpeciesCatalog.Virus), "a species you can't play falls back to the virus");
            Assert.That(PlayerSpecies.Charge, Is.EqualTo(1f));
        }
    }
}
