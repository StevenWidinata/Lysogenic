using System.Collections;
using System.Collections.Generic;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Movement;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>The real immune cells, zone and player for a few seconds each. No input is pressed.</summary>
    public sealed class ImmuneFlowTests
    {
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
        public IEnumerator ANeutrophilSpotsYouInTheOpenWarnsAndLungesAtYou()
        {
            ImmuneTarget player = Player(new Vector3(0f, 0f, 7f));
            yield return new WaitForSeconds(2.7f); // past the arrival grace
            Neutrophil n = Agent<Neutrophil>(Vector3.zero, Vector3.forward);

            float t = 0f;
            bool warned = false, warnedBeforeHit = false;
            while (player.LastStruckAt < 0f && t < 6f)
            {
                warned |= n.State == ImmuneAgent.Mode.Windup;
                t += Time.deltaTime;
                yield return null;
            }
            warnedBeforeHit = warned;
            Assert.That(warnedBeforeHit, Is.True, "it warned before it lunged");
            Assert.That(player.LastStruckAt, Is.GreaterThan(0f), "the lunge hit you");
            Assert.That(player.Plates.Current, Is.EqualTo(player.Plates.Max - 1), "a lunge costs a plate");
            Assert.That(player.LastCaughtAt, Is.LessThan(0f), "a hit, not a swallow");
            Assert.That(player.Pops, Is.EqualTo(0), "not popped yet");
            Assert.That(zone.Alert, Is.GreaterThan(0f), "being seen raised the alert");
        }

        [UnityTest]
        public IEnumerator ANeutrophilKnocksYouAwayIfYouSwimIntoIt()
        {
            ImmuneTarget player = Player(new Vector3(0f, 0f, 30f));
            yield return new WaitForSeconds(2.7f);
            Neutrophil n = Agent<Neutrophil>(Vector3.zero, Vector3.back); // looking away
            yield return null;
            player.GetComponent<Lysogenic.Movement.SwimController>().Teleport(new Vector3(0f, 0f, 1f));
            float t = 0f;
            while (player.LastStruckAt < 0f && t < 1f) { t += Time.deltaTime; yield return null; }
            Assert.That(player.LastStruckAt, Is.GreaterThan(0f), "touching it knocks you");
            Assert.That(player.LastCaughtAt, Is.LessThan(0f), "only a macrophage swallows you whole");
            Assert.That(player.Plates.Current, Is.EqualTo(player.Plates.Max - 1));
            yield return new WaitForSeconds(0.4f);
            Assert.That(Vector3.Distance(player.transform.position, n.transform.position), Is.GreaterThan(1.5f), "shoved away");
        }

        [UnityTest]
        public IEnumerator AWallBetweenKeepsYouUnseen()
        {
            Player(new Vector3(0f, 0f, 7f));
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = new Vector3(0f, 0f, 3.5f);
            wall.transform.localScale = new Vector3(6f, 6f, 0.5f);
            spawned.Add(wall);
            Neutrophil n = Agent<Neutrophil>(Vector3.zero, Vector3.forward);
            yield return new WaitForSeconds(2.5f);
            Assert.That(n.SeesPlayer, Is.False);
            Assert.That(n.Awareness, Is.EqualTo(0f));
            Assert.That(n.State, Is.EqualTo(ImmuneAgent.Mode.Patrol));
        }

        [UnityTest]
        public IEnumerator ABurstNearbyDrawsItOverAndRaisesTheAlert()
        {
            Player(new Vector3(30f, 0f, 30f));
            Neutrophil n = Agent<Neutrophil>(Vector3.zero, Vector3.forward);
            yield return null;
            NoiseEvents.Emit(new Vector3(0f, 0f, -15f), NoiseEvents.Burst);
            Assert.That(n.State, Is.EqualTo(ImmuneAgent.Mode.Investigate));
            Assert.That(zone.Alert, Is.EqualTo(NoiseEvents.Burst.alert).Within(0.01f));
            yield return new WaitForSeconds(2f);
            Assert.That(n.transform.position.z, Is.LessThan(-3f), "it went to look");
        }

        [UnityTest]
        public IEnumerator AMacrophageStopsToEatDecoys()
        {
            ImmuneTarget player = Player(new Vector3(0f, 0f, -20f));
            SwarmController swarm = player.GetComponent<SwarmController>();
            Macrophage m = Agent<Macrophage>(new Vector3(0f, 0f, 0f), Vector3.back);
            yield return null;
            swarm.Spawn(player.transform.position, 2);
            swarm.SendTo(new Vector3(0f, 0f, -7f), 2);

            float t = 0f;
            while (swarm.Count > 0 && t < 10f) { t += Time.deltaTime; yield return null; }
            Assert.That(swarm.Count, Is.EqualTo(0), "it ate them");
            Assert.That(m.State, Is.EqualTo(ImmuneAgent.Mode.Digest), "and stopped to digest");
            Assert.That(player.LastCaughtAt, Is.LessThan(0f), "you got away");
        }

        [UnityTest]
        public IEnumerator AnAlarmedRoomCallsReinforcementsThatLeaveWhenItCalms()
        {
            Player(new Vector3(30f, 0f, 30f));
            Neutrophil template = Agent<Neutrophil>(new Vector3(0f, 10f, 0f), Vector3.forward);
            template.gameObject.SetActive(false);
            var entrance = new GameObject("Entrance").transform;
            entrance.position = new Vector3(0f, 10f, -20f);
            spawned.Add(entrance.gameObject);
            var reinforce = zone.gameObject.AddComponent<Reinforcements>();
            reinforce.Configure(template, entrance, 1);
            yield return null;
            Assert.That(reinforce.Arrived, Is.EqualTo(0));

            zone.RaiseAlert(0.7f);
            yield return null;
            yield return null;
            Assert.That(reinforce.Arrived, Is.EqualTo(1));

            zone.CalmBy(0f);
            yield return null;
            yield return null;
            Assert.That(reinforce.Arrived, Is.EqualTo(0));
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
            var target = go.AddComponent<ImmuneTarget>();
            go.SetActive(true);
            spawned.Add(go);
            return target;
        }
    }
}
