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
    /// <summary>Phase 29.2: the kidneys' cells, which open to the right size, and halfway to the other.</summary>
    public sealed class KidneyCellsTests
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
            SaveStore.Slot = "playmode-kidney-cells-test";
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
        public IEnumerator EighteenCellsWithRoomInFrontAndTheGuardsKeepToTheDistalTubule()
        {
            yield return IntoTheKidneys();
            Assert.That(HostCell.Cells.Count, Is.EqualTo(18), "13 along the way and 5 in the Sifter's room");
            foreach (HostCell c in HostCell.Cells)
            {
                Assert.That(c.GoesBySize, Is.True, c.name);
                Vector3 at = c.Receptor.position, out_ = c.Receptor.forward;
                Assert.That(Physics.Raycast(at + out_ * 0.3f, out_, 4f, ~0, QueryTriggerInteraction.Ignore), Is.False, $"{c.name} has open space in front");
                foreach (HostCell other in HostCell.Cells)
                    if (other != c) Assert.That(Vector3.Distance(c.transform.position, other.transform.position), Is.GreaterThan(5f), $"{c.name} and {other.name}");
                foreach (RestingCell rest in RestingCell.All)
                    Assert.That(Vector3.Distance(c.transform.position, rest.transform.position), Is.GreaterThan(5f), $"{c.name} and {rest.name}");
            }
            var agents = Object.FindObjectsByType<ImmuneAgent>(FindObjectsSortMode.None);
            Assert.That(agents.Length, Is.GreaterThan(0));
            foreach (ImmuneAgent a in agents) if (a is not Boss) Assert.That(KidneyRoute.Current.PartAt(a.transform.position), Is.EqualTo(KidneyPart.DistalTubule), a.name);
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator ItOpensToTheRightSizeAndHalfwayToTheOther([Values("Podocyte 1", "Proximal Tubule Cell 1", "Principal Cell 4")] string which)
        {
            yield return IntoTheKidneys();
            CalmDown();
            HostCell cell = GameObject.Find(which).GetComponent<HostCell>();
            Encyclopedia.Learn(cell.Entry);
            DockingController dock = Docker();
            dock.SetSpike(cell.Type.receptor);
            Size first = cell.Type.opensTo, second = BodySize.After(first);
            yield return To(cell.Receptor.position + cell.Receptor.forward * 1.2f);
            Assert.That(dock.HandleDockPress(), Is.True, dock.Prompt);

            for (float t = 0f; t < 1f; t += Time.deltaTime) { dock.LineUpSpike(); yield return null; }
            Assert.That(dock.IsWrongSize, Is.True, "your usual size is no good to it");
            Assert.That(dock.Lock, Is.EqualTo(0f));
            while (BodySize.Now != first) yield return Press();
            for (float t = 0f; t < 6f && !dock.SizeTurned; t += Time.deltaTime) { dock.LineUpSpike(); yield return null; }
            Assert.That(dock.SizeTurned, Is.True);
            Assert.That(cell.WantsSize, Is.EqualTo(second));
            for (float t = 0f; t < 0.5f; t += Time.deltaTime) { dock.LineUpSpike(); yield return null; }
            Assert.That(dock.IsInside, Is.False, "not until you change");
            Assert.That(dock.SizeTurned, Is.True, "and it doesn't change its mind again");
            yield return Press();
            Assert.That(BodySize.Now, Is.EqualTo(second));
            for (float t = 0f; t < 6f && !dock.IsInside; t += Time.deltaTime) { dock.LineUpSpike(); yield return null; }
            Assert.That(dock.IsInside, Is.True);
            Assert.That(cell.IsTaken, Is.True);
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator LettingGoStartsItOver()
        {
            yield return IntoTheKidneys();
            CalmDown();
            HostCell cell = GameObject.Find("Podocyte 1").GetComponent<HostCell>();
            Encyclopedia.Learn(cell.Entry);
            DockingController dock = Docker();
            BodySize.Set(Size.Small);
            yield return To(cell.Receptor.position + cell.Receptor.forward * 1.2f);
            Assert.That(dock.HandleDockPress(), Is.True, dock.Prompt);
            for (float t = 0f; t < 6f && !dock.SizeTurned; t += Time.deltaTime) { dock.LineUpSpike(); yield return null; }
            Assert.That(cell.WantsSize, Is.EqualTo(Size.Big));
            dock.HandleDockPress();
            yield return null;
            Assert.That(dock.State, Is.EqualTo(DockingController.Phase.None));
            Assert.That(cell.WantsSize, Is.EqualTo(Size.Small));
        }

        // ---- Playing it ----

        private static void CalmDown()
        {
            GameObject immune = GameObject.Find("Immune Cells");
            if (immune != null) immune.SetActive(false);
        }

        /// <summary>One press of the spike-swap control.</summary>
        private IEnumerator Press()
        {
            Size was = BodySize.Now;
            InputSystem.QueueStateEvent(pad, new GamepadState(GamepadButton.DpadUp));
            for (int i = 0; i < 5 && BodySize.Now == was; i++) yield return null;
            Assert.That(BodySize.Now, Is.Not.EqualTo(was), "the press changed your size");
            InputSystem.QueueStateEvent(pad, new GamepadState());
            yield return null;
            yield return null;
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

        private static IEnumerator IntoTheKidneys()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            yield return UntilZone(session, "Zone_Lungs");
            session.SkipToKidneys();
            yield return UntilZone(session, "Zone_Kidneys");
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
