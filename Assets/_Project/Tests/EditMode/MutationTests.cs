using System.Collections.Generic;
using System.Linq;
using Lysogenic.Game;
using Lysogenic.Infection;
using Lysogenic.Progression;
using NUnit.Framework;
using UnityEngine;

namespace Lysogenic.Tests
{
    public sealed class MutationTests
    {
        [SetUp]
        public void SetUp() => Genome.Restore(0, null);

        [TearDown]
        public void TearDown() => Genome.Restore(0, null);

        [Test]
        public void FiveBranchesOfFourWithRisingCosts()
        {
            Assert.That(MutationTree.All.Count, Is.EqualTo(18), "the slice's 12, plus 2 for the shape-shifter and 4 for the bacterium");
            Assert.That(MutationTree.All.Select(m => m.Id).Distinct().Count(), Is.EqualTo(18));
            foreach (Branch b in new[] { Branch.Entry, Branch.Stealth, Branch.Mobility, Branch.Disguise, Branch.Biofilm })
            {
                int last = 0;
                for (int t = 0; t < 4; t++)
                {
                    Mutation m = MutationTree.At(b, t);
                    Assert.That(m, Is.Not.Null, $"{b} tier {t}");
                    Assert.That(m.Cost, Is.GreaterThan(last));
                    last = m.Cost;
                }
            }
            Assert.That(MutationTree.TotalCost, Is.EqualTo(51));
        }

        [Test]
        public void YouNeedTheOneAboveAndTheMaterial()
        {
            Assert.That(Genome.Check(MutationTree.QuickLock), Is.EqualTo(Genome.Verdict.NeedsEarlier));
            Assert.That(Genome.Check(MutationTree.BlockSpike), Is.EqualTo(Genome.Verdict.TooExpensive));
            Genome.Earn(3, "test");
            Assert.That(Genome.Buy(MutationTree.BlockSpike), Is.True);
            Assert.That(Genome.Material, Is.EqualTo(1));
            Assert.That(Genome.Buy(MutationTree.BlockSpike), Is.False, "once only");
            Assert.That(Genome.Check(MutationTree.QuickLock), Is.EqualTo(Genome.Verdict.TooExpensive));
            Genome.Earn(3, "test");
            Assert.That(Genome.Buy(MutationTree.QuickLock), Is.True);
            Assert.That(Genome.Material, Is.EqualTo(0));
        }

        [Test]
        public void SpikesAreMutationsExceptTheWedge()
        {
            Assert.That(Genome.HasSpike(ReceptorShape.Wedge), Is.True);
            Assert.That(Genome.HasSpike(ReceptorShape.Block), Is.False);
            Assert.That(Genome.HasSpike(ReceptorShape.Star), Is.False);
            Genome.Grant(MutationTree.BlockSpike, MutationTree.QuickLock, MutationTree.StarSpike);
            Assert.That(Genome.HasSpike(ReceptorShape.Block), Is.True);
            Assert.That(Genome.HasSpike(ReceptorShape.Star), Is.True);
        }

        [Test]
        public void EffectsOnlyApplyOnceGrown()
        {
            Assert.That(Genome.SwimSpeed, Is.EqualTo(1f));
            Assert.That(Genome.MucusWriggles, Is.EqualTo(7));
            Genome.Grant(MutationTree.StrongTail, MutationTree.SureGrip);
            Assert.That(Genome.SwimSpeed, Is.GreaterThan(1f));
            Assert.That(Genome.MucusWriggles, Is.EqualTo(4));
            Assert.That(Genome.Visibility, Is.EqualTo(1f));
        }

        [Test]
        public void OnlyCurrentsAgainstYouAreWeakened()
        {
            Vector3 against = Genome.Headwind(new Vector3(0f, 0f, -10f), Vector3.forward, 0.5f);
            Assert.That(against.z, Is.EqualTo(-5f).Within(1e-4f));
            Vector3 with = Genome.Headwind(new Vector3(0f, 0f, 10f), Vector3.forward, 0.5f);
            Assert.That(with.z, Is.EqualTo(10f).Within(1e-4f));
            Vector3 across = Genome.Headwind(new Vector3(4f, 0f, -10f), Vector3.forward, 0.5f);
            Assert.That(across.x, Is.EqualTo(4f).Within(1e-4f), "the sideways part is untouched");
            Vector3 still = Genome.Headwind(new Vector3(0f, 0f, -10f), Vector3.zero, 0.5f);
            Assert.That(still.z, Is.EqualTo(-10f), "not swimming: you feel all of it");
        }

        [Test]
        public void RestoringDropsUnknownMutations()
        {
            Genome.Restore(9, new List<string> { MutationTree.Faint, "no-such-thing" });
            Assert.That(Genome.Material, Is.EqualTo(9));
            Assert.That(Genome.OwnedCount, Is.EqualTo(1));
        }

        [Test]
        public void TheGenomeIsSavedAndAnOldSaveStartsWithNone()
        {
            var s = GameState.NewGame("Zone_Lungs", "start");
            s.material = 7;
            s.mutations.Add(MutationTree.StrongTail);
            GameState back = GameState.FromJson(s.ToJson());
            Assert.That(back.material, Is.EqualTo(7));
            Assert.That(back.mutations, Is.EquivalentTo(new[] { MutationTree.StrongTail }));

            GameState old = GameState.FromJson("{\"version\":1,\"zone\":\"Zone_Lungs\",\"entrance\":\"start\"}");
            Assert.That(old.material, Is.EqualTo(0));
            Assert.That(old.mutations, Is.Empty);
        }

        [Test]
        public void APartPopsInFromNothingOvershootsAndSettles()
        {
            Assert.That(MutationLook.Pop01(0f), Is.EqualTo(0f).Within(1e-4f));
            Assert.That(MutationLook.Pop01(1f), Is.EqualTo(1f));
            Assert.That(MutationLook.Pop01(2f), Is.EqualTo(1f));
            float peak = 0f;
            for (float t = 0f; t <= 1f; t += 0.01f) peak = Mathf.Max(peak, MutationLook.Pop01(t));
            Assert.That(peak, Is.GreaterThan(1.05f).And.LessThan(1.2f), "a little past full size, not a big bounce");
        }
    }
}
