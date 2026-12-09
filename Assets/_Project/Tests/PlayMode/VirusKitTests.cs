using System.Collections;
using System.Collections.Generic;
using Lysogenic.Combat;
using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Movement;
using Lysogenic.Progression;
using Lysogenic.Species;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>
    /// Phase 16.1: the virus's skill (Decoys) and ultimate (Lytic storm), and the ultimate charging by playing, with
    /// the real player components, plus the storm in the real lungs. No input is pressed.
    /// </summary>
    public sealed class VirusKitTests
    {
        private readonly List<Object> spawned = new();
        private Zone zone;
        private string slotWas;
        private bool loadedGame;

        [SetUp]
        public void SetUp()
        {
            Experience.Restore(0);
            PlayerSpecies.Restore(null, 0f);
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-virus-kit-test";
            SaveStore.Delete();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (Object o in spawned)
                if (o != null) Object.Destroy(o);
            spawned.Clear();
            Experience.Restore(0);
            PlayerSpecies.Restore(null, 0f);
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            // Only after the real game: a hand-built room lives in the test runner's own scene, which must stay.
            if (loadedGame) yield return SceneReset.ToEmpty();
            loadedGame = false;
        }

        [UnityTest]
        public IEnumerator DecoysSwimOffWaitAndCoolDown()
        {
            Room();
            ImmuneTarget player = Player(Vector3.zero);
            yield return null;
            var kit = player.GetComponent<SpeciesAbilities>();
            var swarm = player.GetComponent<SwarmController>();
            Assert.That(kit.TrySkill(), Is.True);
            Assert.That(swarm.DecoyCount, Is.EqualTo(3));
            Assert.That(kit.SkillReady, Is.False);
            Assert.That(kit.TrySkill(), Is.False, "it has to cool down");

            yield return new WaitForSeconds(2f);
            Assert.That(swarm.WaitingCount, Is.EqualTo(3), "they swam off and wait to be chased");
            Assert.That(swarm.FollowingCount, Is.EqualTo(0));
            var decoys = new List<Vector3>();
            swarm.DecoyPositions(decoys);
            foreach (Vector3 d in decoys) Assert.That(Vector3.Distance(d, Vector3.zero), Is.GreaterThan(4f), "well away from you");
            swarm.RecallAll();
            yield return null;
            Assert.That(swarm.FollowingCount, Is.EqualTo(0), "decoys don't come back to you");
        }

        [UnityTest]
        public IEnumerator PoppingImmuneCellsChargesTheUltimate()
        {
            Room();
            Player(new Vector3(0f, 0f, 20f));
            Neutrophil n = Agent(Vector3.zero);
            yield return null;
            for (int i = 0; i < 3; i++) { n.Pop(); n.Return(); }
            Assert.That(PlayerSpecies.Charge, Is.EqualTo(PlayerSpecies.ChargePerPop * 3).Within(1e-4f));
            Assert.That(PlayerSpecies.UltimateReady, Is.False);
            n.Pop();
            Assert.That(PlayerSpecies.UltimateReady, Is.True);
        }

        [UnityTest]
        public IEnumerator TheLyticStormSendsEveryCopyAtTheNearestImmuneCell()
        {
            Room();
            ImmuneTarget player = Player(Vector3.zero);
            yield return null;
            var kit = player.GetComponent<SpeciesAbilities>();
            var swarm = player.GetComponent<SwarmController>();
            swarm.Spawn(Vector3.zero, 4);
            Neutrophil n = Agent(new Vector3(0f, 0f, 8f));
            yield return null;
            Assert.That(kit.TryUltimate(), Is.False, "not charged yet");

            PlayerSpecies.AddCharge(1f);
            float alertBefore = zone.Alert;
            Assert.That(kit.TryUltimate(), Is.True);
            Assert.That(PlayerSpecies.Charge, Is.EqualTo(0f), "spent");
            Assert.That(swarm.AttackingCount, Is.EqualTo(4));
            Assert.That(zone.Alert, Is.GreaterThan(alertBefore + 0.3f), "loud");

            float t = 0f;
            while (!n.IsPopped && t < 4f) { t += Time.deltaTime; yield return null; }
            Assert.That(n.IsPopped, Is.True, "four copies, a point each, pop a neutrophil");
            Assert.That(swarm.Count, Is.LessThan(4), "the ones that hit were spent");
        }

        [UnityTest]
        public IEnumerator InTheLungsTheStormBurstsYourSleepingCellsNearby()
        {
            loadedGame = true;
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            float t = 0f;
            while (session.State != GameSession.Mode.Playing && t < 15f) { t += Time.unscaledDeltaTime; yield return null; }
            yield return null;

            var player = GameObject.FindWithTag("Player").GetComponent<SpeciesAbilities>();
            Assert.That(player, Is.Not.Null, "the player has a species kit");
            HostCell near = GameObject.Find("Lining Cell 1").GetComponent<HostCell>();
            HostCell far = GameObject.Find("Lining Cell 5").GetComponent<HostCell>();
            Assert.That(near.InfectBySwarm(), Is.True);
            Assert.That(far.InfectBySwarm(), Is.True);
            Assert.That(PlayerSpecies.Charge, Is.EqualTo(PlayerSpecies.ChargePerInfection * 2).Within(1e-4f), "infecting charges it");
            player.GetComponent<SwimController>().Teleport(near.ExitPoint);
            yield return null;

            PlayerSpecies.AddCharge(1f);
            Assert.That(player.TryUltimate(), Is.True);
            Assert.That(near.State, Is.EqualTo(HostCell.CellState.Burst), "your sleeping cell nearby bursts");
            Assert.That(far.State, Is.EqualTo(HostCell.CellState.Sleeping), "one in the air sacs is too far away");
            Assert.That(player.GetComponent<SwarmController>().Count, Is.GreaterThan(0), "its copies came out");

            session.SaveNow();
            GameState saved = GameState.FromJson(SaveStore.Read());
            Assert.That(saved.species, Is.EqualTo(SpeciesCatalog.Virus));
            Assert.That(saved.ultimateCharge, Is.EqualTo(0f));
        }

        private void Room()
        {
            var z = new GameObject("Test Zone");
            spawned.Add(z);
            zone = z.AddComponent<Zone>();
            zone.Configure("Test room", new Vector3(80f, 40f, 80f), null);
        }

        private Neutrophil Agent(Vector3 position)
        {
            var go = new GameObject("Neutrophil");
            go.SetActive(false);
            go.AddComponent<Rigidbody>().isKinematic = true;
            go.AddComponent<SphereCollider>().radius = 0.7f;
            Neutrophil a = go.AddComponent<Neutrophil>();
            a.ConfigureBase("Neutrophil", null, 0.7f);
            a.Place(position, Vector3.forward);
            go.SetActive(true);
            spawned.Add(go);
            return a;
        }

        private ImmuneTarget Player(Vector3 position)
        {
            var go = new GameObject("Test Player");
            go.transform.position = position;
            go.AddComponent<Rigidbody>();
            go.AddComponent<SphereCollider>().radius = 0.45f;
            var swimSettings = ScriptableObject.CreateInstance<SwimSettings>();
            var crawlSettings = ScriptableObject.CreateInstance<CrawlSettings>();
            spawned.Add(swimSettings);
            spawned.Add(crawlSettings);
            go.SetActive(false);
            go.AddComponent<SwimController>().Configure(swimSettings, null);
            go.AddComponent<CrawlController>().Configure(crawlSettings, null);
            go.AddComponent<SwarmController>();
            go.AddComponent<DockingController>();
            go.AddComponent<ShellPlates>();
            go.AddComponent<SpikeRam>();
            go.AddComponent<SpeciesAbilities>();
            var target = go.AddComponent<ImmuneTarget>();
            go.SetActive(true);
            spawned.Add(go);
            return target;
        }
    }
}
