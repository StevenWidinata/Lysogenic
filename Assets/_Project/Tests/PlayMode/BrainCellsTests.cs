using System.Collections;
using System.Collections.Generic;
using Lysogenic.Audio;
using Lysogenic.Body;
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
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>Phase 30.2: the brain's neurons, which open when you copy how they fire.</summary>
    public sealed class BrainCellsTests
    {
        private string slotWas;
        private Gamepad pad;
        private InputSettings.BackgroundBehavior focusWas;

        [SetUp]
        public void SetUp()
        {
            Experience.Restore(0);
            Genome.Restore(0, new string[0]);
            PlayerSpecies.Restore(null, 0f);
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-brain-cells-test";
            SaveStore.Delete();
            pad = InputSystem.AddDevice<Gamepad>();
            focusWas = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            InputSystem.RemoveDevice(pad);
            InputSystem.settings.backgroundBehavior = focusWas;
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            Experience.Restore(0);
            PlayerSpecies.Restore(null, 0f);
            yield return SceneReset.ToEmpty();
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator TwentyCellsWithRoomInFrontAndTheGuardsKeepToTheCortex()
        {
            yield return IntoTheBrain();
            Assert.That(HostCell.Cells.Count, Is.EqualTo(20), "15 along the way and 5 in the Pruner's room");
            foreach (HostCell c in HostCell.Cells)
            {
                Assert.That(c.Fires, Is.True, c.name);
                Vector3 at = c.Receptor.position, out_ = c.Receptor.forward;
                Assert.That(Physics.Raycast(at + out_ * 0.3f, out_, 4f, ~0, QueryTriggerInteraction.Ignore), Is.False, $"{c.name} has open space in front");
                foreach (HostCell other in HostCell.Cells)
                    if (other != c) Assert.That(Vector3.Distance(c.transform.position, other.transform.position), Is.GreaterThan(5f), $"{c.name} and {other.name}");
                foreach (RestingCell rest in RestingCell.All)
                    Assert.That(Vector3.Distance(c.transform.position, rest.transform.position), Is.GreaterThan(5f), $"{c.name} and {rest.name}");
            }
            var agents = Object.FindObjectsByType<ImmuneAgent>(FindObjectsSortMode.None);
            Assert.That(agents.Length, Is.GreaterThan(0));
            foreach (ImmuneAgent a in agents) Assert.That(BrainRoute.Current.PartAt(a.transform.position), Is.EqualTo(BrainPart.Cortex), a.name);
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator CopyingItsPatternGetsYouIn([Values("Relay Neuron 1", "Interneuron 1", "Pyramidal Neuron 1")] string which)
        {
            yield return IntoTheBrain();
            CalmDown();
            HostCell cell = GameObject.Find(which).GetComponent<HostCell>();
            DockingController dock = Docker();
            yield return DockWith(cell);
            Assert.That(dock.Firing, Is.Not.Null);
            Assert.That(cell.Firing, Is.EqualTo(dock.Firing), "the beads follow it");
            yield return UntilItListens(dock);
            // You can see every bead from where you're held.
            foreach (Renderer bead in cell.GetComponentInChildren<FiringSign>().GetComponentsInChildren<Renderer>())
            {
                Vector3 seen = Camera.main.WorldToViewportPoint(bead.transform.position);
                Assert.That(seen.z > 0f && seen.x > 0.05f && seen.x < 0.95f && seen.y > 0.1f && seen.y < 0.95f, Is.True, $"{bead.name} at {seen}");
            }
            string gaps = cell.Type.firing;
            for (int i = 0; i <= gaps.Length; i++)
            {
                if (i > 0) yield return Hold(dock, gaps[i - 1] == 'l' ? 1.05f : 0.25f);
                Assert.That(dock.HandleDockPress(), Is.True);
                Assert.That(dock.Firing.Copied, Is.EqualTo(i + 1), $"spike {i + 1}: {dock.LastFiringPress}");
            }
            for (float t = 0f; t < 4f && !dock.IsInside; t += Time.deltaTime) yield return null;
            Assert.That(dock.IsInside, Is.True);
            Assert.That(cell.IsTaken, Is.True);
            Assert.That(cell.Firing, Is.Null);
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator AWrongGapMakesItFireAgainAndPullingBackLetsGo()
        {
            yield return IntoTheBrain();
            CalmDown();
            HostCell cell = GameObject.Find("Relay Neuron 1").GetComponent<HostCell>();
            DockingController dock = Docker();
            yield return DockWith(cell);
            yield return UntilItListens(dock);
            dock.HandleDockPress();
            yield return Hold(dock, 1.05f);
            dock.HandleDockPress();
            Assert.That(dock.LastFiringPress, Is.EqualTo(FiringPress.TooLate));
            Assert.That(dock.Lock, Is.EqualTo(0f));
            yield return UntilItListens(dock);
            Assert.That(dock.State, Is.EqualTo(DockingController.Phase.Docking), "a miss doesn't throw you off");
            InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = Vector2.down });
            for (float t = 0f; t < 3f && dock.State != DockingController.Phase.None; t += Time.deltaTime) yield return null;
            InputSystem.QueueStateEvent(pad, new GamepadState());
            Assert.That(dock.State, Is.EqualTo(DockingController.Phase.None));
        }

        // ---- Playing it ----

        private static IEnumerator DockWith(HostCell cell)
        {
            Encyclopedia.Learn(cell.Entry);
            DockingController dock = Docker();
            dock.SetSpike(cell.Type.receptor);
            yield return To(cell.Receptor.position + cell.Receptor.forward * 1.2f);
            Assert.That(dock.HandleDockPress(), Is.True, dock.Prompt);
        }

        private static IEnumerator Hold(DockingController dock, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime) { dock.LineUpSpike(); yield return null; }
        }

        private static IEnumerator UntilItListens(DockingController dock)
        {
            for (float t = 0f; t < 10f && !dock.Firing.Listening; t += Time.deltaTime) { dock.LineUpSpike(); yield return null; }
            Assert.That(dock.Firing.Listening, Is.True);
        }

        private static void CalmDown()
        {
            GameObject immune = GameObject.Find("Immune Cells");
            if (immune != null) immune.SetActive(false);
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

        private static IEnumerator IntoTheBrain()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            yield return UntilZone(session, "Zone_Lungs");
            session.SkipToBrain();
            yield return UntilZone(session, "Zone_Brain");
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
