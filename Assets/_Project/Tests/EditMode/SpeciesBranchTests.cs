using System.Collections.Generic;
using System.Linq;
using Lysogenic.Game;
using Lysogenic.Infection;
using Lysogenic.Progression;
using Lysogenic.World;
using NUnit.Framework;
using UnityEngine;

namespace Lysogenic.Tests
{
    /// <summary>Each germ's own mutation tree (Phase 36.3), what the mutations do, and its notebook page (GDD 3.3 and 6.7).</summary>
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

        private static readonly string[] Germs = { SpeciesCatalog.Virus, SpeciesCatalog.ShapeShifter, SpeciesCatalog.Bacterium };

        [Test]
        public void EveryGermHasATreeOfSixteenAndAllCostTheSame()
        {
            Assert.That(MutationTree.All.Select(m => m.Id), Is.Unique);
            Assert.That(MutationTree.All.Select(m => m.Name), Is.Unique);
            Assert.That(MutationTree.All.Count, Is.EqualTo(42), "the older 18 and 8 new ones for each germ");
            foreach (string g in Germs)
            {
                GermTree t = MutationTree.For(g);
                Assert.That(t.Germ, Is.EqualTo(g));
                Assert.That(t.Nodes.Count, Is.EqualTo(16), g);
                Assert.That(t.Nodes.Select(n => n.Id), Is.Unique, g);
                Assert.That(t.Cost, Is.EqualTo(65), $"{g}'s tree costs the same as the others");
                Assert.That(t.Nodes.Count(n => MutationTree.Find(n.Id).Own == g), Is.EqualTo(8), $"{g}'s own powers");
                foreach (TreeNode n in t.Nodes)
                    Assert.That(MutationTree.Find(n.Id).Own, Is.Null.Or.EqualTo(g), $"{n.Id} on {g}'s tree works for it");
            }
            foreach (Mutation m in MutationTree.All)
                Assert.That(Germs.Any(g => MutationTree.For(g).Holds(m.Id)), Is.True, $"{m.Name} can be grown by somebody");
        }

        [Test]
        public void EveryTreeCanBeGrownWholeAndNothingOnItOverlaps()
        {
            foreach (string g in Germs)
            {
                GermTree t = MutationTree.For(g);
                var grown = new HashSet<string>();
                for (int round = 0; round < 16; round++)
                    foreach (TreeNode n in t.Nodes)
                        if (n.Needs.Length == 0 || n.Needs.Any(grown.Contains)) grown.Add(n.Id);
                Assert.That(grown.Count, Is.EqualTo(16), $"{g}: everything can be reached");
                foreach (TreeNode a in t.Nodes)
                {
                    Assert.That(Mathf.Abs(a.At.x), Is.LessThan(TreePicture.HalfWide - 12f), $"{a.Id} fits across");
                    Assert.That(Mathf.Abs(a.At.y), Is.LessThan(TreePicture.HalfHigh - 12f), $"{a.Id} fits up and down");
                    foreach (string need in a.Needs) Assert.That(t.Holds(need), Is.True, $"{a.Id} needs {need}");
                    foreach (TreeNode b in t.Nodes)
                        if (a != b) Assert.That((a.At - b.At).magnitude, Is.GreaterThan(24f), $"{g}: {a.Id} and {b.Id} are apart");
                }
            }
        }

        [Test]
        public void TheRoadsRunFromOneMutationToTheNext()
        {
            foreach (string g in Germs)
            {
                GermTree t = MutationTree.For(g);
                foreach (TreeNode n in t.Nodes)
                    foreach (string need in n.Needs)
                    {
                        var way = TreePicture.Way(t, t.Find(need), n);
                        Assert.That((way(0f) - t.Find(need).At).magnitude, Is.LessThan(1.5f), $"{g}: the road from {need} to {n.Id} starts there");
                        Assert.That((way(1f) - n.At).magnitude, Is.LessThan(1.5f), $"{g}: and ends there");
                    }
            }
        }

