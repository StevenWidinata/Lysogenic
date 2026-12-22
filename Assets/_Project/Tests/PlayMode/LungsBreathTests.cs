using System.Collections;
using Lysogenic.Body;
using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Infection;
using Lysogenic.Movement;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>
    /// Phase 18.1 in the real lungs (decided 2026-12-10, GDD 6.12): every lung cell has a receptor ring that opens wide
    /// on the breath in, and docking while it's open gets you in faster with the cell less suspicious.
    /// </summary>
    public sealed class LungsBreathTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-lungs-breath-test";
            SaveStore.Delete();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (BodyRhythm.Current != null) BodyRhythm.Current.ClearBreathOverride();
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            yield return SceneReset.ToEmpty();
        }

        [UnityTest]
        public IEnumerator EveryLungCellHasARingThatOpensOnTheBreathIn()
        {
            yield return NewGame();
            Zone lungs = Zone.At(GameObject.Find("Lining Cell 1").transform.position);
            int cells = 0;
            foreach (HostCell c in HostCell.Cells)
            {
                if (c.Zone != lungs) continue;
                Assert.That(c.Breathes, Is.True, $"{c.name} has a ring");
                if (c.IsJackpot) continue;
                cells++;
                Assert.That(c.Breathes, Is.True, $"{c.name} has a ring");
            }
            Assert.That(cells, Is.EqualTo(23), "23 cells, not counting the jackpots");

            HostCell cell = GameObject.Find("Lining Cell 1").GetComponent<HostCell>();
            BodyRhythm rhythm = BodyRhythm.Current;
            rhythm.SetBreathOverride(0.5f, 1f);
            yield return null;
            yield return null;
            Assert.That(cell.Ring.Openness, Is.EqualTo(1f).Within(0.01f), "the breath in");
            Assert.That(cell.IsOpenWide, Is.True);
            float wide = cell.Ring.transform.localScale.x;
            rhythm.SetBreathOverride(0.5f, -1f);
            yield return null;
            yield return null;
            Assert.That(cell.Ring.Openness, Is.EqualTo(0f).Within(0.01f), "the breath out");
            Assert.That(cell.IsOpenWide, Is.False);
            Assert.That(cell.Ring.transform.localScale.x, Is.LessThan(wide * 0.75f), "smaller as well as dimmer");
        }

        [UnityTest]
        public IEnumerator DockingWhileTheRingIsOpenIsFasterAndQuieter()
        {
            yield return NewGame();
            BodyRhythm rhythm = BodyRhythm.Current;

            rhythm.SetBreathOverride(0.5f, 1f);
            (float openTime, float openSuspicion, bool sawOpen) = (0f, 0f, false);
            yield return Dock("Lining Cell 1", (t, s, o) => { openTime = t; openSuspicion = s; sawOpen = o; });
            Assert.That(sawOpen, Is.True, "docked with the ring open");

            rhythm.SetBreathOverride(0.5f, -1f);
            (float shutTime, float shutSuspicion, bool sawShut) = (0f, 0f, true);
            yield return Dock("Lining Cell 2", (t, s, o) => { shutTime = t; shutSuspicion = s; sawShut = o; });
            Assert.That(sawShut, Is.False, "docked with the ring shut");

            Assert.That(openTime, Is.LessThan(shutTime * 0.8f), $"faster open ({openTime:0.00} s against {shutTime:0.00} s)");
            Assert.That(openSuspicion, Is.LessThan(shutSuspicion * 0.5f), "and the cell noticed you less");
        }

        /// <summary>Dock with the named cell, lining the spike up as a player would, and report the time to lock in.</summary>
        private static IEnumerator Dock(string cellName, System.Action<float, float, bool> done)
        {
            HostCell cell = GameObject.Find(cellName).GetComponent<HostCell>();
            Encyclopedia.Learn(cell.Entry);
            var swim = GameObject.FindWithTag("Player").GetComponent<SwimController>();
            var dock = swim.GetComponent<DockingController>();
            swim.Teleport(cell.Receptor.position + cell.Receptor.forward * 1.5f);
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.That(dock.HandleDockPress(), Is.True, $"docking with {cellName}");
            float t = 0f, suspicion = 0f;
            bool open = false;
            while (dock.State == DockingController.Phase.Docking && t < 6f)
            {
                dock.LineUpSpike();
                suspicion = dock.Suspicion;
                open = dock.OpenWide;
                t += Time.deltaTime;
                yield return null;
            }
            Assert.That(dock.State, Is.Not.EqualTo(DockingController.Phase.Docking), "locked in");
            done(t, suspicion, open);
            // Out again, hidden, for the next one.
            float w = 0f;
            while (dock.State != DockingController.Phase.Inside && w < 2f) { w += Time.deltaTime; yield return null; }
            dock.HandleDockPress();
            yield return null;
        }

        private static IEnumerator NewGame()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            float t = 0f;
            while (session.State != GameSession.Mode.Playing && t < 15f) { t += Time.unscaledDeltaTime; yield return null; }
            BreathedIn.Current?.Stop(); // about the breathing, not the opening breath (22.4)
            Assert.That(session.ZoneName, Is.EqualTo("Zone_Lungs"));
            yield return null;
        }
    }
}
