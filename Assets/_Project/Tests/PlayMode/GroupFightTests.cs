using System.Collections;
using System.Collections.Generic;
using Lysogenic.Combat;
using Lysogenic.Core;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Movement;
using Lysogenic.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>
    /// Phase 33.3, group fights: immune cells take turns, wait round your sides, a macrophage braces in your way, and an
    /// infected cell close by can be burst in the middle of a run. Real components in an empty room; no input device.
    /// </summary>
    public sealed class GroupFightTests
    {
        private const float Grace = 2.6f;

        private readonly List<Object> spawned = new();
        private readonly List<ComboMove> landed = new();
        private ImmuneDifficulty was;
        private GameObject zone;

        [SetUp]
        public void SetUp()
        {
            was = GameSettings.Difficulty;
            GameSettings.PlayAt(ImmuneDifficulty.Normal);
            zone = new GameObject("Test Zone");
            spawned.Add(zone);
            Transform spawn = new GameObject("Test Spawn").transform;
            spawn.position = new Vector3(0f, 0f, -35f);
            spawned.Add(spawn.gameObject);
            zone.AddComponent<Zone>().Configure("Test room", new Vector3(120f, 60f, 120f), spawn);
        }

        [TearDown]
        public void TearDown()
        {
            GameSettings.PlayAt(was);
            SlowMotion.End();
            PlayerSpecies.Restore(SpeciesCatalog.Virus, 0f);
            Experience.Restore(0);
            foreach (Object o in spawned)
                if (o != null) Object.Destroy(o);
            spawned.Clear();
            landed.Clear();
        }

        /// <summary>A macrophage and two neutrophils, all looking at you. Nothing can hurt you, so the fight just goes on.</summary>
        private ImmuneAgent[] Group(ImmuneTarget you)
        {
            you.SafeFor(200f);
            ImmuneAgent[] group = { Agent<Macrophage>(new Vector3(0f, 0f, 5f)), Agent<Neutrophil>(new Vector3(4f, 0f, 5f)), Agent<Neutrophil>(new Vector3(-4f, 0f, 5f)) };
            foreach (ImmuneAgent a in group) a.Place(a.transform.position, you.transform.position - a.transform.position);
            return group;
        }

        [UnityTest]
        public IEnumerator TheyTakeTurnsAndEveryoneGetsOne()
        {
            ImmuneTarget you = Player().GetComponent<ImmuneTarget>();
            ImmuneAgent[] group = Group(you);
            var went = new HashSet<ImmuneAgent>();
            int most = 0;
            for (float t = 0f; t < 30f && (went.Count < 3 || t < 12f); t += Time.deltaTime)
            {
                int now = 0;
                foreach (ImmuneAgent a in group) if (a.IsWarning || a.IsStriking) { now++; went.Add(a); }
                most = Mathf.Max(most, now);
                yield return null;
            }
            Assert.That(most, Is.EqualTo(1), "one at a time");
            Assert.That(went.Count, Is.EqualTo(3), "nobody is left out");
        }

        [UnityTest]
        public IEnumerator OnFierceTwoComeAtOnce()
        {
            GameSettings.PlayAt(ImmuneDifficulty.Fierce);
            ImmuneTarget you = Player().GetComponent<ImmuneTarget>();
            ImmuneAgent[] group = Group(you);
            int most = 0;
            for (float t = 0f; t < 20f; t += Time.deltaTime)
            {
                int now = 0;
                foreach (ImmuneAgent a in group) if (a.IsWarning || a.IsStriking) now++;
                most = Mathf.Max(most, now);
                yield return null;
            }
            Assert.That(most, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator AMacrophageWaitingItsTurnBracesAndCantBeDazed()
        {
            ImmuneTarget you = Player().GetComponent<ImmuneTarget>();
            ImmuneAgent[] group = Group(you);
            var m = (Macrophage)group[0];
            yield return WaitFor(() => m.IsGuarding, 20f, "it braces while another attacks");
            int before = m.Health;
            m.TakeRam(1, you.transform.position, 9f, 2f);
            Assert.That(m.Health, Is.EqualTo(before - 1), "it still hurts");
            Assert.That(m.IsStunned, Is.False, "but it doesn't stagger");
        }

        [UnityTest]
        public IEnumerator ADazedOneGivesUpItsTurn()
        {
            ImmuneTarget you = Player().GetComponent<ImmuneTarget>();
            you.SafeFor(200f);
            Neutrophil a = Agent<Neutrophil>(new Vector3(2.5f, 0f, 5f)), b = Agent<Neutrophil>(new Vector3(-2.5f, 0f, 5f));
            foreach (Neutrophil n in new[] { a, b }) n.Place(n.transform.position, you.transform.position - n.transform.position);
            yield return WaitFor(() => a.IsWarning || b.IsWarning, 10f, "one starts");
            Neutrophil first = a.IsWarning ? a : b, other = first == a ? b : a;
            first.TakeRam(1, you.transform.position, 0f, 8f);
            yield return WaitFor(() => other.IsWarning, 6f, "the other takes over");
            Assert.That(first.IsStunned, Is.True, "while the first is still dizzy");
        }

        [UnityTest]
        public IEnumerator AnInfectedCellNearbyCanBeBurstInTheMiddleOfARun()
        {
            SpikeRam ram = Player();
            HostCell cell = Cell(new Vector3(5f, 0f, 3f));
            yield return null;
            Assert.That(cell.InfectBySwarm(), Is.True);
            Neutrophil n = Agent<Neutrophil>(new Vector3(0f, 0f, 3.5f));
            yield return null;
            Assert.That(ram.BurstReady, Is.Null, "not without a run of hits");
            Assert.That(ram.BurstCell(), Is.False);
            yield return ClickUntil(ram, ComboMath.CellBurstFrom);
            Assert.That(ram.BurstReady, Is.EqualTo(cell));
            int before = n.Health;
            Assert.That(ram.BurstCell(), Is.True);
            Assert.That(cell.State, Is.EqualTo(HostCell.CellState.Burst));
            Assert.That(before - n.Health, Is.GreaterThanOrEqualTo(5), "it hits hard");
            Assert.That(n.IsStunned, Is.True);
            Assert.That(ram.LastFinisher, Is.EqualTo(ComboMove.CellBurst));
            Assert.That(ram.Hits, Is.EqualTo(ComboMath.CellBurstFrom + 1), "and the run goes on");
            Assert.That(ram.BurstReady, Is.Null, "that one is spent");
        }

        private static IEnumerator WaitFor(System.Func<bool> done, float seconds, string what)
        {
            for (float t = 0f; !done() && t < seconds; t += Time.deltaTime) yield return null;
            Assert.That(done(), Is.True, what);
        }

        private IEnumerator ClickUntil(SpikeRam ram, int hits)
        {
            for (float until = Time.time + 6f; landed.Count < hits && Time.time < until;)
            {
                if (ram.IsReady) { ram.Press(); ram.LetGo(); }
                yield return null;
            }
            Assert.That(landed.Count, Is.EqualTo(hits), string.Join(", ", landed));
        }

        private IEnumerator WaitForLanded(SpikeRam ram, int hits)
        {
            for (float until = Time.time + 2.5f; landed.Count < hits && Time.time < until;) yield return null;
            Assert.That(landed.Count, Is.EqualTo(hits), string.Join(", ", landed));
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

        private SpikeRam Player()
        {
            var go = new GameObject("Test Player");
            go.AddComponent<Rigidbody>();
            go.AddComponent<SphereCollider>().radius = 0.45f;
            var swim = ScriptableObject.CreateInstance<SwimSettings>();
            var crawl = ScriptableObject.CreateInstance<CrawlSettings>();
            spawned.Add(swim);
            spawned.Add(crawl);
            go.SetActive(false);
            go.AddComponent<SwimController>().Configure(swim, go.transform);
            go.AddComponent<CrawlController>().Configure(crawl, go.transform);
            go.AddComponent<SwarmController>();
            go.AddComponent<DockingController>();
            go.AddComponent<ShellPlates>();
            go.AddComponent<ImmuneTarget>();
            go.AddComponent<SoftLock>().Configure(go.transform);
            var ram = go.AddComponent<SpikeRam>();
            ram.Configure(go.transform);
            go.AddComponent<Dash>().Configure(go.transform);
            go.SetActive(true);
            spawned.Add(go);
            ram.Landed += (a, s, n) => landed.Add(ram.Move);
            return ram;
        }

        private T Agent<T>(Vector3 position) where T : ImmuneAgent
        {
            var go = new GameObject(typeof(T).Name);
            go.SetActive(false);
            go.AddComponent<Rigidbody>().isKinematic = true;
            go.AddComponent<SphereCollider>().radius = 0.7f;
            T a = go.AddComponent<T>();
            a.ConfigureBase(typeof(T).Name, null, 0.7f);
            a.ConfigureFight(40, 60f);
            a.Place(position, Vector3.forward);
            go.SetActive(true);
            spawned.Add(go);
            return a;
        }
    }
}
