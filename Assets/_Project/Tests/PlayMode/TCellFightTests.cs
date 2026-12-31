using System;
using System.Collections;
using System.Collections.Generic;
using Lysogenic.Combat;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Movement;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Lysogenic.Tests
{
    /// <summary>The T cell's precise strike, its weak spot and who it fights, in a hand-built room. No input is pressed.</summary>
    public sealed class TCellFightTests
    {
        private const float Grace = 2.6f; // just past the 2.5 s you can't be caught after arriving

        private readonly List<Object> spawned = new();
        private Zone zone;
        private BodyClock clock;

        [SetUp]
        public void SetUp()
        {
            var z = new GameObject("Test Zone");
            spawned.Add(z);
            var spawn = new GameObject("Test Spawn").transform;
            spawn.position = new Vector3(0f, 0f, -25f);
            spawned.Add(spawn.gameObject);
            zone = z.AddComponent<Zone>();
            zone.Configure("Test room", new Vector3(80f, 40f, 80f), spawn);
            var c = new GameObject("Test Clock");
            spawned.Add(c);
            clock = c.AddComponent<BodyClock>();
            clock.Configure(600f, daysForAStep: 1f); // fever on day 3, antibodies 5, T cells 7
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in spawned)
                if (o != null) Object.Destroy(o);
            spawned.Clear();
        }

        [UnityTest]
        public IEnumerator WearingAFreshSpikeItIgnoresYou()
        {
            ImmuneTarget player = Player(new Vector3(0f, 0f, 4f));
            yield return new WaitForSeconds(Grace);
            TCell t = Agent(Vector3.zero, Vector3.forward);
            yield return new WaitForSeconds(0.3f);
            Assert.That(t.SeesPlayer, Is.True, "it can see you");
            yield return new WaitForSeconds(2.7f);
            Assert.That(t.Hostile, Is.False);
            Assert.That(t.Awareness, Is.EqualTo(0f), "but doesn't care");
            Assert.That(t.State, Is.Not.EqualTo(ImmuneAgent.Mode.Chase));
            Assert.That(t.IsWarning, Is.False);

            player.GetComponent<SwimController>().Teleport(t.transform.position + Vector3.forward); // bump into it
            yield return new WaitForSeconds(0.5f);
            Assert.That(player.Plates.Current, Is.EqualTo(player.Plates.Max), "even bumping into it is harmless");
        }

        [UnityTest]
        public IEnumerator ALearnedSpikeGetsAimedAtThenJabbedForTwoPlates()
        {
            clock.Memory.Expose(ReceptorShape.Wedge, 0.6f);
            ImmuneTarget player = Player(new Vector3(0f, 0f, 5f));
            yield return new WaitForSeconds(Grace);
            TCell t = Agent(Vector3.zero, Vector3.forward);

            yield return WaitFor(() => t.IsWarning, 5f, "it notices you and aims");
            Assert.That(t.Hostile, Is.True);
            Assert.That(t.AimLocked, Is.False, "the line follows you at first");
            yield return WaitFor(() => t.AimLocked, 2f, "then the line is set");
            yield return WaitFor(() => t.IsStriking, 2f, "then it jabs");
            yield return WaitFor(() => player.LastStruckAt > 0f, 1f, "the jab hit you");
            Assert.That(player.Plates.Current, Is.EqualTo(player.Plates.Max - 2), "a jab costs two plates");
            yield return WaitFor(() => t.IsRecovering, 1f, "then it recovers");
            Assert.That(t.WeakSpotOpen, Is.True, "with its weak spot open");
        }

        [UnityTest]
        public IEnumerator SteppingAsideOnceTheLineIsSetDodgesTheJab()
        {
            clock.Memory.Expose(ReceptorShape.Wedge, 0.6f);
            ImmuneTarget player = Player(new Vector3(0f, 0f, 5f));
            yield return new WaitForSeconds(Grace);
            TCell t = Agent(Vector3.zero, Vector3.forward);

            yield return WaitFor(() => t.AimLocked, 6f, "the line is set");
            player.GetComponent<SwimController>().Teleport(player.transform.position + Vector3.right * 4f);
            yield return WaitFor(() => t.IsRecovering, 2f, "it jabbed and recovers");
            Assert.That(player.LastStruckAt, Is.LessThan(0f), "it missed");
            Assert.That(player.Plates.Current, Is.EqualTo(player.Plates.Max));
        }

        [UnityTest]
        public IEnumerator AJabAboutToLandMakesADashAPerfectDodge()
        {
            clock.Memory.Expose(ReceptorShape.Wedge, 0.6f);
            ImmuneTarget player = Player(new Vector3(0f, 0f, 5f));
            yield return new WaitForSeconds(Grace);
            TCell t = Agent(Vector3.zero, Vector3.forward);

            yield return WaitFor(() => t.IsWarning, 5f, "it aims");
            Assert.That(t.ThreatensPerfectDodge(player.transform.position), Is.False, "too early");
            yield return WaitFor(() => t.IsWarning && !t.IsFeinting && t.ModeTime >= t.AimTime - 0.2f, 3f, "the end of the aiming, after the feint");
            Assert.That(t.ThreatensPerfectDodge(player.transform.position), Is.True);
            Assert.That(t.ThreatensPerfectDodge(player.transform.position + Vector3.right * 6f), Is.False, "not if you're off the line");
        }

        [UnityTest]
        public IEnumerator ItsWeakSpotIsOpenWhileItChecksACellAndARamSavesTheCell()
        {
            clock.Memory.Expose(ReceptorShape.Wedge, 0.6f);
            ImmuneTarget player = Player(new Vector3(0f, 0f, 30f));
            player.Docker.SetSpike(ReceptorShape.Block); // a fresh spike: it ignores you
            HostCell cell = Cell(new Vector3(0f, 0f, 6f));
            cell.InfectBySwarm(ReceptorShape.Wedge); // but this cell was opened by a learned one
            TCell t = Agent(Vector3.zero, Vector3.forward);

            yield return WaitFor(() => t.State == ImmuneAgent.Mode.Inspect, 8f, "it goes to check the cell");
            yield return new WaitForSeconds(1f);
            Assert.That(t.InspectProgress, Is.GreaterThan(0.2f));
            Assert.That(t.WeakSpotOpen, Is.True, "open while it checks");
            Assert.That(t.Hostile, Is.False, "and it still doesn't care about you");

            int before = t.Health;
            t.TakeRam(1, t.transform.position + Vector3.back * 1.5f, 3f, 0.5f);
            Assert.That(t.Health, Is.EqualTo(before - 2), "the weak spot doubles the damage");
            Assert.That(t.SavedCellAt, Is.GreaterThan(0f), "the check stopped");
            Assert.That(t.InspectProgress, Is.EqualTo(0f));
            Assert.That(t.Hostile, Is.True, "you hit it: now it fights you, whatever spike you wear");

            yield return new WaitForSeconds(3f);
            Assert.That(cell.State, Is.Not.EqualTo(HostCell.CellState.Cleared), "saved, past when it would have gone");
        }

        [UnityTest]
        public IEnumerator SwappingToAFreshSpikeMidChaseMakesItLoseInterest()
        {
            clock.Memory.Expose(ReceptorShape.Wedge, 0.6f);
            ImmuneTarget player = Player(new Vector3(0f, 0f, 12f));
            yield return new WaitForSeconds(Grace);
            TCell t = Agent(Vector3.zero, Vector3.forward);
            t.ConfigureStrike(2f, 1f, 7f, 1f); // keep it chasing, not striking
            yield return WaitFor(() => t.State == ImmuneAgent.Mode.Chase, 5f, "it comes for you");

            player.Docker.SetSpike(ReceptorShape.Block);
            yield return null;
            yield return null;
            Assert.That(t.State, Is.Not.EqualTo(ImmuneAgent.Mode.Chase), "a spike it doesn't know");
            Assert.That(t.Awareness, Is.EqualTo(0f));
        }

        private static IEnumerator WaitFor(Func<bool> done, float seconds, string what)
        {
            float t = 0f;
            while (!done() && t < seconds) { t += Time.deltaTime; yield return null; }
            Assert.That(done(), Is.True, what);
        }

        private HostCell Cell(Vector3 position)
        {
            var type = ScriptableObject.CreateInstance<CellType>();
            spawned.Add(type);
            type.displayName = "Test cell";
            type.receptor = ReceptorShape.Wedge;
            type.entry = new EncyclopediaEntry { id = "test-cell", title = "Test cell" };
            var go = new GameObject("Test Cell");
            go.transform.SetParent(zone.transform, false);
            go.transform.SetPositionAndRotation(position, Quaternion.LookRotation(Vector3.back));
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

        private TCell Agent(Vector3 position, Vector3 facing)
        {
            var go = new GameObject("T Cell");
            go.SetActive(false);
            go.AddComponent<Rigidbody>().isKinematic = true;
            go.AddComponent<SphereCollider>().radius = 0.75f;
            TCell t = go.AddComponent<TCell>();
            t.ConfigureBase("Killer T cell", null, 0.75f);
            t.Place(position, facing);
            go.SetActive(true);
            spawned.Add(go);
            return t;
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
