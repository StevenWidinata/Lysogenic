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
    /// <summary>Phase 28.2: the liver's cells and passing as food: what each takes in opens it, it hides you, and a hit knocks it off.</summary>
    public sealed class LiverCellsTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            Experience.Restore(0);
            Genome.Restore(0, new string[0]);
            PlayerSpecies.Restore(null, 0f);
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-liver-cells-test";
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
        public IEnumerator EighteenCellsAndTheGuardsKeepToTheLobule()
        {
            yield return IntoTheLiver();
            Assert.That(HostCell.Cells.Count, Is.EqualTo(18), "13 along the way and 5 in the Inspector's room");
            foreach (HostCell c in HostCell.Cells)
            {
                Vector3 at = c.Receptor.position, out_ = c.Receptor.forward;
                Assert.That(Physics.Raycast(at + out_ * 0.3f, out_, 4f, ~0, QueryTriggerInteraction.Ignore), Is.False, $"{c.name} has open space in front");
                foreach (HostCell other in HostCell.Cells)
                    if (other != c) Assert.That(Vector3.Distance(c.transform.position, other.transform.position), Is.GreaterThan(5f), $"{c.name} and {other.name}");
                foreach (RestingCell rest in RestingCell.All)
                    Assert.That(Vector3.Distance(c.transform.position, rest.transform.position), Is.GreaterThan(5f), $"{c.name} and {rest.name}");
            }
            foreach (ImmuneAgent a in Object.FindObjectsByType<ImmuneAgent>(FindObjectsSortMode.None))
                if (a is not Inspector) Assert.That(LiverRoute.Current.PartAt(a.transform.position), Is.EqualTo(LiverPart.Lobule), a.name);
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator DressedAsWhatItTakesACellOpensWhateverYourSpike([Values("Hepatocyte 1:Loose sugar 1", "Stellate Cell 2:Loose fat 6")] string pair)
        {
            yield return IntoTheLiver();
            CalmDown();
            HostCell cell = GameObject.Find(pair.Split(':')[0]).GetComponent<HostCell>();
            Transform right = GameObject.Find(pair.Split(':')[1]).transform, wrong = GameObject.Find("Loose iron 2").transform;
            Encyclopedia.Learn(cell.Entry);
            DockingController dock = Docker();
            foreach (Transform mote in new[] { null, wrong })
            {
                if (mote != null) yield return Dress(mote);
                yield return To(cell.Receptor.position + cell.Receptor.forward * 1.2f);
                dock.HandleDockPress();
                Assert.That(dock.State, Is.EqualTo(DockingController.Phase.None), mote == null ? "as yourself" : "as the wrong food");
            }
            yield return Dress(right);
            yield return To(cell.Receptor.position + cell.Receptor.forward * 1.2f);
            Assert.That(dock.HandleDockPress(), Is.True, dock.Prompt);
            for (float t = 0f; t < 12f && !dock.IsInside; t += Time.deltaTime) { dock.LineUpSpike(); yield return null; }
            Assert.That(dock.IsInside, Is.True);
            Assert.That(cell.IsTaken, Is.True);
            Assert.That(FoodCoat.Worn, Is.Null, "and that uses it up");
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator ItHidesYouAndStopsTheLiverUntilAHitKnocksItOff()
        {
            yield return IntoTheLiver();
            CalmDown();
            yield return new WaitForSeconds(3f); // you arrive safe for a moment
            var plates = Player().GetComponent<Lysogenic.Combat.ShellPlates>();
            Vector3 spot = LiverRoute.Current.Tube(LiverPart.Sinusoids, Vector3.right * 20f).Path.Evaluate(12f).Position;
            yield return To(spot);
            float open = ImmuneTarget.Current.Visibility;
            yield return Dress(GameObject.Find("Loose sugar 1").transform);
            int full = plates.Current;
            for (float t = 0f; t < DetoxMath.First + 1f; t += Time.deltaTime) { Player().Teleport(spot); yield return null; }
            Assert.That(plates.Current, Is.EqualTo(full), "nobody breaks down a delivery");
            Assert.That(ImmuneTarget.Current.Visibility, Is.LessThan(open * 0.7f));
            Assert.That(ImmuneTarget.Current.Strike(1, "Test", spot + Vector3.up, 0f), Is.True);
            yield return null;
            Assert.That(FoodCoat.Worn, Is.Null);
        }

        // ---- Playing it ----

        private static void CalmDown()
        {
            GameObject immune = GameObject.Find("Immune Cells");
            if (immune != null) immune.SetActive(false);
        }

        private static IEnumerator Dress(Transform mote)
        {
            yield return To(mote.position);
            Assert.That(FoodCoat.Worn, Is.Not.Null, mote.name);
            Assert.That(mote.name, Does.Contain(FoodCoatMath.Name(FoodCoat.Worn.Value)));
        }

        private static IEnumerator To(Vector3 at)
        {
            Player().Teleport(at);
            yield return new WaitForFixedUpdate();
            yield return null;
            yield return null;
        }

        private static SwimController Player() => GameObject.FindWithTag("Player").GetComponent<SwimController>();
        private static DockingController Docker() => Player().GetComponent<DockingController>();

        private static IEnumerator IntoTheLiver()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            yield return UntilZone(session, "Zone_Lungs");
            session.SkipToLiver();
            yield return UntilZone(session, "Zone_Liver");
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
