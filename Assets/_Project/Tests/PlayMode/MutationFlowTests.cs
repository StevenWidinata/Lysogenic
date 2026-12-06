using System.Collections;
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
    /// In the real lungs: infections, bursts and scans earn genetic material; the mutation screen opens only inside an
    /// infected cell and stops time; buying the Block spike lets you swap to it; the genome is saved.
    /// </summary>
    public sealed class MutationFlowTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-mutation-test";
            SaveStore.Delete();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            MutationScreen.Current?.Close();
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            Time.timeScale = 1f;
            Genome.Restore(0, null);
            yield return SceneReset.ToEmpty();
        }

        [UnityTest]
        public IEnumerator InfectionsBurstsAndScansEarnMaterial()
        {
            yield return NewGame();
            Assert.That(Genome.Material, Is.EqualTo(0));
            Assert.That(Genome.OwnedCount, Is.EqualTo(0));

            HostCell cell = GameObject.Find("Lining Cell 1").GetComponent<HostCell>();
            Assert.That(cell.InfectBySwarm(), Is.True);
            Assert.That(Genome.Material, Is.EqualTo(Genome.ForInfection));
            Assert.That(cell.Burst(), Is.True);
            Assert.That(Genome.Material, Is.EqualTo(Genome.ForInfection + Genome.ForBurst));
            Assert.That(Encyclopedia.Learn(cell.Entry), Is.True);
            Assert.That(Genome.Material, Is.EqualTo(Genome.ForInfection + Genome.ForBurst + Genome.ForScan));
            Assert.That(Encyclopedia.Learn(cell.Entry), Is.False);
            Assert.That(Genome.Material, Is.EqualTo(Genome.ForInfection + Genome.ForBurst + Genome.ForScan), "a second scan of the same thing pays nothing");
        }

        [UnityTest]
        public IEnumerator GrowTheBlockSpikeInsideACellAndSwapToIt()
        {
            yield return NewGame();
            MutationScreen screen = MutationScreen.Current;
            Assert.That(screen, Is.Not.Null);
            Assert.That(screen.CanOpen, Is.False, "not out in the open");

            // Scan a cell, then dock with it (lining the spike up as a player would).
            HostCell cell = GameObject.Find("Lining Cell 1").GetComponent<HostCell>();
            Encyclopedia.Learn(cell.Entry);
            var swim = GameObject.FindWithTag("Player").GetComponent<SwimController>();
            var dock = swim.GetComponent<DockingController>();
            swim.Teleport(cell.Receptor.position + cell.Receptor.forward * 1.5f);
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.That(dock.HandleDockPress(), Is.True);
            float t = 0f;
            while (dock.State != DockingController.Phase.Inside && t < 6f)
            {
                dock.LineUpSpike();
                t += Time.deltaTime;
                yield return null;
            }
            Assert.That(dock.State, Is.EqualTo(DockingController.Phase.Inside));
            Assert.That(dock.SwapSpike(), Is.False, "only the Wedge so far");

            Genome.Earn(2, "test");
            Assert.That(screen.CanOpen, Is.True);
            screen.Open();
            Assert.That(screen.IsOpen, Is.True);
            Assert.That(Time.timeScale, Is.EqualTo(0f), "time stands still while you choose");
            Assert.That(screen.Selected, Is.EqualTo(MutationTree.BlockSpike), "it points you at what you can afford");
            Assert.That(screen.BuySelected(), Is.True);
            Assert.That(Genome.Has(MutationTree.BlockSpike), Is.True);
            Assert.That(Genome.Material, Is.EqualTo(Genome.ForScan + Genome.ForInfection + 2 - 2));
            screen.Close();
            Assert.That(Time.timeScale, Is.EqualTo(1f));

            Assert.That(dock.SwapSpike(), Is.True);
            Assert.That(dock.Spike, Is.EqualTo(ReceptorShape.Block));

            GameSession.Current.SaveNow();
            GameState saved = GameState.FromJson(SaveStore.Read());
            Assert.That(saved.mutations, Does.Contain(MutationTree.BlockSpike));
            Assert.That(saved.spike, Is.EqualTo((int)ReceptorShape.Block));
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
            Assert.That(session.ZoneName, Is.EqualTo("Zone_Lungs"));
            yield return null;
        }
    }
}
