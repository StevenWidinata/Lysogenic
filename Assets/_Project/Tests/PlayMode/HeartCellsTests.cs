using System.Collections;
using System.Collections.Generic;
using Lysogenic.Body;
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
    /// <summary>
    /// Phase 25.2 in the real heart: its cells open to three presses on the beat, a miss costs that beat, pulling back
    /// lets go, and the chambers hold the resting cells, food chests and immune cells they should, all in reach.
    /// </summary>
    public sealed class HeartCellsTests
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
            SaveStore.Slot = "playmode-heart-cells-test";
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
            yield return SceneReset.ToEmpty();
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator TheWiringLightsWithTheBeatAndTheDressingIsOnlyForLooks()
        {
            yield return IntoTheHeart();
            HeartWiring wiring = Object.FindAnyObjectByType<HeartWiring>();
            Assert.That(wiring, Is.Not.Null);
            var strands = wiring.GetComponent<StrandMesh>();
            Assert.That(strands.GetComponent<MeshFilter>().sharedMesh.vertexCount, Is.GreaterThan(1000), "made when it loads");
            Assert.That(strands.transform.parent.GetComponentsInChildren<Collider>(true), Is.Empty, "nothing to bump into");
            foreach (StrandMesh.Strand s in strands.Strands) Assert.That(s.endTime, Is.InRange(s.startTime, 0.5f), "the signal runs on, never back");

            // It leaves the node just before the lub, and a skipped beat stays dark.
            BodyRhythm body = BodyRhythm.Current;
            yield return Dark(wiring, false);
            Assert.That(wiring.Signal, Is.EqualTo(Mathf.Repeat(body.HeartPhase + 0.2f, 1f)).Within(0.1f));
            body.SkipNextBeat();
            yield return Dark(wiring, true);
            yield return Dark(wiring, false);
        }

        private static IEnumerator Dark(HeartWiring wiring, bool dark)
        {
            for (float t = 0f; wiring.Lit == dark && t < 3f; t += Time.deltaTime) yield return null;
            Assert.That(wiring.Lit, Is.EqualTo(!dark), dark ? "the missing beat is dark" : "lit");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator EveryCellIsInReachAndClearOfTheOthers()
        {
            yield return IntoTheHeart();
            var cells = new List<HostCell>();
            foreach (HostCell c in HostCell.Cells) if (c.Type.dockOnBeat) cells.Add(c);
            Assert.That(cells.Count, Is.EqualTo(24), "18 on the way through, six in the Pacekeeper's room (25.3)");
            Assert.That(cells[0].Zone.CellCount, Is.EqualTo(24), "they all count towards the heart");
            Assert.That(FoodChest.All.Count, Is.EqualTo(3));
            foreach (HostCell c in cells)
            {
                Vector3 at = c.Receptor.position, out_ = c.Receptor.forward;
                Assert.That(Physics.Raycast(at + out_ * 0.3f, out_, 4f, ~0, QueryTriggerInteraction.Ignore), Is.False, $"{c.name} has open space in front");
                foreach (HostCell other in cells)
                    if (other != c) Assert.That(Vector3.Distance(c.transform.position, other.transform.position), Is.GreaterThan(5f), $"{c.name} and {other.name}");
                foreach (RestingCell rest in Object.FindObjectsByType<RestingCell>(FindObjectsSortMode.None))
                    Assert.That(Vector3.Distance(c.transform.position, rest.transform.position), Is.GreaterThan(5f), $"{c.name} and {rest.name}");
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheRightAtriumIsQuietAndTheVentriclesAreGuarded()
        {
            yield return IntoTheHeart();
            HeartRoute route = HeartRoute.Current;
            var where = new List<HeartPart>();
            foreach (ImmuneAgent a in Object.FindObjectsByType<ImmuneAgent>(FindObjectsSortMode.None)) where.Add(route.PartAt(a.transform.position));
            Assert.That(where, Has.None.EqualTo(HeartPart.RightAtrium));
            Assert.That(where, Does.Contain(HeartPart.RightVentricle));
            Assert.That(where, Does.Contain(HeartPart.LeftVentricle));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator ThreePressesOnTheBeatGetYouIn([Values("Heart Lining Cell 1", "Heart Muscle Cell 1")] string name)
        {
            yield return IntoTheHeart();
            yield return DockWith(name);
            DockingController dock = Docker();
            HostCell cell = dock.Cell;
            Assert.That(dock.IsBeatDock, Is.True);
            for (int i = 1; i <= BeatMath.Presses; i++)
            {
                yield return PressAt(0.05f);
                Assert.That(dock.LastBeatPress, Is.EqualTo(BeatPress.Hit), $"press {i}");
                if (i < BeatMath.Presses) Assert.That(dock.BeatsLit, Is.EqualTo(i));
            }
            for (float t = 0f; t < 2f && !dock.IsInside; t += Time.deltaTime) yield return null;
            Assert.That(dock.IsInside, Is.True);
            Assert.That(cell.Zone.TakenCount, Is.EqualTo(1), "it counts towards the heart");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator AMissCostsThatBeatAndPullingBackLetsGo()
        {
            yield return IntoTheHeart();
            yield return DockWith("Heart Lining Cell 1");
            DockingController dock = Docker();
            yield return PressAt(0.05f);
            Assert.That(dock.BeatsLit, Is.EqualTo(1));
            yield return PressAt(0.6f);
            Assert.That(dock.LastBeatPress, Is.EqualTo(BeatPress.OffBeat));
            Assert.That(dock.BeatsLit, Is.EqualTo(1), "the first one stays");
            Assert.That(dock.State, Is.EqualTo(DockingController.Phase.Docking), "and you're still on");

            InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = new Vector2(0f, -1f) });
            for (float t = 0f; t < 1.5f && dock.State == DockingController.Phase.Docking; t += Time.deltaTime) yield return null;
            InputSystem.QueueStateEvent(pad, new GamepadState());
            Assert.That(dock.State, Is.EqualTo(DockingController.Phase.None), "let go");
            Assert.That(dock.IsBeatDock, Is.False);
            yield return null;
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator LungCellsStillDockTheOldWay()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession.Current.NewGame();
            yield return UntilZone(GameSession.Current, "Zone_Lungs");
            yield return DockWith("Lining Cell 1");
            Assert.That(Docker().IsBeatDock, Is.False);
            Docker().HandleDockPress();
            Assert.That(Docker().State, Is.EqualTo(DockingController.Phase.None), "Dock backs off");
        }

        // ---- Playing it ----

        private static IEnumerator DockWith(string cellName)
        {
            HostCell cell = GameObject.Find(cellName).GetComponent<HostCell>();
            Encyclopedia.Learn(cell.Entry);
            var swim = GameObject.FindWithTag("Player").GetComponent<SwimController>();
            swim.Teleport(cell.Receptor.position + cell.Receptor.forward * 1.2f);
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.That(Docker().HandleDockPress(), Is.True, $"docking with {cellName}");
        }

        /// <summary>Keep the spike lined up and press Dock as the heart passes this phase.</summary>
        private static IEnumerator PressAt(float phase)
        {
            float before = BodyRhythm.Current.HeartPhase;
            for (float t = 0f; t < 3f; t += Time.deltaTime)
            {
                Docker().LineUpSpike();
                yield return null;
                float now = BodyRhythm.Current.HeartPhase;
                bool crossed = RhythmMath.Crossed(before, now, phase);
                before = now;
                if (!crossed) continue;
                Docker().HandleDockPress();
                yield return null;
                yield break;
            }
            Assert.Fail("the heart never got there");
        }

        private static DockingController Docker() => GameObject.FindWithTag("Player").GetComponent<DockingController>();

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
            for (float t = 0f; (session.ZoneName != zone || session.State != GameSession.Mode.Playing) && t < 20f; t += Time.unscaledDeltaTime) yield return null;
            Assert.That(session.ZoneName, Is.EqualTo(zone));
            yield return null;
            yield return null;
        }
    }
}
