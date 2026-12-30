using System.Collections;
using System.Collections.Generic;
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
    /// <summary>Phase 27.3: the gut's cells can be reached, some sit among the Locals, and a borrowed gene opens any of them once.</summary>
    public sealed class IntestinesCellsTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            Experience.Restore(0);
            Genome.Restore(0, new string[0]);
            PlayerSpecies.Restore(null, 0f);
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-gut-cells-test";
            SaveStore.Delete();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            Experience.Restore(0);
            Genome.Restore(0, new string[0]);
            PlayerSpecies.Restore(null, 0f);
            yield return SceneReset.ToEmpty();
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator EveryCellCanBeReachedAndFiveAreGuarded()
        {
            yield return IntoTheGut();
            var cells = new List<HostCell>(HostCell.Cells);
            Assert.That(cells.Count, Is.EqualTo(23), "17 along the way and 6 in the crypt");
            int guarded = 0;
            foreach (HostCell c in cells)
            {
                Vector3 at = c.Receptor.position, out_ = c.Receptor.forward;
                Assert.That(c.Zone, Is.Not.Null, c.name);
                Assert.That(Physics.Raycast(at + out_ * 0.3f, out_, 4f, ~0, QueryTriggerInteraction.Ignore), Is.False, $"{c.name} has open space in front");
                if (GutCrowd.At(at + out_ * 1.2f, GutCrowd.Side.Locals) != null) guarded++;
                foreach (HostCell other in cells)
                    if (other != c) Assert.That(Vector3.Distance(c.transform.position, other.transform.position), Is.GreaterThan(5f), $"{c.name} and {other.name}");
                foreach (RestingCell rest in RestingCell.All)
                    Assert.That(Vector3.Distance(c.transform.position, rest.transform.position), Is.GreaterThan(5f), $"{c.name} and {rest.name}");
            }
            Assert.That(guarded, Is.EqualTo(5));
            var agents = Object.FindObjectsByType<ImmuneAgent>(FindObjectsSortMode.None);
            Assert.That(agents, Is.Not.Empty);
            foreach (ImmuneAgent a in agents)
                if (a is not Gardener) Assert.That(GutRoute.Current.PartAt(a.transform.position), Is.EqualTo(GutPart.Transverse), a.name);
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator ABorrowedGeneOpensOneCellThatDoesntFit([Values("Goblet Cell 1", "Tuft Cell 1")] string name)
        {
            yield return IntoTheGut();
            HostCell cell = GameObject.Find(name).GetComponent<HostCell>();
            Encyclopedia.Learn(cell.Entry);
            DockingController dock = Docker();
            Assert.That(dock.Spike, Is.EqualTo(ReceptorShape.Wedge));
            yield return To(cell.Receptor.position + cell.Receptor.forward * 1.2f);
            dock.HandleDockPress();
            Assert.That(dock.State, Is.EqualTo(DockingController.Phase.None), "it doesn't fit");

            yield return Borrow();
            yield return To(cell.Receptor.position + cell.Receptor.forward * 1.2f);
            Assert.That(dock.HandleDockPress(), Is.True, "now it does");
            for (float t = 0f; t < 12f && !dock.IsInside; t += Time.deltaTime) { dock.LineUpSpike(); yield return null; }
            Assert.That(dock.IsInside, Is.True);
            Assert.That(cell.IsTaken, Is.True);
            Assert.That(GutCrowd.HasGene, Is.False, "it's good for one");
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator TheBacteriumsNextColonyStartsBiggerAndNoneFitAmongTheLocals()
        {
            yield return IntoTheGut();
            Assert.That(PlayerSpecies.Switch(SpeciesCatalog.Bacterium), Is.True);
            yield return Borrow();
            DockingController dock = Docker();
            GutCrowd locals = GameObject.Find("Locals 1").GetComponent<GutCrowd>();
            yield return Grip(locals.transform.position, locals.transform.up);
            Assert.That(dock.CanPlantHere, Is.False, dock.Prompt);

            // Clear wall across the duodenum from the patch.
            Vector3 centre = GutRoute.Current.transform.parent.Find("Duodenum").position, dir = Vector3.zero;
            for (int i = 0; i < 200 && dir == Vector3.zero; i++)
            {
                Vector3 d = Random.onUnitSphere;
                if (!Physics.Raycast(centre, d, out RaycastHit hit, 30f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(hit.distance - 11f) > 0.4f) continue;
                if (HostCell.Nearest(hit.point, 5f) != null || RestingCell.Nearest(hit.point, 5f, out _) != null || GutCrowd.At(hit.point, GutCrowd.Side.Locals) != null) continue;
                dir = d;
            }
            yield return Grip(centre + dir * 11f, -dir);
            Assert.That(dock.CanPlantHere, Is.True, dock.Prompt);
            Colony made = null;
            dock.PlantedColony += c => made = c;
            dock.KeepPlanting = true;
            dock.HandleDockPress();
            for (float t = 0f; t < 6f && made == null; t += Time.deltaTime) yield return null;
            Assert.That(made, Is.Not.Null);
            Assert.That(made.Size, Is.EqualTo(ColonyMath.Mound));
            Assert.That(GutCrowd.HasGene, Is.False);
        }

        // ---- Playing it ----

        /// <summary>Swim in among the Squatters of the ileum and press Dock.</summary>
        private static IEnumerator Borrow()
        {
            GutCrowd friends = GameObject.Find("Squatters 1").GetComponent<GutCrowd>();
            yield return To(friends.transform.position + friends.transform.up * 2.5f);
            Assert.That(Docker().GeneCandidate, Is.EqualTo(friends), Docker().Prompt);
            Assert.That(Docker().HandleDockPress(), Is.True);
            Assert.That(GutCrowd.HasGene, Is.True);
            yield return null;
            yield return null;
            Assert.That(Docker().GeneCandidate, Is.Null, "one at a time");
        }

        private static IEnumerator To(Vector3 at)
        {
            Player().Teleport(at);
            yield return new WaitForFixedUpdate();
            yield return null;
            yield return null;
        }

        private static IEnumerator Grip(Vector3 wall, Vector3 inward)
        {
            var crawler = Player().GetComponent<CrawlController>();
            yield return To(wall + inward * 0.7f);
            crawler.Grip(inward);
            yield return new WaitForFixedUpdate();
            Assert.That(crawler.IsCrawling, Is.True);
            yield return null;
            yield return null;
        }

        private static SwimController Player() => GameObject.FindWithTag("Player").GetComponent<SwimController>();
        private static DockingController Docker() => Player().GetComponent<DockingController>();

        private static IEnumerator IntoTheGut()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            yield return UntilZone(session, "Zone_Lungs");
            session.SkipToIntestines();
            yield return UntilZone(session, "Zone_Intestines");
        }

        private static IEnumerator UntilZone(GameSession session, string zone)
        {
            for (float t = 0f; (session.ZoneName != zone || session.State != GameSession.Mode.Playing) && t < 20f; t += Time.unscaledDeltaTime) yield return null;
            Assert.That(session.ZoneName, Is.EqualTo(zone));
            yield return null;
            yield return null;
        }
    }
}
