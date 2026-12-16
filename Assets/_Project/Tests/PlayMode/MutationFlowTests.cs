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
    /// In the real lungs: infections, bursts and scans earn genetic material (infections a little exp too); the mutation screen opens only inside an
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
            Experience.Restore(0);
            yield return SceneReset.ToEmpty();
        }

        [UnityTest]
        public IEnumerator InfectionsBurstsAndScansEarnMaterial()
        {
            yield return NewGame();
            Assert.That(Genome.Material, Is.EqualTo(0));
            Assert.That(Genome.OwnedCount, Is.EqualTo(0));

            HostCell cell = GameObject.Find("Lining Cell 1").GetComponent<HostCell>();
            int exp = Experience.Exp;
            Assert.That(cell.InfectBySwarm(), Is.True);
            Assert.That(Genome.Material, Is.EqualTo(Genome.ForInfection));
            Assert.That(Experience.Exp, Is.EqualTo(exp + LevelMath.ExpForInfection), "infecting pays a little exp too");
            Assert.That(cell.Burst(), Is.True);
            Assert.That(Genome.Material, Is.EqualTo(Genome.ForInfection + Genome.ForBurst));
            Assert.That(Experience.Exp, Is.EqualTo(exp + LevelMath.ExpForInfection), "a burst pays material, not exp");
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

        [UnityTest]
        public IEnumerator WhatYouGrowShowsOnYouYourCopiesAndThePreview()
        {
            yield return NewGame();
            GameObject player = GameObject.FindWithTag("Player");
            MutationLook look = player.GetComponentInChildren<MutationLook>(true);
            Assert.That(look, Is.Not.Null, "the player wears a mutation look");
            foreach (Mutation m in MutationTree.All)
                Assert.That(look.Shows(m.Id), Is.False, $"a new virus shows no {m.Name}");

            Transform fiber = player.transform.Find("Visual/Leg 1/Fiber");
            float thin = fiber.localScale.x;
            Genome.Grant(MutationTree.QuietBurst, MutationTree.StrongTail, MutationTree.SureGrip, MutationTree.SlickCoat);
            Assert.That(look.Shows(MutationTree.QuietBurst), Is.True);
            Assert.That(look.Shows(MutationTree.StrongTail), Is.True);
            Assert.That(fiber.localScale.x, Is.GreaterThan(thin * 1.3f), "Strong tail thickens the fibers");
            Assert.That(look.Shows(MutationTree.SureGrip), Is.True);
            Assert.That(look.Shows(MutationTree.SlickCoat), Is.True);
            Assert.That(look.Shows(MutationTree.AgainstCurrent), Is.False);

            // Copies are clones: they wear the same, even what's grown after they were born.
            SwarmController swarm = player.GetComponent<SwarmController>();
            swarm.Spawn(player.transform.position + Vector3.up * 2f, 2);
            yield return null;
            MutationLook[] copies = Object.FindObjectsByType<MutationLook>();
            int copyLooks = 0;
            foreach (MutationLook c in copies)
            {
                if (c == look) continue;
                copyLooks++;
                Assert.That(c.Size, Is.LessThan(1f));
                Assert.That(c.Shows(MutationTree.QuietBurst), Is.True);
                Assert.That(c.Shows(MutationTree.StrongTail), Is.True, "a copy grows a little tail instead");
            }
            Assert.That(copyLooks, Is.EqualTo(2));
            Genome.Grant(MutationTree.BlockSpike);
            foreach (MutationLook c in Object.FindObjectsByType<MutationLook>())
                Assert.That(c.Shows(MutationTree.BlockSpike), Is.True);

            // The screen's preview follows the genome, and a part bought there pops in from nothing.
            MutationScreen screen = MutationScreen.Current;
            screen.OpenPreview();
            MutationLook preview = screen.PreviewLook;
            Assert.That(preview, Is.Not.Null, "opening the screen makes the preview");
            Assert.That(preview.Shows(MutationTree.QuietBurst), Is.True);
            Assert.That(preview.Shows(MutationTree.LongSpring), Is.False);
            Genome.Earn(20, "test");
            Assert.That(Genome.Buy(MutationTree.QuickLock), Is.True);
            Assert.That(preview.Shows(MutationTree.QuickLock), Is.True);
            Transform collar = null;
            foreach (Transform part in preview.GetComponentsInChildren<Transform>(true))
                if (MutationLook.ModelPartId(part.name) == MutationTree.QuickLock) collar = part;
            Assert.That(collar, Is.Not.Null, "the preview wears the Blender clamp");
            Assert.That(collar.localScale.magnitude, Is.LessThan(0.2f), "it starts small and pops in");
            float t = 0f;
            while (t < 0.8f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.That(collar.localScale.x, Is.EqualTo(1f).Within(1e-3f), "then settles at full size");
            screen.Close();

            // The virus itself grows the collar too.
            Assert.That(look.Shows(MutationTree.QuickLock), Is.True);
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
