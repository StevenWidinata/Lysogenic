using System.Collections;
using System.Collections.Generic;
using Lysogenic.Combat;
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
    /// Phase 33.1, your combos, with the real player components and immune cells in an empty room. The button is
    /// pressed and let go through <see cref="SpikeRam.Press"/> and <see cref="SpikeRam.LetGo"/>, as the input does.
    /// </summary>
    public sealed class ComboFlowTests
    {
        private readonly List<Object> spawned = new();
        private readonly List<ComboMove> landed = new();

        [TearDown]
        public void TearDown()
        {
            SlowMotion.End();
            PlayerSpecies.Restore(SpeciesCatalog.Virus, 0f);
            Experience.Restore(0);
            foreach (Object o in spawned)
                if (o != null) Object.Destroy(o);
            spawned.Clear();
            landed.Clear();
        }

        [UnityTest]
        public IEnumerator FourQuickClicksLandAChainAndCountUp()
        {
            SpikeRam ram = Player();
            Neutrophil n = Agent<Neutrophil>(new Vector3(0f, 0f, 3.5f));
            yield return null;
            float from = Time.time;
            yield return ClickUntil(ram, 4);
            Assert.That(landed, Is.EqualTo(new[] { ComboMove.Hit, ComboMove.Hit, ComboMove.Hit, ComboMove.Flurry }));
            Assert.That(Time.time - from, Is.LessThan(4f), "it flows");
            Assert.That(ram.Hits, Is.EqualTo(4));
            Assert.That(ram.Step, Is.EqualTo(0), "the flurry closed it");
            Assert.That(ram.IsReady, Is.False, "the cell's turn");
            Assert.That(n.Health, Is.EqualTo(n.MaxHealth - 2 - 2 - 2 - 4));
            Assert.That(PlayerSpecies.Charge, Is.GreaterThan(0.04f), "hits fill the ultimate");
        }

        [UnityTest]
        public IEnumerator ATapGoesAsQuicklyAsBeforeAndAHoldIsHeavy()
        {
            SpikeRam ram = Player();
            Neutrophil n = Agent<Neutrophil>(new Vector3(0f, 0f, 3f));
            yield return null;
            ram.Press();
            Assert.That(ram.IsWindingUp, Is.True, "it pulls back at once");
            float pressed = Time.time;
            yield return null;
            ram.LetGo();
            yield return WaitForLanded(ram, 1);
            Assert.That(ram.LastRamAt - pressed, Is.LessThan(ram.WindUpTime + 0.06f));
            Assert.That(landed[0], Is.EqualTo(ComboMove.Hit));

            yield return new WaitForSeconds(3f); // the chain and the run are over
            Assert.That(ram.Hits, Is.EqualTo(0));
            n.ReturnToPatrol(); // it may have lunged meanwhile, and be stalled with its weak spot open
            n.Place(ram.transform.position + Vector3.forward * 3f, Vector3.forward);
            int before = n.Health;
            ram.Press();
            yield return WaitForLanded(ram, 2);
            ram.LetGo();
            Assert.That(landed[1], Is.EqualTo(ComboMove.Heavy));
            Assert.That(n.LastHitWeakSpot, Is.False);
            Assert.That(before - n.Health, Is.EqualTo(4));
        }

        [UnityTest]
        public IEnumerator ClickThenHoldIsAnUppercutThatSendsItUp()
        {
            SpikeRam ram = Player();
            Neutrophil n = Agent<Neutrophil>(new Vector3(0f, 0f, 3.5f));
            yield return null;
            yield return ClickUntil(ram, 1);
            ram.Press();
            yield return WaitForLanded(ram, 2);
            ram.LetGo();
            Assert.That(landed[1], Is.EqualTo(ComboMove.Uppercut));
            float y = n.transform.position.y;
            yield return new WaitForSeconds(0.4f);
            Assert.That(n.transform.position.y, Is.GreaterThan(y + 0.6f), "up it goes");
            Assert.That(n.IsStunned, Is.True);
        }

        [UnityTest]
        public IEnumerator ClickClickHoldSkewersEverythingInLine()
        {
            SpikeRam ram = Player();
            Neutrophil first = Agent<Neutrophil>(new Vector3(0f, 0f, 3.5f));
            yield return null;
            yield return ClickUntil(ram, 2);
            Vector3 way = (first.transform.position - ram.transform.position).normalized;
            Neutrophil behind = Agent<Neutrophil>(first.transform.position + way * 2.5f);
            Neutrophil aside = Agent<Neutrophil>(first.transform.position + Vector3.Cross(way, Vector3.up).normalized * 6f);
            ram.Press();
            yield return WaitForLanded(ram, 3);
            ram.LetGo();
            Assert.That(landed[2], Is.EqualTo(ComboMove.Skewer));
            Assert.That(behind.Health, Is.LessThan(behind.MaxHealth), "straight through");
            Assert.That(aside.Health, Is.EqualTo(aside.MaxHealth));
        }

        [UnityTest]
        public IEnumerator ADashThenAClickIsADashStrikeAndAJumpADive()
        {
            SpikeRam ram = Player();
            Neutrophil n = Agent<Neutrophil>(new Vector3(0f, 0f, 6f));
            yield return null;
            Assert.That(ram.GetComponent<Dash>().TryDash(Vector3.right), Is.True);
            ram.Press(); // still dashing: remembered
            ram.LetGo();
            yield return WaitForLanded(ram, 1);
            Assert.That(landed[0], Is.EqualTo(ComboMove.DashStrike));
            Assert.That(ram.Step, Is.EqualTo(1), "the chain goes on");

            yield return new WaitForSeconds(0.6f); // the dash is forgotten
            ram.Jumped();
            ram.Press();
            ram.LetGo();
            yield return WaitForLanded(ram, 2);
            Assert.That(landed[1], Is.EqualTo(ComboMove.Dive));
            Assert.That(n.Health, Is.LessThan(n.MaxHealth));
        }

        [UnityTest]
        public IEnumerator GettingHitEndsTheRun()
        {
            SpikeRam ram = Player();
            Agent<Neutrophil>(new Vector3(0f, 0f, 3.5f));
            yield return null;
            yield return ClickUntil(ram, 2);
            Assert.That(ram.Hits, Is.EqualTo(2));
            var you = ram.GetComponent<ImmuneTarget>();
            for (float until = Time.time + 4f; !you.CanBeCaught && Time.time < until && ram.Hits > 0;) yield return null;
            // Whether the run is still going or not, a hit always leaves nothing of it.
            you.Strike(1, "Test", you.transform.position + Vector3.forward, 3f);
            yield return null;
            yield return null;
            Assert.That(ram.Hits, Is.EqualTo(0));
            Assert.That(ram.Step, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator TheShapeShifterAndTheBacteriumChainToo()
        {
            foreach (string id in new[] { SpeciesCatalog.ShapeShifter, SpeciesCatalog.Bacterium })
            {
                Experience.Restore(LevelMath.TotalFor(5));
                SpikeRam ram = Player();
                PlayerSpecies.Restore(id, 0f);
                Neutrophil n = Agent<Neutrophil>(new Vector3(0f, 0f, 2.2f));
                yield return null;
                landed.Clear();
                for (float until = Time.time + 6f; landed.Count < 4 && Time.time < until;)
                {
                    // The lash has no lunge: keep the cell where it can reach.
                    if (id == SpeciesCatalog.Bacterium) n.Place(ram.transform.position + Vector3.forward * 2.2f, Vector3.forward);
                    if (ram.IsReady) { ram.Press(); ram.LetGo(); }
                    yield return null;
                }
                Assert.That(landed, Is.EqualTo(new[] { ComboMove.Hit, ComboMove.Hit, ComboMove.Hit, ComboMove.Flurry }), id);
                Object.Destroy(ram.gameObject);
                Object.Destroy(n.gameObject);
                yield return null;
            }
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
