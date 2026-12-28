using System.Collections.Generic;
using Lysogenic.Infection;
using NUnit.Framework;
using UnityEditor;

namespace Lysogenic.Tests
{
    /// <summary>The notebook's catalogue: every slice page, written the same way, and which ones pay material.</summary>
    public sealed class NotebookTests
    {
        [TearDown]
        public void TearDown() => Encyclopedia.Restore(null);

        [Test]
        public void TheSliceNotebookHasEveryPageOnce()
        {
            var ids = new HashSet<string>();
            foreach (NotebookSlot s in NotebookCatalog.All) Assert.That(ids.Add(s.Id), Is.True, $"{s.Id} twice");
            Assert.That(NotebookCatalog.All.Count, Is.EqualTo(55), "19, plus the shape-shifter's and the bacterium's pages, the dust keeper's, jackpot cells', four heart cells (25.2), the Pacekeeper's (25.3) four stomach cells (26.2), the mast cell and the Grumbler (26.3), four gut cells (27.3), the Paneth cell and the Gardener (27.4), three liver cells (28.2), the Kupffer cell and the Inspector (28.3), three kidney cells (29.2), the mesangial cell and the Sifter (29.3), three neurons (30.2), the microglia and the Pruner (30.3)");
        }

        [Test]
        public void EveryWrittenPageHasATitleAndAllThreeParts()
        {
            foreach (NotebookSlot s in NotebookCatalog.All)
            {
                if (s.Entry == null) continue;
                Assert.That(s.Entry.id, Is.EqualTo(s.Id));
                Assert.That(s.Entry.title, Is.Not.Empty, s.Id);
                Assert.That(s.Entry.whatItIs, Is.Not.Empty, s.Id);
                Assert.That(s.Entry.whatItDoes, Is.Not.Empty, s.Id);
                Assert.That(s.Entry.whatItMeansForYou, Is.Not.Empty, s.Id);
            }
        }

        [Test]
        public void OnlyCellsAndImmuneCellsPayForAScan()
        {
            foreach (NotebookSlot s in NotebookCatalog.All)
            {
                bool shouldPay = s.Find == NotebookFind.Scan && (s.Section == NotebookSection.Cells || s.Section == NotebookSection.Immune);
                Assert.That(s.PaysMaterial, Is.EqualTo(shouldPay), s.Id);
            }
            Assert.That(NotebookCatalog.PaysMaterial(NotebookCatalog.Trachea), Is.False);
            Assert.That(NotebookCatalog.PaysMaterial("lining-cell"), Is.True);
            Assert.That(NotebookCatalog.PaysMaterial("something-in-the-sandbox"), Is.True, "test rooms pay as cells do");
        }

        [Test]
        public void EveryCellTypeHasItsPageInTheCellsSection()
        {
            string[] guids = AssetDatabase.FindAssets("t:CellType", new[] { "Assets/_Project/Data/Cells" });
            Assert.That(guids.Length, Is.EqualTo(26), "five in the lungs, four each in the heart, the stomach and the gut, three each in the liver, the kidneys and the brain");
            foreach (string g in guids)
            {
                var type = AssetDatabase.LoadAssetAtPath<CellType>(AssetDatabase.GUIDToAssetPath(g));
                NotebookSlot slot = NotebookCatalog.Find(type.entry.id);
                Assert.That(slot, Is.Not.Null, type.entry.id);
                Assert.That(slot.Section, Is.EqualTo(NotebookSection.Cells));
            }
        }

        [Test]
        public void YourOwnPageIsAlwaysThereAndWrittenPagesComeBackFromASave()
        {
            Encyclopedia.Restore(null);
            Assert.That(Encyclopedia.IsKnown(NotebookCatalog.You), Is.True);
            Encyclopedia.Restore(new[] { NotebookCatalog.Mucus, NotebookCatalog.Fever });
            Assert.That(Encyclopedia.IsKnown(NotebookCatalog.You), Is.True);
            Assert.That(Encyclopedia.IsKnown(NotebookCatalog.Mucus), Is.True);
            Assert.That(Encyclopedia.Lookup(NotebookCatalog.Fever).title, Is.EqualTo("Fever"));
            Assert.That(Encyclopedia.Entries.Count, Is.EqualTo(3));
        }

        [Test]
        public void LearningAPageThatHappensToYouWorksOnce()
        {
            Encyclopedia.Restore(null);
            Assert.That(Encyclopedia.Learn(NotebookCatalog.Cough), Is.True);
            Assert.That(Encyclopedia.Learn(NotebookCatalog.Cough), Is.False);
            Assert.That(Encyclopedia.Learn("not-a-page"), Is.False);
        }
    }
}
