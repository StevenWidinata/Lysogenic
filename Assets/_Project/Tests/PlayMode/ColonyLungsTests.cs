using System.Collections;
using System.Collections.Generic;
using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Infection;
using Lysogenic.Progression;
using Lysogenic.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>
    /// Phase 16.4 in the real lungs: colonies on the curved airway walls bud onto free wall nearby, count towards the
    /// lungs' control and the body map, and are saved with their size (and forgotten when they're lost).
    /// </summary>
    public sealed class ColonyLungsTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            Experience.Restore(0);
            PlayerSpecies.Restore(null, 0f);
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-colony-lungs-test";
            SaveStore.Delete();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Experience.Restore(0);
            PlayerSpecies.Restore(null, 0f);
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            yield return SceneReset.ToEmpty();
        }

        [UnityTest]
        public IEnumerator ColoniesInTheLungsBudOntoTheWallsCountAndAreSaved()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            float t = 0f;
            while (session.State != GameSession.Mode.Playing && t < 15f) { t += Time.unscaledDeltaTime; yield return null; }
            yield return null;

            Transform player = GameObject.FindWithTag("Player").transform;
            Assert.That(FindWall(player.position, out RaycastHit wall), Is.True, "a wall near the start");
            Zone lungs = Zone.At(wall.point);
            Assert.That(lungs, Is.Not.Null);
            Assert.That(lungs.CellCount, Is.GreaterThan(0));
            int taken = lungs.TakenCount;

            Colony c = Colony.Create(wall.point, wall.normal, null, Colony.Origin.Planted, null, ColonyMath.Seedling);
            Assert.That(c.Key, Is.Not.Empty, "planted in a game: saved");
            Assert.That(lungs.ColonyPoints, Is.EqualTo(1));
            Assert.That(lungs.InfectedShare, Is.EqualTo((taken + 1f) / lungs.CellCount).Within(1e-4f), "it counts like a taken cell");

            c.Advance(ColonyMath.GrowTime * 2f);
            Assert.That(c.IsMat, Is.True);
            int sent = 0;
            for (int i = 0; i < 4; i++) if (c.Bud()) sent++;
            Assert.That(sent, Is.GreaterThanOrEqualTo(2), "the curved walls have room for buds");
            yield return new WaitForSeconds(ColonySpore.FlightTime + 0.3f);
            Assert.That(Colony.All.Count, Is.EqualTo(1 + sent));
            foreach (Colony bud in Colony.All)
            {
                if (bud == c) continue;
                Assert.That(bud.Zone, Is.EqualTo(lungs), "in the lungs");
                Assert.That(Vector3.Distance(bud.transform.position, c.transform.position), Is.GreaterThanOrEqualTo(Colony.MinSpacing));
                Assert.That(bud.Key, Is.Not.Empty, "buds are saved too");
            }
            Assert.That(lungs.ColonyPoints, Is.EqualTo(2 + sent), "the mat counts as two, each bud as one");
            Assert.That(session.ColonyPoints(SceneOf(c)), Is.EqualTo(2 + sent), "the body map counts them");

            session.SaveNow();
            GameState saved = GameState.FromJson(SaveStore.Read());
            Assert.That(saved.colonies.Count, Is.EqualTo(1 + sent));
            Assert.That(saved.FindColony(c.Key).size, Is.EqualTo(ColonyMath.Mat), "saved with its size");

            string gone = null;
            foreach (Colony bud in Colony.All) if (bud != c) { gone = bud.Key; bud.Remove("Macrophage"); break; }
            saved = GameState.FromJson(SaveStore.Read());
            Assert.That(saved.FindColony(gone), Is.Null, "a lost colony is forgotten");
            Assert.That(saved.colonies.Count, Is.EqualTo(sent));
        }

        [UnityTest]
        public IEnumerator TheBacteriumCanTakeTheLungsWithColoniesAlone()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            float t = 0f;
            while (session.State != GameSession.Mode.Playing && t < 15f) { t += Time.unscaledDeltaTime; yield return null; }
            yield return null;

            Transform player = GameObject.FindWithTag("Player").transform;
            Assert.That(FindWall(player.position, out RaycastHit wall), Is.True);
            Zone lungs = Zone.At(wall.point);
            LungsCough cough = LungsCough.Current;
            Assert.That(cough, Is.Not.Null);
            Assert.That(lungs.TakenCount, Is.Zero, "no cells taken");
            Assert.That(cough.State, Is.EqualTo(LungsCough.Phase.Spreading));
            // The cough waits for the dust keeper (Phase 17.2): beaten, so it's down to the colonies.
            Lysogenic.Immune.DustKeeper.Current.Pop();

            // 60% of 23 cells is 14: six mats make 12 and a seventh colony, a seedling, 13, short of it; one more makes 14.
            for (int i = 0; i < 6; i++) Colony.Create(wall.point, wall.normal, null, Colony.Origin.Loaded, null, ColonyMath.Mat);
            yield return null;
            yield return null;
            Assert.That(lungs.InfectedShare, Is.LessThan(cough.Threshold));
            Colony.Create(wall.point, wall.normal, null, Colony.Origin.Loaded, null, ColonyMath.Seedling);
            yield return null;
            yield return null;
            Assert.That(lungs.InfectedShare, Is.LessThan(cough.Threshold));
            Assert.That(cough.State, Is.EqualTo(LungsCough.Phase.Spreading), "13 of 23 isn't enough");

            Colony.Create(wall.point, wall.normal, null, Colony.Origin.Loaded, null, ColonyMath.Seedling);
            yield return null;
            yield return null;
            Assert.That(lungs.InfectedShare, Is.GreaterThanOrEqualTo(cough.Threshold));
            Assert.That(cough.State, Is.Not.EqualTo(LungsCough.Phase.Spreading), "colonies alone set off the cough");
        }

        private static string SceneOf(Colony c) => c.gameObject.scene.name;

        /// <summary>The nearest crawlable wall in any of a few directions from <paramref name="from"/>.</summary>
        private static bool FindWall(Vector3 from, out RaycastHit wall)
        {
            wall = default;
            float best = float.MaxValue;
            var dirs = new List<Vector3> { Vector3.down, Vector3.up, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
            foreach (Vector3 d in dirs)
            {
                foreach (RaycastHit h in Physics.RaycastAll(from, d, 20f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (h.rigidbody != null || !CrawlSurface.IsCrawlable(h.collider) || h.distance >= best) continue;
                    best = h.distance;
                    wall = h;
                }
            }
            return best < float.MaxValue;
        }
    }
}
