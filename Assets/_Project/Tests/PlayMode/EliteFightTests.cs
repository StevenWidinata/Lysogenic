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
    /// <summary>Phase 33.4, elite immune cells: what gets through to them, what they pay, and that the next one is ordinary. An empty room; no input device.</summary>
    public sealed class EliteFightTests
    {
        private readonly List<Object> spawned = new();
        private readonly List<ComboMove> landed = new();
        private ImmuneDifficulty was;

        [SetUp]
        public void SetUp()
        {
            was = GameSettings.Difficulty;
            GameSettings.PlayAt(ImmuneDifficulty.Normal);
            var zone = new GameObject("Test Zone");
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

        [UnityTest]
        public IEnumerator AnOrdinaryHitHurtsItButDoesNotStopItsAttack()
        {
            ImmuneTarget you = Player().GetComponent<ImmuneTarget>();
            you.SafeFor(100f);
            Neutrophil n = Agent<Neutrophil>(new Vector3(0f, 0f, 6f));
            n.Place(n.transform.position, Vector3.back);
            n.MakeElite(true);
            yield return Until(() => n.IsWarning, "it warns", 8f);
            int before = n.Health;
            n.TakeRam(2, you.transform.position, 3f, 0.8f, heavy: false);
            Assert.That(n.Health, Is.EqualTo(before - 2), "it hurts");
            Assert.That(n.IsStunned, Is.False, "but doesn't daze it");
            yield return null;
            Assert.That(n.IsWarning || n.IsStriking, Is.True, "and it carries on");
            n.TakeRam(2, you.transform.position, 7f, 1.4f, heavy: true);
            Assert.That(n.IsStunned, Is.True, "a finisher stops it");
        }

        [UnityTest]
        public IEnumerator AfterItsChainAnythingGetsThrough()
        {
            ImmuneTarget you = Player().GetComponent<ImmuneTarget>();
            you.SafeFor(100f);
            Neutrophil n = Agent<Neutrophil>(new Vector3(0f, 0f, 6f));
            n.Place(n.transform.position, Vector3.back);
            n.MakeElite(true);
            int most = 0;
            for (float t = 0f; !n.IsStalled && t < 15f; t += Time.deltaTime) { most = Mathf.Max(most, n.Slash); yield return null; }
            Assert.That(n.IsStalled, Is.True, "it tires in the end");
            Assert.That(most, Is.InRange(1, ChainMath.Slashes + EliteMath.ExtraSlashes));
            n.TakeRam(1, you.transform.position, 3f, 0.8f, heavy: false);
            Assert.That(n.LastHitWeakSpot, Is.True);
            Assert.That(n.IsStunned, Is.True);
        }

        [UnityTest]
        public IEnumerator ItPaysMoreAndTheNextOneIsOrdinary()
        {
            Player();
            Macrophage m = Agent<Macrophage>(new Vector3(0f, 0f, 30f));
            m.ConfigureFight(12, 0.2f);
            float ordinary = m.BodyRadius;
            Assert.That(m.Worth, Is.EqualTo(25));
            m.MakeElite(true);
            Assert.That(m.MaxHealth, Is.EqualTo(18));
            Assert.That(m.Health, Is.EqualTo(18));
            Assert.That(m.Worth, Is.EqualTo(75));
            Assert.That(m.ScanName, Is.EqualTo("Activated macrophage"));
            Assert.That(m.BodyRadius, Is.EqualTo(ordinary * EliteMath.Size).Within(1e-3f));
            yield return null;
            m.Pop();
            yield return Until(() => !m.IsPopped, "a new one swims in", 3f);
            Assert.That(m.IsElite, Is.False);
            Assert.That(m.MaxHealth, Is.EqualTo(12));
            Assert.That(m.Health, Is.EqualTo(12));
            Assert.That(m.BodyRadius, Is.EqualTo(ordinary).Within(1e-3f));
            Assert.That(m.transform.localScale.x, Is.EqualTo(1f).Within(1e-3f));
        }

        [UnityTest]
        public IEnumerator ACopyOfAPoppedEliteIsFreshAndOrdinary()
        {
            Player();
            Neutrophil n = Agent<Neutrophil>(new Vector3(0f, 0f, 30f));
            n.MakeElite(true);
            yield return null;
            n.Pop();
            Neutrophil copy = Arrivals.Copy(n, new Vector3(20f, 0f, 20f), Vector3.zero, "Copy");
            spawned.Add(copy.gameObject);
            yield return null;
            Assert.That(copy.IsElite, Is.False);
            Assert.That(copy.CanBeHit, Is.True);
            Assert.That(copy.Health, Is.EqualTo(copy.MaxHealth));
            Assert.That(copy.transform.localScale.x, Is.EqualTo(1f).Within(1e-3f));
            Assert.That(copy.GetComponent<Collider>().enabled, Is.True);
        }

        private static IEnumerator Until(System.Func<bool> done, string what, float limit)
        {
            for (float t = 0f; !done() && t < limit; t += Time.deltaTime) yield return null;
            Assert.That(done(), Is.True, what);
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
