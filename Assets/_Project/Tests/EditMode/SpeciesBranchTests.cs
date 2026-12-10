using Lysogenic.Infection;
using Lysogenic.Progression;
using Lysogenic.World;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    /// <summary>Phase 16.5: each species' own mutation branch and its notebook page (GDD 3.3 and 6.7, decided 2026-12-10).</summary>
    public sealed class SpeciesBranchTests
    {
        [SetUp]
        public void SetUp()
        {
            Experience.Restore(LevelMath.TotalFor(5));
            PlayerSpecies.Restore(null, 0f);
            Genome.Restore(0, null);
        }

        [TearDown]
        public void TearDown()
        {
            Genome.Restore(0, null);
            Experience.Restore(0);
            PlayerSpecies.Restore(null, 0f);
        }

        [Test]
        public void EachSpeciesHasItsOwnBranchAndSharesStealthAndMobility()
        {
            Assert.That(MutationTree.BranchesFor(SpeciesCatalog.Virus), Is.EqualTo(new[] { Branch.Entry, Branch.Stealth, Branch.Mobility }));
            Assert.That(MutationTree.BranchesFor(SpeciesCatalog.ShapeShifter), Is.EqualTo(new[] { Branch.Disguise, Branch.Stealth, Branch.Mobility }));
            Assert.That(MutationTree.BranchesFor(SpeciesCatalog.Bacterium), Is.EqualTo(new[] { Branch.Biofilm, Branch.Stealth, Branch.Mobility }));
            foreach (string s in new[] { SpeciesCatalog.Virus, SpeciesCatalog.ShapeShifter, SpeciesCatalog.Bacterium })
                Assert.That(MutationTree.CostFor(s), Is.EqualTo(51), $"{s}'s tree costs the same as the others");

            // Disguise shares the spikes with Entry, at the same tiers.
            Assert.That(MutationTree.At(Branch.Disguise, 0).Id, Is.EqualTo(MutationTree.BlockSpike));
            Assert.That(MutationTree.At(Branch.Disguise, 1).Id, Is.EqualTo(MutationTree.LongShift));
            Assert.That(MutationTree.At(Branch.Disguise, 2).Id, Is.EqualTo(MutationTree.StarSpike));
            Assert.That(MutationTree.At(Branch.Disguise, 3).Id, Is.EqualTo(MutationTree.LastingShape));
        }

        [Test]
        public void TheVirusesShareTheirSpikesButNotTheRestOfTheirBranches()
        {
            Assert.That(PlayerSpecies.Switch(SpeciesCatalog.ShapeShifter), Is.True);
            Genome.Earn(20, "test");
            Assert.That(Genome.Check(MutationTree.LongShift), Is.EqualTo(Genome.Verdict.NeedsEarlier), "the Block spike comes first");
            Assert.That(Genome.Check(MutationTree.QuickLock), Is.EqualTo(Genome.Verdict.OtherSpecies), "the virus's own");
            Assert.That(Genome.Buy(MutationTree.BlockSpike), Is.True);
            Assert.That(Genome.Buy(MutationTree.LongShift), Is.True);
            Assert.That(Genome.Check(MutationTree.StarSpike), Is.EqualTo(Genome.Verdict.Ok), "Long shift opens the Star spike in Disguise");

            Assert.That(PlayerSpecies.Switch(SpeciesCatalog.Virus), Is.True);
            Assert.That(Genome.Check(MutationTree.BlockSpike), Is.EqualTo(Genome.Verdict.Owned), "grown once, yours as either virus");
            Assert.That(Genome.HasSpike(ReceptorShape.Block), Is.True);
            Assert.That(Genome.Check(MutationTree.QuickLock), Is.EqualTo(Genome.Verdict.Ok));
            Assert.That(Genome.Check(MutationTree.StarSpike), Is.EqualTo(Genome.Verdict.NeedsEarlier), "in Entry it needs Quick lock");
            Assert.That(Genome.Check(MutationTree.LastingShape), Is.EqualTo(Genome.Verdict.OtherSpecies));
            Assert.That(Genome.Check(MutationTree.LongShift), Is.EqualTo(Genome.Verdict.Owned), "what you grew stays yours");
        }

        [Test]
        public void TheBacteriumBuysOnlyFromBiofilmAndTheSharedBranches()
        {
            Assert.That(PlayerSpecies.Switch(SpeciesCatalog.Bacterium), Is.True);
            Genome.Earn(20, "test");
            Assert.That(Genome.Check(MutationTree.BlockSpike), Is.EqualTo(Genome.Verdict.OtherSpecies), "it has no spikes");
            Assert.That(Genome.Check(MutationTree.FastGrowth), Is.EqualTo(Genome.Verdict.NeedsEarlier));
            Assert.That(Genome.Buy(MutationTree.QuickPlanting), Is.True);
            Assert.That(Genome.Buy(MutationTree.FastGrowth), Is.True);
            Assert.That(Genome.Buy(MutationTree.QuietBurst), Is.True, "Stealth is shared");
        }

        [Test]
        public void TheNewMutationsDoWhatTheySay()
        {
            Assert.That(Genome.ShiftLostSeconds, Is.EqualTo(4f));
            Assert.That(Genome.NewShapeSeconds, Is.EqualTo(20f));
            Assert.That(Genome.PlantSeconds, Is.EqualTo(Colony.PlantTime));
            Assert.That(Genome.ScrapeSeconds, Is.EqualTo(ColonyMath.ScrapeTime));
            Assert.That(Genome.BloomRange, Is.EqualTo(ColonyMath.BloomRange));
            Assert.That(Genome.BloomSpores, Is.EqualTo(ColonyMath.SporesEach));

            Genome.Grant(MutationTree.BlockSpike, MutationTree.LongShift, MutationTree.StarSpike, MutationTree.LastingShape,
                MutationTree.QuickPlanting, MutationTree.FastGrowth, MutationTree.ToughMats, MutationTree.WideBloom);
            Assert.That(Genome.ShiftLostSeconds, Is.EqualTo(7f));
            Assert.That(Genome.NewShapeSeconds, Is.EqualTo(30f));
            Assert.That(Genome.PlantSeconds, Is.EqualTo(1f));
            Assert.That(Genome.ScrapeSeconds, Is.EqualTo(8f));
            Assert.That(Genome.BloomRange, Is.EqualTo(45f));
            Assert.That(Genome.BloomSpores, Is.EqualTo(3));

            int size = ColonyMath.Seedling;
            float timer = 0f;
            ColonyMath.Grow(ref size, ref timer, 40f, Genome.GrowthTimeShare);
            Assert.That(size, Is.EqualTo(ColonyMath.Mound), "a size every 40 s with Fast growth");
            Assert.That(ColonyMath.Until(ColonyMath.Mat, 0f, Genome.GrowthTimeShare), Is.EqualTo(60f).Within(1e-3f), "and buds every 60 s");
        }

        [Test]
        public void EachSpeciesPageFillsInWhenYouCanPlayIt()
        {
            Assert.That(NotebookCatalog.UnlockedBy(1), Is.Empty);
            Assert.That(NotebookCatalog.UnlockedBy(3), Is.EqualTo(new[] { NotebookCatalog.ShapeShifterPage }));
            Assert.That(NotebookCatalog.UnlockedBy(5), Is.EquivalentTo(new[] { NotebookCatalog.ShapeShifterPage, NotebookCatalog.BacteriumPage }));
            NotebookSlot bacterium = NotebookCatalog.Find(NotebookCatalog.BacteriumPage);
            Assert.That(bacterium.Section, Is.EqualTo(NotebookSection.You));
            Assert.That(NotebookCatalog.FindHint(bacterium), Does.Contain("level 5"));
            Assert.That(bacterium.Entry.whatItIs, Does.Contain("Pseudomonas aeruginosa"));
            Assert.That(NotebookCatalog.Find(NotebookCatalog.ShapeShifterPage).Entry.whatItIs, Does.Contain("flu"));

            Encyclopedia.Restore(null);
            Assert.That(Encyclopedia.IsKnown(NotebookCatalog.ShapeShifterPage), Is.False, "not from the start");
            Assert.That(Encyclopedia.Learn(NotebookCatalog.ShapeShifterPage), Is.True);
            Assert.That(Encyclopedia.Lookup(NotebookCatalog.ShapeShifterPage).title, Is.EqualTo("The shape-shifter"));
            Encyclopedia.Restore(null);
        }
    }
}
