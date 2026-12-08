using System.Collections;
using System.Collections.Generic;
using Lysogenic.Combat;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Movement;
using Lysogenic.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>Shell plates and resting cells with the real player components in a hand-built room. No input is pressed.</summary>
    public sealed class PlatesFlowTests
    {
        private const float Grace = 2.6f; // just past the 2.5 s you can't be caught after arriving or a swallow

        private readonly List<Object> spawned = new();
        private Zone zone;
        private Transform spawnPoint;

        [SetUp]
        public void SetUp()
        {
            var z = new GameObject("Test Zone");
            spawned.Add(z);
            spawnPoint = new GameObject("Test Spawn").transform;
            spawnPoint.position = new Vector3(0f, 0f, -25f);
            spawned.Add(spawnPoint.gameObject);
            zone = z.AddComponent<Zone>();
            zone.Configure("Test room", new Vector3(80f, 40f, 80f), spawnPoint);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in spawned)
                if (o != null) Object.Destroy(o);
            spawned.Clear();
        }

        [UnityTest]
        public IEnumerator TwoSwallowsSpitYouOutAndTheThirdPopsYouBackToTheRestingCell()
        {
            ImmuneTarget player = Player(Vector3.zero);
            RestingCell rest = Resting(new Vector3(15f, 0f, 0f), Vector3.left);
            rest.Rest();
            Neutrophil n = Agent<Neutrophil>(new Vector3(-20f, 0f, 20f), Vector3.left);
            yield return new WaitForSeconds(Grace);

            Vector3 from = player.transform.position + Vector3.back;
            player.Catch("Neutrophil", from);
            Assert.That(player.Plates.Current, Is.EqualTo(3), "a swallow costs 2 plates");
            Assert.That(player.transform.position.z, Is.GreaterThan(2f), "spat out away from the cell that caught you");
            Assert.That(player.Pops, Is.EqualTo(0));

            player.Catch("Neutrophil", player.transform.position);
            Assert.That(player.Plates.Current, Is.EqualTo(3), "can't be swallowed again straight away");

            yield return new WaitForSeconds(Grace);
            player.Catch("Neutrophil", player.transform.position + Vector3.back);
            Assert.That(player.Plates.Current, Is.EqualTo(1));

            yield return new WaitForSeconds(Grace);
            NoiseEvents.Emit(n.transform.position + Vector3.left * 3f, NoiseEvents.Burst);
            zone.RaiseAlert(0.8f);
            Assert.That(n.State, Is.EqualTo(ImmuneAgent.Mode.Investigate), "it heard something");

            player.Catch("Neutrophil", player.transform.position + Vector3.back);
            Assert.That(player.Pops, Is.EqualTo(1), "the last plate popped you");
            Assert.That(player.Plates.Current, Is.EqualTo(player.Plates.Max), "every plate back");
            Assert.That(Vector3.Distance(player.transform.position, rest.ExitPoint), Is.LessThan(0.5f), "back at the lit resting cell");
            Assert.That(zone.Alert, Is.EqualTo(0f), "the zone calmed right down");
            Assert.That(n.State, Is.EqualTo(ImmuneAgent.Mode.Patrol), "its immune cells went back to their patrols");
            Assert.That(n.Awareness, Is.EqualTo(0f));
            yield return null;
            Assert.That(player.CanBeCaught, Is.False, "a moment of grace after coming back");
        }

        [UnityTest]
        public IEnumerator WithNoRestingCellLitYouComeBackAtTheZonesStart()
        {
            ImmuneTarget player = Player(Vector3.zero);
            Resting(new Vector3(15f, 0f, 0f), Vector3.left); // there, but never rested in
            yield return null;
            Assert.That(RestingCell.Last, Is.Null);
            player.Plates.TakeHit(5, "test");
            Assert.That(player.Pops, Is.EqualTo(1));
            Assert.That(Vector3.Distance(player.transform.position, spawnPoint.position), Is.LessThan(0.5f));
            Assert.That(player.Plates.Current, Is.EqualTo(5));
        }

        [UnityTest]
        public IEnumerator RestingInARestingCellLightsItRefillsYourPlatesAndHidesYou()
        {
            RestingCell rest = Resting(new Vector3(0f, 0f, 10f), Vector3.back);
            ImmuneTarget player = Player(rest.ExitPoint);
            DockingController dock = player.Docker;
            SwimController swim = player.GetComponent<SwimController>();
            int infectedBefore = HostCell.InfectedCount;
            RestingCell rested = null;
            dock.EnteredRestingCell += c => rested = c;
            player.Plates.TakeHit(3, "test");
            yield return null;

            Assert.That(dock.RestingCandidate, Is.SameAs(rest), "in reach");
            Assert.That(dock.Prompt, Does.Contain("checkpoint"), "an unlit one says it becomes your checkpoint");
            Assert.That(rest.IsLit, Is.False);
            Assert.That(dock.HandleDockPress(), Is.True, "dock press slips in, no receptor to fit");
            Assert.That(dock.IsResting && swim.IsHeld, Is.True);
            Assert.That(dock.State, Is.EqualTo(DockingController.Phase.None), "not docking with a host cell");

            yield return new WaitForSeconds(0.6f);
            Assert.That(dock.IsRestingInside, Is.True);
            Assert.That(rested, Is.SameAs(rest));
            Assert.That(rest.IsLit, Is.True);
            Assert.That(RestingCell.Last, Is.SameAs(rest), "it's the checkpoint now");
            Assert.That(player.Plates.Current, Is.EqualTo(player.Plates.Max), "every plate refilled");
            Assert.That(player.IsHidden && player.Visibility == 0f, Is.True, "hidden inside");
            Assert.That(HostCell.InfectedCount, Is.EqualTo(infectedBefore), "it isn't a host cell");
            Assert.That(zone.CellCount, Is.EqualTo(0), "and doesn't count towards the zone");

            Assert.That(dock.HandleDockPress(), Is.True, "dock press leaves");
            Assert.That(dock.IsResting || swim.IsHeld, Is.False);
            Assert.That(Vector3.Distance(swim.transform.position, rest.ExitPoint), Is.LessThan(0.5f));
            yield return null;
            Assert.That(dock.Prompt, Does.Contain("refills your plates").And.Not.Contain("checkpoint"), "a lit one just refills");
        }

        [UnityTest]
        public IEnumerator PlatesRegrowInsideAnInfectedCellButNotOutside()
        {
            HostCell cell = Cell(Vector3.zero);
            ImmuneTarget player = Player(cell.Receptor.position + cell.Receptor.forward * 1.5f);
            player.Plates.Configure(5, 2f); // quick, for the test
            player.Plates.TakeHit(4, "test");
            yield return new WaitForSeconds(1f);
            Assert.That(player.Plates.Current, Is.EqualTo(1), "no regrowth out in the open");

            Assert.That(player.Docker.HandleDockPress(), Is.True);
            float t = 0f;
            while (!player.Docker.IsInside && t < 3f) { t += Time.deltaTime; yield return null; }
            Assert.That(player.Docker.IsInside, Is.True, "got in");
            yield return new WaitForSeconds(1.1f);
            Assert.That(player.Plates.Current, Is.GreaterThanOrEqualTo(3), "two a second inside");
            yield return new WaitForSeconds(1.5f);
            Assert.That(player.Plates.Current, Is.EqualTo(5), "up to the most");
        }

        private RestingCell Resting(Vector3 position, Vector3 facing)
        {
            var go = new GameObject("Resting Cell: Test");
            go.transform.SetPositionAndRotation(position, Quaternion.LookRotation(facing));
            var door = new GameObject("Door").transform;
            door.SetParent(go.transform, false);
            door.localPosition = new Vector3(0f, 0f, 1.5f);
            RestingCell rest = go.AddComponent<RestingCell>();
            rest.Configure("Resting cell", door, null, null, null, null);
            spawned.Add(go);
            return rest;
        }

        private HostCell Cell(Vector3 position)
        {
            var type = ScriptableObject.CreateInstance<CellType>();
            type.displayName = "Test cell";
            type.receptor = ReceptorShape.Wedge;
            type.fitTolerance = 180f;
            type.lockTime = 0.3f;
            type.suspicionTime = 30f;
            type.entry = new EncyclopediaEntry { id = "test-cell", title = "Test cell" };
            Encyclopedia.Learn(type.entry);
            spawned.Add(type);
            var go = new GameObject("Test Cell");
            go.transform.position = position;
            go.AddComponent<Rigidbody>().isKinematic = true;
            var receptor = new GameObject("Receptor").transform;
            receptor.SetParent(go.transform, false);
            receptor.localPosition = new Vector3(0f, 0f, 1.2f);
            var dockPoint = new GameObject("Dock Point").transform;
            dockPoint.SetParent(receptor, false);
            dockPoint.localPosition = new Vector3(1f, 0f, 0.85f);
            var cell = go.AddComponent<HostCell>();
            cell.Configure(type, receptor, null, null, dockPoint, null, null, null, null, null, null, 0f, 0f);
            spawned.Add(go);
            return cell;
        }

        private T Agent<T>(Vector3 position, Vector3 facing) where T : ImmuneAgent
        {
            var go = new GameObject(typeof(T).Name);
            go.SetActive(false);
            go.AddComponent<Rigidbody>().isKinematic = true;
            go.AddComponent<SphereCollider>().radius = 0.7f;
            T a = go.AddComponent<T>();
            a.ConfigureBase(typeof(T).Name, null, 0.7f);
            a.Place(position, facing);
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
            var target = go.AddComponent<ImmuneTarget>();
            go.SetActive(true);
            spawned.Add(go);
            return target;
        }
    }
}
