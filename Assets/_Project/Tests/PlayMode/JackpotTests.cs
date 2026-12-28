using System.Collections;
using Lysogenic.Body;
using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Infection;
using Lysogenic.Movement;
using Lysogenic.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>
    /// Phase 18.2 in the real lungs (decided 2026-12-10, GDD 6.12): three golden jackpot cells with three rings each,
    /// which don't count towards taking the lungs and can't be taken by copies; docking one takes three held-fit
    /// breaths in, it never gets suspicious, and it pays 5 genetic material, 10 exp and its notebook page.
    /// </summary>
    public sealed class JackpotTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            Genome.Restore(0, null);
            Experience.Restore(0);
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-jackpot-test";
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
        public IEnumerator ThreeGoldenJackpotsThatDontCountAndCopiesCantTake()
        {
            yield return NewGame();
            Zone lungs = Zone.At(GameObject.Find("Lining Cell 1").transform.position);
            for (int i = 1; i <= 3; i++)
            {
                GameObject go = GameObject.Find($"Jackpot Cell {i}");
                Assert.That(go, Is.Not.Null, $"jackpot {i} is built");
                HostCell c = go.GetComponent<HostCell>();
                Assert.That(c.IsJackpot, Is.True);
                Assert.That(c.Zone, Is.EqualTo(lungs), "in the lungs");
                Assert.That(go.GetComponentsInChildren<BreathRing>().Length, Is.EqualTo(JackpotMath.Rings), "three rings");
                Assert.That(c.InfectBySwarm(), Is.False, "copies can't take a jackpot");
                Assert.That(c.State, Is.EqualTo(HostCell.CellState.Healthy));
            }
            Assert.That(lungs.CellCount, Is.EqualTo(23), "they don't count towards taking the lungs");
        }

        [UnityTest]
        public IEnumerator AJackpotTakesThreeHeldBreathsInAndPays()
        {
            yield return NewGame();
            BodyRhythm rhythm = BodyRhythm.Current;
            HostCell cell = GameObject.Find("Jackpot Cell 1").GetComponent<HostCell>();
            Encyclopedia.Learn(cell.Entry);
            var swim = GameObject.FindWithTag("Player").GetComponent<SwimController>();
            var dock = swim.GetComponent<DockingController>();
            int material = Genome.Material, exp = Experience.Exp;

            rhythm.SetBreathOverride(0.5f, -1f);
            swim.Teleport(cell.Receptor.position + cell.Receptor.forward * 1.5f);
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.That(dock.HandleDockPress(), Is.True, "docking with the jackpot");
            Assert.That(dock.IsJackpotDock, Is.True);

            // Lined up on the breath out: nothing.
            yield return Hold(dock, 1f);
            Assert.That(dock.RingsLit, Is.EqualTo(0), "only the breath in counts");

            for (int breath = 1; breath <= JackpotMath.Rings; breath++)
            {
                rhythm.SetBreathOverride(0.5f, 1f);
                yield return Hold(dock, JackpotMath.RingHold + 0.3f);
                if (breath < JackpotMath.Rings)
                {
                    Assert.That(dock.RingsLit, Is.EqualTo(breath), $"a ring for breath {breath}");
                    Assert.That(cell.RingsLit, Is.EqualTo(breath), "the cell shows it");
                    Assert.That(dock.Suspicion, Is.EqualTo(0f), "never suspicious");
                    rhythm.SetBreathOverride(0.5f, -1f);
                    yield return Hold(dock, 0.5f);
                }
            }
            float t = 0f;
            while (!dock.IsInside && t < 2f) { t += Time.deltaTime; yield return null; }
            Assert.That(dock.IsInside, Is.True, "three in a row: you're in");
            Assert.That(cell.IsTaken, Is.True);
            Assert.That(Genome.Material - material, Is.EqualTo(JackpotMath.Material), "5 genetic material");
            Assert.That(Experience.Exp - exp, Is.EqualTo(JackpotMath.Exp), "10 exp");
            Assert.That(Encyclopedia.IsKnown(NotebookCatalog.JackpotPage), Is.True, "its notebook page");
            Assert.That(cell.Zone.TakenCount, Is.EqualTo(0), "and it doesn't count as a lung cell taken");
        }

        private static IEnumerator Hold(DockingController dock, float seconds)
        {
            for (float t = 0f; t < seconds && dock.State == DockingController.Phase.Docking; t += Time.deltaTime)
            {
                dock.LineUpSpike();
                yield return null;
            }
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
