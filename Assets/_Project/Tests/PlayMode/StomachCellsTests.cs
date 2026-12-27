using System.Collections;
using System.Collections.Generic;
using Lysogenic.Combat;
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
    /// Phase 26.2 in the real stomach: acid close below loosens a cell, covering it pushes you off, inside one you're dry,
    /// and the cells, chests and immune cells are where they should be, all in reach.
    /// </summary>
    public sealed class StomachCellsTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            Experience.Restore(0);
            Genome.Restore(0, new string[0]);
            PlayerSpecies.Restore(null, 0f);
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-stomach-cells-test";
            SaveStore.Delete();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            Experience.Restore(0);
            yield return SceneReset.ToEmpty();
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator EverythingIsInReachAndTheGuardsKeepToTheTop()
        {
            yield return IntoTheStomach();
            var cells = new List<HostCell>();
            foreach (HostCell c in HostCell.Cells) if (c.Type.loosenedByAcid) cells.Add(c);
            Assert.That(cells.Count, Is.EqualTo(24), "18 on the way round, six in the Grumbler's room (26.3)");
            Assert.That(cells[0].Zone.CellCount, Is.EqualTo(24), "they all count towards the stomach");
            Assert.That(FoodChest.All.Count, Is.EqualTo(3));
            AcidTide acid = AcidTide.Current;
            int low = 0;
            foreach (HostCell c in cells)
            {
                Vector3 at = c.Receptor.position, out_ = c.Receptor.forward;
                if (at.y < acid.High && !Grumbler.Current.InArena(at)) low++;
                Assert.That(at.y, Is.GreaterThan(acid.Low + 0.5f), $"{c.name} is out of the puddle at low acid");
                Assert.That(Physics.Raycast(at + out_ * 0.3f, out_, 4f, ~0, QueryTriggerInteraction.Ignore), Is.False, $"{c.name} has open space in front");
                foreach (HostCell other in cells)
                    if (other != c) Assert.That(Vector3.Distance(c.transform.position, other.transform.position), Is.GreaterThan(5f), $"{c.name} and {other.name}");
                foreach (RestingCell rest in RestingCell.All)
                    Assert.That(Vector3.Distance(c.transform.position, rest.transform.position), Is.GreaterThan(5f), $"{c.name} and {rest.name}");
                foreach (MucusCoat coat in MucusCoat.All)
                    Assert.That(Vector3.Distance(c.transform.position, coat.transform.position), Is.GreaterThan(coat.Radius + 1f), $"{c.name} and {coat.name}");
            }
            Assert.That(low, Is.InRange(10, 14), "most of them are a race");
            var agents = Object.FindObjectsByType<ImmuneAgent>(FindObjectsSortMode.None);
            Assert.That(agents, Is.Not.Empty);
            foreach (ImmuneAgent a in agents)
                if (a is not Grumbler)
                    Assert.That(StomachRoute.Current.PartAt(a.transform.position), Is.EqualTo(StomachPart.Fundus), a.name);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator GettingInAheadOfTheAcidKeepsYouDry([Values("Mucous Cell 2", "Mucous Cell 5")] string name)
        {
            yield return IntoTheStomach();
            HostCell cell = Cell(name);
            var plates = Player().GetComponent<ShellPlates>();
            yield return AcidBelow(cell, 7f);
            yield return DockWith(cell);
            int full = plates.Current;
            DockingController dock = Docker();
            for (float t = 0f; t < 6f && dock.State == DockingController.Phase.Docking; t += Time.deltaTime) { dock.LineUpSpike(); yield return null; }
            Assert.That(dock.State, Is.Not.EqualTo(DockingController.Phase.None), "in before the acid got there");
            Assert.That(cell.IsTaken, Is.True);
            Assert.That(cell.Zone.TakenCount, Is.EqualTo(1));
            AcidTide.Current.SkipTo(AcidMath.Stage.High);
            yield return new WaitForSeconds(3f);
            Assert.That(cell.IsUnderAcid, Is.True);
            Assert.That(dock.IsInside, Is.True);
            Assert.That(plates.Current, Is.EqualTo(full), "it can't reach you in there");
            Assert.That(GoalLine.Current.Id, Is.EqualTo("acid-inside"));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator TooSlowAndItClampsShutWithoutWarningAnyone()
        {
            yield return IntoTheStomach();
            HostCell cell = Cell("Mucous Cell 2");
            yield return AcidBelow(cell, 3f);
            yield return DockWith(cell);
            DockingController dock = Docker();
            // Never lined up.
            for (float t = 0f; t < 8f && dock.State == DockingController.Phase.Docking; t += Time.deltaTime) yield return null;
            Assert.That(dock.State, Is.EqualTo(DockingController.Phase.None));
            Assert.That(cell.IsUnderAcid, Is.True, "it was the acid that ended it");
            Assert.That(cell.State, Is.EqualTo(HostCell.CellState.Healthy), "no alarm");
            AcidTide.Current.SkipTo(AcidMath.Stage.High);
            Player().Teleport(cell.Receptor.position + cell.Receptor.forward * 1.2f);
            yield return new WaitForFixedUpdate();
            yield return null;
            dock.HandleDockPress();
            Assert.That(dock.State, Is.EqualTo(DockingController.Phase.None), "shut while it's covered");
            AcidTide.Current.SkipTo(AcidMath.Stage.Low);
            yield return DockWith(cell);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator TheAcidCloseBelowMakesItFaster()
        {
            yield return IntoTheStomach();
            HostCell cell = Cell("Mucous Cell 2");
            AcidTide.Current.SkipTo(AcidMath.Stage.Low);
            yield return DockWith(cell);
            yield return Locked(0.5f);
            float firm = Docker().Lock;
            Docker().HandleDockPress(); // back off
            yield return new WaitForSeconds(0.3f);
            Assert.That(Docker().State, Is.EqualTo(DockingController.Phase.None));
            yield return AcidBelow(cell, 2.5f);
            yield return DockWith(cell);
            yield return Locked(0.5f);
            Debug.Log($"[Lysogenic] Half a second of fitting: {firm:0.00} with the acid far off, {Docker().Lock:0.00} with it close.");
            Assert.That(Docker().Lock, Is.GreaterThan(firm * 1.5f));
        }

        // ---- Playing it ----

        private static IEnumerator Locked(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime) { Docker().LineUpSpike(); yield return null; }
        }

        /// <summary>Wait for the rising acid to be this far below a cell's receptor.</summary>
        private static IEnumerator AcidBelow(HostCell cell, float metres)
        {
            AcidTide.Current.SkipTo(AcidMath.Stage.Rising);
            for (float t = 0f; t < 16f && cell.AboveAcid > metres; t += Time.deltaTime) yield return null;
            Assert.That(cell.AboveAcid, Is.InRange(0.5f, metres));
        }

        private static HostCell Cell(string name) => GameObject.Find(name).GetComponent<HostCell>();
        private static SwimController Player() => GameObject.FindWithTag("Player").GetComponent<SwimController>();
        private static DockingController Docker() => Player().GetComponent<DockingController>();

        private static IEnumerator DockWith(HostCell cell)
        {
            Encyclopedia.Learn(cell.Entry);
            Player().Teleport(cell.Receptor.position + cell.Receptor.forward * 1.2f);
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.That(Docker().HandleDockPress(), Is.True, $"docking with {cell.name}");
        }

        private static IEnumerator IntoTheStomach()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            yield return UntilZone(session, "Zone_Lungs");
            session.SkipToStomach();
            yield return UntilZone(session, "Zone_Stomach");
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
