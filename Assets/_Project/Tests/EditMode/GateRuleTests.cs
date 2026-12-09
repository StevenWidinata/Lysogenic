using Lysogenic.Progression;
using Lysogenic.World;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    /// <summary>Organ gates need the organ before them taken over and a minimum level (GDD 6.11); species unlock by level.</summary>
    public sealed class GateRuleTests
    {
        private static readonly int Level5 = LevelMath.TotalFor(5);

        [Test]
        public void AGateNeedsBothTheOrganAndTheLevel()
        {
            Assert.That(GateRule.IsOpen(false, 5, 0), Is.False);
            Assert.That(GateRule.IsOpen(true, 5, Level5 - 1), Is.False, "one exp short");
            Assert.That(GateRule.IsOpen(false, 5, Level5), Is.False);
            Assert.That(GateRule.IsOpen(true, 5, Level5), Is.True);
            Assert.That(GateRule.IsOpen(true, 0, 0), Is.True, "no level needed");
        }

        [Test]
        public void ItSaysWhatsStillMissing()
        {
            Assert.That(GateRule.Missing("lungs", false, 5, 0), Is.EqualTo("take over the lungs and reach level 5 (you're level 1, 140 exp to go)"));
            Assert.That(GateRule.Missing("lungs", true, 5, 100), Is.EqualTo("reach level 5 (you're level 4, 40 exp to go)"));
            Assert.That(GateRule.Missing("lungs", false, 5, Level5 + 30), Is.EqualTo("take over the lungs"));
            Assert.That(GateRule.Missing("lungs", true, 5, Level5), Is.Null);
            Assert.That(GateRule.Capitalised("take over the lungs"), Is.EqualTo("Take over the lungs"));
        }

        [Test]
        public void TheHeartGateNeedsLevel5()
        {
            Assert.That(LevelMath.HeartGateLevel, Is.EqualTo(5));
        }

        [Test]
        public void SpeciesUnlockAtLevels3And5AndStayUnlocked()
        {
            Assert.That(SpeciesCatalog.All.Count, Is.EqualTo(3));
            Assert.That(SpeciesCatalog.IsUnlocked(SpeciesCatalog.Virus, 1), Is.True);
            Assert.That(SpeciesCatalog.IsUnlocked(SpeciesCatalog.ShapeShifter, 2), Is.False);
            Assert.That(SpeciesCatalog.IsUnlocked(SpeciesCatalog.ShapeShifter, 3), Is.True);
            Assert.That(SpeciesCatalog.IsUnlocked(SpeciesCatalog.Bacterium, 4), Is.False);
            Assert.That(SpeciesCatalog.IsUnlocked(SpeciesCatalog.Bacterium, 5), Is.True);
            Assert.That(SpeciesCatalog.IsUnlocked(SpeciesCatalog.Bacterium, 12), Is.True);
            Assert.That(SpeciesCatalog.IsUnlocked("nothing", 30), Is.False);
            Assert.That(SpeciesCatalog.UnlockedAt(3).Count, Is.EqualTo(1));
            Assert.That(SpeciesCatalog.UnlockedAt(3)[0].Id, Is.EqualTo(SpeciesCatalog.ShapeShifter));
            Assert.That(SpeciesCatalog.UnlockedAt(1), Is.Empty, "the virus is yours from the start");
            foreach (SpeciesInfo s in SpeciesCatalog.All)
                Assert.That(s.UnlockLevel, Is.LessThanOrEqualTo(LevelMath.HeartGateLevel), $"{s.Name} can be unlocked in the slice");
        }
    }
}