        [Test]
        public void TheArrowKeysReachEveryMutationFromAnyOther()
        {
            foreach (string g in Germs)
            {
                GermTree t = MutationTree.For(g);
                for (int start = 0; start < t.Nodes.Count; start++)
                {
                    var seen = new HashSet<int> { start };
                    var next = new Queue<int>(seen);
                    while (next.Count > 0)
                    {
                        int at = next.Dequeue();
                        foreach ((int x, int y) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                        {
                            int to = MutationScreen.Toward(t, at, x, y);
                            if (seen.Add(to)) next.Enqueue(to);
                        }
                    }
                    Assert.That(seen.Count, Is.EqualTo(16), $"{g}: from {t.Nodes[start].Id}, missing {string.Join(", ", t.Nodes.Where((_, i) => !seen.Contains(i)).Select(n => n.Id))}");
                }
            }
        }

        [Test]
        public void YouCanCrossBetweenTheStrandsAtEveryRung()
        {
            Assert.That(PlayerSpecies.Switch(SpeciesCatalog.ShapeShifter), Is.True);
            Genome.Earn(20, "test");
            Assert.That(Genome.Check(MutationTree.QuickHands), Is.EqualTo(Genome.Verdict.NeedsEarlier));
            Assert.That(Genome.Buy(MutationTree.SlickCoat), Is.True);
            Assert.That(Genome.Buy(MutationTree.QuickShift), Is.True, "next on the same strand");
            Assert.That(Genome.Check(MutationTree.QuickHands), Is.EqualTo(Genome.Verdict.Ok), "and across the rung");
            Assert.That(Genome.Check(MutationTree.LongSpring), Is.EqualTo(Genome.Verdict.NeedsEarlier));
        }

        [Test]
        public void EachGermHasItsOwnBudgetFromEverythingYouFound()
        {
            Genome.Earn(20, "test");
            Assert.That(Genome.Buy(MutationTree.BlockSpike), Is.True);
            Assert.That(Genome.Buy(MutationTree.BigLitter), Is.True);
            Assert.That(Genome.Material, Is.EqualTo(15));
            Assert.That(PlayerSpecies.Switch(SpeciesCatalog.Bacterium), Is.True);
            Assert.That(Genome.Material, Is.EqualTo(20), "the bacterium has spent nothing");
            Assert.That(Genome.Check(MutationTree.BlockSpike), Is.EqualTo(Genome.Verdict.Owned));
            Assert.That(Genome.Check(MutationTree.QuickLock), Is.EqualTo(Genome.Verdict.OtherSpecies), "it has no spikes to lock");
            Assert.That(Genome.Works(MutationTree.BigLitter), Is.False, "the virus's own power stays with the virus");
            Assert.That(Genome.ExtraCopies, Is.EqualTo(0));
            Assert.That(Genome.Buy(MutationTree.StrongTail), Is.True);
            Assert.That(Genome.Material, Is.EqualTo(18));

            List<string> lines = Genome.SpentLines();
            Genome.Restore(0, new List<string>(Genome.OwnedIds), Genome.Found, lines);
            Assert.That(Genome.Material, Is.EqualTo(18), "saved and loaded");
            Assert.That(PlayerSpecies.Switch(SpeciesCatalog.Virus), Is.True);
            Assert.That(Genome.Material, Is.EqualTo(15));
            Assert.That(Genome.SwimSpeed, Is.GreaterThan(1f), "an older mutation works for whoever you are");
            Assert.That(Genome.ExtraCopies, Is.EqualTo(2));
        }

        [Test]
        public void AnOldSaveNeverLosesMaterial()
        {
            Genome.Restore(4, new[] { MutationTree.BlockSpike, MutationTree.StrongTail, MutationTree.Faint });
            foreach (string g in Germs)
            {
                Assert.That(PlayerSpecies.Switch(g) || PlayerSpecies.CurrentId == g, Is.True);
                Assert.That(Genome.Material, Is.GreaterThanOrEqualTo(4), $"{g} can spend at least what was left");
            }
        }

        [Test]
        public void EachGermsOwnPowersDoWhatTheySay()
        {
            Genome.Grant(MutationTree.All.Select(m => m.Id).ToArray());
            Assert.That(Genome.ExtraDecoys, Is.EqualTo(2));
            Assert.That(Genome.DecoyDaze, Is.EqualTo(3f));
            Assert.That(Genome.CellCharge, Is.EqualTo(2f));
            Assert.That(Genome.StormReach, Is.EqualTo(1.5f));
            Assert.That(Genome.StormDamage, Is.EqualTo(2));
            Assert.That(Genome.FinisherDamage, Is.EqualTo(2));
            Assert.That(Genome.PackSize, Is.EqualTo(2));
            Assert.That(Genome.AssemblySeconds, Is.EqualTo(20f));
            Assert.That(Genome.DodgesTwice || Genome.Ambushes || Genome.LeavesOldSkin || Genome.PumpsPoison, Is.False, "the others' powers don't work for the virus");
            Assert.That(Genome.CounterDamage + Genome.ToxinTicks + Genome.ExtraPlates, Is.EqualTo(0));

            PlayerSpecies.Switch(SpeciesCatalog.ShapeShifter);
            Assert.That(Genome.AttackWait, Is.EqualTo(0.67f));
            Assert.That(PlayerSpecies.Current.SkillCooldown * Genome.SkillShare, Is.EqualTo(5f).Within(0.01f));
            Assert.That(Genome.BreakFreeShare, Is.EqualTo(0.5f));
            Assert.That(Genome.StolenFaceSeconds, Is.EqualTo(4f));
            Assert.That(Genome.CounterDamage, Is.EqualTo(4));
            Assert.That(Genome.DodgesTwice && Genome.Ambushes && Genome.LeavesOldSkin, Is.True);
            Assert.That(Genome.ExtraCopies + Genome.PackSize, Is.EqualTo(0));

            PlayerSpecies.Switch(SpeciesCatalog.Bacterium);
            Assert.That(Genome.ExtraPlates, Is.EqualTo(1));
            Assert.That(Genome.ShieldTime, Is.EqualTo(2f));
            Assert.That(Genome.ShieldDaze, Is.EqualTo(2f));
            Assert.That(Genome.IronSeconds, Is.EqualTo(15f));
            Assert.That(Genome.LashExtra, Is.EqualTo(1.5f));
            Assert.That(Genome.ToxinTicks, Is.EqualTo(3));
            Assert.That(Genome.PumpsPoison, Is.True);
            Assert.That(Genome.QuorumDamage, Is.EqualTo(0), "no colony near");
            Genome.NearColony = true;
            Assert.That(Genome.QuorumDamage, Is.EqualTo(1));
            Assert.That(Genome.SwimSpeed, Is.EqualTo(1.2f * 1.15f).Within(1e-4f));
            Genome.NearColony = false;
        }

        [Test]
        public void EveryMutationHasAPictureAndEveryKindItsOwnLook()
        {
            foreach (Mutation m in MutationTree.All)
            {
                Assert.That(UiStyle.Art(m.Id), Is.Not.Null, $"{m.Name} has a picture");
                Assert.That(m.Effect, Is.Not.Empty);
            }
            var colours = new HashSet<Color>();
            for (Trait t = Trait.Attack; t <= Trait.Shell; t++)
            {
                Assert.That(UiStyle.Art(TraitLook.Icon(t)), Is.Not.Null, $"{t} has a picture");
                Assert.That(colours.Add(TraitLook.Colour(t)), Is.True, $"{t} has its own colour");
                foreach (string g in Germs) Assert.That(TraitLook.Word(t, g), Is.Not.Empty);
            }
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
