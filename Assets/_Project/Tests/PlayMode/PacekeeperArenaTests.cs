using System.Collections;
using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Movement;
using Lysogenic.Progression;
using Lysogenic.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>
    /// Phase 25.3 in the real heart: the Pacekeeper's room is there under the left ventricle and can be swum into, its
    /// cells weaken it, and beating it pays once and stays beaten.
    /// </summary>
    public sealed class PacekeeperArenaTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            Experience.Restore(0);
            Genome.Restore(0, new string[0]);
            PlayerSpecies.Restore(null, 0f);
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-pacekeeper-test";
            SaveStore.Delete();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            Experience.Restore(0);
            Genome.Restore(0, new string[0]);
            yield return SceneReset.ToEmpty();
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator ItsRoomIsOpenToTheVentricleWithSixCellsAndItCannotLeave()
        {
            yield return IntoTheHeart();
            Pacekeeper k = Pacekeeper.Current;
            Assert.That(k, Is.Not.Null);
            Assert.That(k.Wave, Is.Not.Null, "wired to its wave");
            Vector3 lv = HeartRoute.Current.Chamber(HeartPart.LeftVentricle).transform.position, room = k.ArenaCentre;
            Vector3 dir = (room - lv).normalized;
            float far = Vector3.Distance(room, lv);
            // Down the neck with a player's width to spare, past the boss itself (it's in the middle).
            Assert.That(Physics.SphereCast(lv + dir * 6f, 0.6f, dir, out RaycastHit hit, far - 6f - 8f, ~0, QueryTriggerInteraction.Ignore), Is.False,
                $"the neck is blocked by {(hit.collider != null ? hit.collider.name : "nothing")}");
            Assert.That(k.BodyRadius, Is.GreaterThan(3.4f), "too big for the neck");
            // Gripping a wall is how you live through its wave, so its room has to have walls to grip.
            Assert.That(Physics.Raycast(room + new Vector3(0f, -8f, -8f), new Vector3(0f, -1f, -1f), out RaycastHit wall, 20f, ~0, QueryTriggerInteraction.Ignore), Is.True);
            Assert.That(CrawlSurface.IsCrawlable(wall.collider), Is.True, $"{wall.collider.name} can't be gripped");
            Assert.That(Zone.At(room), Is.EqualTo(Zone.At(lv)), "part of the heart");
            Assert.That(Zone.At(room - Vector3.up * 17f), Is.Not.Null, "all of it");
            int cells = 0;
            foreach (HostCell c in HostCell.Cells) if (k.InArena(c.transform.position)) cells++;
            Assert.That(cells, Is.EqualTo(6));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator ACellTakenBehindItsBackWeakensItAndBeatingItPaysOnceAndLasts()
        {
            yield return IntoTheHeart();
            GameSession session = GameSession.Current;
            Pacekeeper k = Pacekeeper.Current;
            HostCell cell = null;
            foreach (HostCell c in HostCell.Cells) if (k.InArena(c.transform.position)) { cell = c; break; }
            // At once: you aren't in its room, so by the next frame it has healed to the top of its stage.
            Assert.That(cell.InfectBySwarm(), Is.True);
            Assert.That(k.Health, Is.EqualTo(DustKeeperMath.Health - DustKeeperMath.SneakDamage));

            int material = Genome.Material;
            k.Pop();
            yield return null;
            Assert.That(Genome.Material, Is.EqualTo(material + PacekeeperMath.RewardMaterial));
            Assert.That(Encyclopedia.IsKnown(NotebookCatalog.PacekeeperPage), Is.True);
            Assert.That(session.IsBossBeaten(Pacekeeper.Id), Is.True);
            Assert.That(session.IsBossBeaten(DustKeeper.Id), Is.False, "the lungs' boss is another matter");

            session.Travel("Zone_Bloodstream", "from-heart");
            yield return UntilZone(session, "Zone_Bloodstream");
            session.Travel("Zone_Heart", "from-bloodstream");
            yield return UntilZone(session, "Zone_Heart");
            Assert.That(Pacekeeper.Current, Is.Null, "a beaten boss isn't there any more");
        }

        private static IEnumerator IntoTheHeart()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            yield return UntilZone(session, "Zone_Lungs");
            session.SkipToHeart();
            yield return UntilZone(session, "Zone_Heart");
        }

        private static IEnumerator UntilZone(GameSession session, string zone)
        {
            yield return null;
            for (float t = 0f; (session.ZoneName != zone || session.State != GameSession.Mode.Playing) && t < 20f; t += Time.unscaledDeltaTime) yield return null;
            Assert.That(session.ZoneName, Is.EqualTo(zone));
            yield return null;
            yield return null;
        }
    }
}
