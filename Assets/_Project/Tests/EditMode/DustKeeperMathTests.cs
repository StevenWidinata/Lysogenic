using Lysogenic.Game;
using Lysogenic.Immune;
using Lysogenic.Infection;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    /// <summary>
    /// Phase 17.2: the dust keeper's stages, healing and reward, and a beaten boss in the save (GDD 6.12). Phase 17.3:
    /// the order of its moves, the slam's ring, the big breath's pull, and the arena getting harder.
    /// </summary>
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

        // ---- Phase 17.3 (decided 2026-12-10) ----

        [Test]
        public void EachStageAddsAMoveInAFixedOrder()
        {
            var lunge = DustKeeperMath.Move.Lunge;
            var slam = DustKeeperMath.Move.Slam;
            var breath = DustKeeperMath.Move.Breath;
            for (int i = 0; i < 4; i++) Assert.That(DustKeeperMath.MoveFor(1, i), Is.EqualTo(lunge), "stage 1 lunges only");
            Assert.That(new[] { DustKeeperMath.MoveFor(2, 0), DustKeeperMath.MoveFor(2, 1), DustKeeperMath.MoveFor(2, 2), DustKeeperMath.MoveFor(2, 3) },
                Is.EqualTo(new[] { lunge, slam, lunge, slam }), "stage 2 alternates");
            Assert.That(new[] { DustKeeperMath.MoveFor(3, 0), DustKeeperMath.MoveFor(3, 1), DustKeeperMath.MoveFor(3, 2), DustKeeperMath.MoveFor(3, 3) },
                Is.EqualTo(new[] { lunge, slam, breath, lunge }), "stage 3: lunge, slam, big breath");
        }

        [Test]
        public void TheSlamWarnsThenItsRingCrossesTheArenaInTwoSeconds()
        {
            Assert.That(DustKeeperMath.SlamWarn, Is.EqualTo(1.2f));
            Assert.That(DustKeeperMath.SlamPlates, Is.EqualTo(1), "like a neutrophil's lunge");
            Assert.That(DustKeeperMath.RingFront(0f), Is.EqualTo(0f));
            Assert.That(DustKeeperMath.RingFront(1f), Is.EqualTo(90f).Within(0.01f));
            Assert.That(DustKeeperMath.RingFront(2f), Is.EqualTo(180f).Within(0.01f), "the far side in 2 s");
            Assert.That(DustKeeperMath.RingFront(5f), Is.EqualTo(180f).Within(0.01f));
            Assert.That(DustKeeperMath.InRing(85f, 90f), Is.True, "just behind the front");
            Assert.That(DustKeeperMath.InRing(95f, 90f), Is.False, "not reached yet");
            Assert.That(DustKeeperMath.InRing(60f, 90f), Is.False, "already passed");
        }

        [Test]
        public void TheBigBreathIsALittleSlowerThanYouSwim()
        {
            Assert.That(DustKeeperMath.BreathTime, Is.EqualTo(3f));
            Assert.That(DustKeeperMath.BreathPull(5.5f), Is.LessThan(5.5f), "swimming straight away escapes");
            Assert.That(DustKeeperMath.BreathPull(5.5f), Is.GreaterThan(5.5f * 0.6f), "drifting doesn't");
            Assert.That(DustKeeperMath.BreathPull(10f), Is.EqualTo(8f).Within(0.001f), "it scales with your speed");
        }

        [Test]
        public void TheArenaBreathesFasterAndGrowsMucusInLaterStages()
        {
            Assert.That(DustKeeperMath.BreathSpeed(1), Is.EqualTo(1f));
            Assert.That(DustKeeperMath.BreathSpeed(2), Is.EqualTo(1.3f));
            Assert.That(DustKeeperMath.BreathSpeed(3), Is.EqualTo(1.6f));
            Assert.That(DustKeeperMath.MucusFor(1), Is.EqualTo(0));
            Assert.That(DustKeeperMath.MucusFor(2), Is.EqualTo(2));
            Assert.That(DustKeeperMath.MucusFor(3), Is.EqualTo(4));
            Assert.That(DustKeeperMath.MucusFor(3), Is.EqualTo(DustKeeperMath.MaxMucus));
        }

        // ---- Phase 17.4 (decided 2026-12-10) ----

        [Test]
        public void SneakingWeakensItSixTimesAtMostLeavingTheLastStage()
        {
            Assert.That(DustKeeperMath.SneakCap, Is.EqualTo(6));
            Assert.That(DustKeeperMath.CanSneak(5), Is.True);
            Assert.That(DustKeeperMath.CanSneak(6), Is.False);
            int left = DustKeeperMath.Health - DustKeeperMath.SneakCap * DustKeeperMath.SneakDamage;
            Assert.That(left, Is.EqualTo(DustKeeperMath.StageTop(3)), "exactly the last stage left");
        }

        [Test]
        public void ASwarmIsSixCopyHitsWithinThreeSeconds()
        {
            Assert.That(DustKeeperMath.SwarmHits, Is.EqualTo(6));
            Assert.That(DustKeeperMath.InSwarmWindow(10f, 12.9f), Is.True);
            Assert.That(DustKeeperMath.InSwarmWindow(10f, 13.1f), Is.False, "older hits drop out");
        }
    }
}
