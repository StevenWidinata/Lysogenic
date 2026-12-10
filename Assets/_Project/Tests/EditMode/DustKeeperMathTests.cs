using Lysogenic.Game;
using Lysogenic.Immune;
using Lysogenic.Infection;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    /// <summary>Phase 17.2: the dust keeper's stages, healing and reward, and a beaten boss in the save (GDD 6.12).</summary>
    public sealed class DustKeeperMathTests
    {
        [Test]
        public void EighteenHealthInThreeStagesOfSix()
        {
            Assert.That(DustKeeperMath.Health, Is.EqualTo(18));
            Assert.That(DustKeeperMath.StageFor(18), Is.EqualTo(1));
            Assert.That(DustKeeperMath.StageFor(13), Is.EqualTo(1));
            Assert.That(DustKeeperMath.StageFor(12), Is.EqualTo(2));
            Assert.That(DustKeeperMath.StageFor(7), Is.EqualTo(2));
            Assert.That(DustKeeperMath.StageFor(6), Is.EqualTo(3));
            Assert.That(DustKeeperMath.StageFor(1), Is.EqualTo(3));
            Assert.That(DustKeeperMath.StageTop(1), Is.EqualTo(18));
            Assert.That(DustKeeperMath.StageTop(2), Is.EqualTo(12));
            Assert.That(DustKeeperMath.StageTop(3), Is.EqualTo(6));
        }

        [Test]
        public void LeavingHealsItOnlyToTheTopOfTheStageYouReached()
        {
            Assert.That(DustKeeperMath.HealTo(15), Is.EqualTo(18));
            Assert.That(DustKeeperMath.HealTo(12), Is.EqualTo(12), "a beaten stage stays beaten");
            Assert.That(DustKeeperMath.HealTo(8), Is.EqualTo(12));
            Assert.That(DustKeeperMath.HealTo(2), Is.EqualTo(6));
        }

        [Test]
        public void SixUnseenCellsLeaveOnlyTheLastStage()
        {
            Assert.That(DustKeeperMath.SneakDamage * 9, Is.EqualTo(DustKeeperMath.Health), "a ninth each");
            Assert.That(DustKeeperMath.StageFor(DustKeeperMath.Health - 6 * DustKeeperMath.SneakDamage), Is.EqualTo(3));
        }

        [Test]
        public void ABeatenBossIsSavedAndItsPageFillsWhenYouBeatIt()
        {
            var s = new GameState { zone = "Zone_Lungs" };
            Assert.That(s.IsBossBeaten(DustKeeper.Id), Is.False);
            s.BeatBoss(DustKeeper.Id);
            s.BeatBoss(DustKeeper.Id);
            GameState back = GameState.FromJson(s.ToJson());
            Assert.That(back.IsBossBeaten(DustKeeper.Id), Is.True);
            Assert.That(back.bossesBeaten.Count, Is.EqualTo(1));
            Assert.That(GameState.FromJson("{\"version\":1,\"zone\":\"Zone_Lungs\"}").bossesBeaten, Is.Empty, "an old save has none");

            NotebookSlot page = NotebookCatalog.Find(NotebookCatalog.DustKeeperPage);
            Assert.That(page.Section, Is.EqualTo(NotebookSection.Immune));
            Assert.That(NotebookCatalog.FindHint(page), Is.EqualTo("Fills in when you beat it"));
        }
    }
}
