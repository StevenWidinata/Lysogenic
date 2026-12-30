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
    /// <summary>
    /// Being swallowed by a macrophage and breaking out, with the real player components in a hand-built room.
    /// Presses go through <see cref="ImmuneTarget.PushOut"/>; no input device is used.
    /// </summary>
    public sealed class SwallowFlowTests
    {
        private const float Grace = 2.6f; // just past the 2.5 s you can't be caught after arriving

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
        public IEnumerator TouchingAMacrophageSwallowsYouAndHoldsYouInside()
        {
            ImmuneTarget player = Player(new Vector3(0f, 0f, 20f));
            yield return new WaitForSeconds(Grace);
            Macrophage m = Agent<Macrophage>(Vector3.zero, Vector3.back);
            yield return Swallowed(player, m);

            Assert.That(player.SwallowedBy, Is.EqualTo(m));
            Assert.That(m.State, Is.EqualTo(ImmuneAgent.Mode.Hold));
            Assert.That(player.Plates.Current, Is.EqualTo(player.Plates.Max), "being swallowed costs nothing by itself");
            Assert.That(player.Visibility, Is.EqualTo(0f), "nothing else can see you in there");
            Assert.That(player.CanBeCaught, Is.False);
            Assert.That(player.GetComponent<SpikeRam>().TryRam(), Is.False, "you can't ram from inside");
            Assert.That(player.GetComponent<Dash>().TryDash(), Is.False, "or dash");

            Vector3 held = m.transform.position;
            yield return new WaitForSeconds(1f);
            Assert.That(player.IsSwallowed, Is.True);
            Assert.That(Vector3.Distance(m.transform.position, held), Is.LessThan(0.1f), "it stays still while it holds you");
            Assert.That(Vector3.Distance(player.transform.position, m.transform.position), Is.LessThan(0.2f), "held at its centre");
        }

        [UnityTest]
        public IEnumerator MashingBreaksYouOutLeavingItDizzyAndYouUnhurt()
        {
            ImmuneTarget player = Player(new Vector3(0f, 0f, 20f));
            yield return new WaitForSeconds(Grace);
            Macrophage m = Agent<Macrophage>(Vector3.zero, Vector3.back);
            yield return Swallowed(player, m);

            for (int i = 0; i < BreakFreeMeter.DefaultPresses; i++) player.PushOut();
            Assert.That(player.IsSwallowed, Is.False, "out");
            Assert.That(player.LastBrokeFreeAt, Is.GreaterThan(0f));
            Assert.That(player.Plates.Current, Is.EqualTo(player.Plates.Max), "no plates lost");
            Assert.That(m.IsStunned, Is.True, "it's left dizzy");
            Assert.That(m.Health, Is.EqualTo(m.MaxHealth), "but not hurt");
            Assert.That(player.CanBeCaught, Is.False, "a moment of grace");
            Assert.That(Vector3.Distance(player.transform.position, m.transform.position), Is.GreaterThan(m.BodyRadius + player.Radius),
                "outside it");
            Assert.That(player.GetComponent<SpikeRam>().TryRam(), Is.False, "the press that freed you doesn't ram as well");

            yield return new WaitForSeconds(0.3f);
            Assert.That(player.IsSwallowed, Is.False, "it can't swallow you straight back");
            Assert.That(player.GetComponent<SpikeRam>().TryRam(), Is.True, "and now you can hit back");
        }

        [UnityTest]
        public IEnumerator TooSlowAndItSpitsYouOutThreePlatesLighter()
        {
            ImmuneTarget player = Player(new Vector3(0f, 0f, 20f));
            yield return new WaitForSeconds(Grace);
            Macrophage m = Agent<Macrophage>(Vector3.zero, Vector3.back);
            yield return Swallowed(player, m);

            for (int i = 0; i < 5; i++) player.PushOut(); // not enough
            float t = 0f;
            while (player.IsSwallowed && t < BreakFreeMeter.DefaultTimeLimit + 1f) { t += Time.deltaTime; yield return null; }
            Assert.That(player.IsSwallowed, Is.False);
            Assert.That(t, Is.GreaterThan(BreakFreeMeter.DefaultTimeLimit - 0.5f), "you had the whole time");
            Assert.That(player.LastSpatOutAt, Is.GreaterThan(0f));
            Assert.That(player.Plates.Current, Is.EqualTo(player.Plates.Max - 3), "it costs three plates");
            Assert.That(player.Pops, Is.EqualTo(0));
            Assert.That(m.State, Is.EqualTo(ImmuneAgent.Mode.Rest), "it settles down after spitting you out");
            Assert.That(Vector3.Distance(player.transform.position, m.transform.position), Is.GreaterThan(m.BodyRadius + player.Radius));
            Assert.That(player.CanBeCaught, Is.False, "a moment of grace");
        }

        [UnityTest]
        public IEnumerator FailingOnYourLastPlatesPopsYouBackToTheRestingCell()
        {
            ImmuneTarget player = Player(new Vector3(0f, 0f, 20f));
            RestingCell rest = Resting(new Vector3(15f, 0f, 0f), Vector3.left);
            rest.Rest();
            player.GetComponent<SwimController>().Teleport(new Vector3(0f, 0f, 20f));
            yield return new WaitForSeconds(Grace);
            player.Plates.TakeHit(3, "test");
            Assert.That(player.Plates.Current, Is.EqualTo(2));
            yield return new WaitForSeconds(1f);
            Macrophage m = Agent<Macrophage>(Vector3.zero, Vector3.back);
            yield return Swallowed(player, m);
            zone.RaiseAlert(0.8f);

            float t = 0f;
            while (player.IsSwallowed && t < BreakFreeMeter.DefaultTimeLimit + 1f) { t += Time.deltaTime; yield return null; }
            Assert.That(player.Pops, Is.EqualTo(1), "three plates was more than you had");
            Assert.That(player.Plates.Current, Is.EqualTo(player.Plates.Max), "every plate back");
            Assert.That(Vector3.Distance(player.transform.position, rest.ExitPoint), Is.LessThan(0.5f), "back at the lit resting cell");
            Assert.That(zone.Alert, Is.EqualTo(0f), "the zone calmed down");
            Assert.That(m.State, Is.EqualTo(ImmuneAgent.Mode.Patrol), "and the macrophage went back to its patrol");
            Assert.That(player.GetComponent<SwimController>().IsHeld, Is.False);
        }

        [UnityTest]
        public IEnumerator CopiesNearbyPushYouOutFaster()
        {
            ImmuneTarget player = Player(new Vector3(0f, 0f, 20f));
            yield return new WaitForSeconds(Grace);
            Macrophage m = Agent<Macrophage>(Vector3.zero, Vector3.back);
            yield return Swallowed(player, m);
            SwarmController swarm = player.GetComponent<SwarmController>();
            swarm.Spawn(m.transform.position + Vector3.forward * 2.5f, 3);
            yield return null;
            Assert.That(swarm.Count, Is.EqualTo(3), "it doesn't eat copies while it holds you");

            for (int i = 0; i < 6; i++) player.PushOut(); // not enough on your own
            float t = 0f;
            while (player.IsSwallowed && t < 3f) { t += Time.deltaTime; yield return null; }
            Assert.That(player.IsSwallowed, Is.False, "the copies pushed you the rest of the way");
            Assert.That(player.LastBrokeFreeAt, Is.GreaterThan(0f), "broke out, not spat out");
            Assert.That(player.Plates.Current, Is.EqualTo(player.Plates.Max));
        }

        [UnityTest]
        public IEnumerator LeavingAnotherWayEndsTheStruggle()
        {
            ImmuneTarget player = Player(new Vector3(0f, 0f, 20f));
            yield return new WaitForSeconds(Grace);
            Macrophage m = Agent<Macrophage>(Vector3.zero, Vector3.back);
            yield return Swallowed(player, m);

            player.GetComponent<SwimController>().Teleport(new Vector3(0f, 0f, 20f)); // the F7 dev key, say
            yield return null;
            yield return null;
            Assert.That(player.IsSwallowed, Is.False);
            Assert.That(m.State, Is.Not.EqualTo(ImmuneAgent.Mode.Hold), "it stopped holding");
            Assert.That(player.Plates.Current, Is.EqualTo(player.Plates.Max));
        }

        [UnityTest]
        public IEnumerator NeutrophilsAndTCellsKnockYouAwayInsteadOfSwallowing()
        {
            var c = new GameObject("Test Clock");
            spawned.Add(c);
            BodyClock clock = c.AddComponent<BodyClock>();
            clock.Configure(600f, daysForAStep: 1f); // fever on day 3, antibodies 5, T cells 7
            clock.Memory.Expose(ReceptorShape.Wedge, 0.6f); // a T cell only bothers with a learned spike
            ImmuneTarget player = Player(new Vector3(0f, 0f, 30f));
            yield return new WaitForSeconds(Grace);
            TCell tc = Agent<TCell>(new Vector3(-10f, 0f, 0f), Vector3.back);
            yield return null;
            player.GetComponent<SwimController>().Teleport(tc.transform.position + Vector3.forward);
            float t = 0f;
            while (player.LastStruckAt < 0f && t < 1f) { t += Time.deltaTime; yield return null; }
            Assert.That(player.LastStruckAt, Is.GreaterThan(0f), "touching it knocks you");
            Assert.That(player.IsSwallowed, Is.False);
            Assert.That(player.LastCaughtAt, Is.LessThan(0f), "not swallowed");
            Assert.That(player.Plates.Current, Is.EqualTo(player.Plates.Max - 1));
        }

        /// <summary>Put the player against the macrophage and wait for the swallow.</summary>
        private IEnumerator Swallowed(ImmuneTarget player, Macrophage m)
        {
            yield return null;
            player.GetComponent<SwimController>().Teleport(m.transform.position + Vector3.forward);
            float t = 0f;
            while (!player.IsSwallowed && t < 1f) { t += Time.deltaTime; yield return null; }
            Assert.That(player.IsSwallowed, Is.True, "touching a macrophage swallows you");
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
            go.AddComponent<SpikeRam>();
            go.AddComponent<Dash>();
            var target = go.AddComponent<ImmuneTarget>();
            go.SetActive(true);
            spawned.Add(go);
            return target;
        }
    }
}
