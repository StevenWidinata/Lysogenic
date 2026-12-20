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
    /// Phase 20.3a: the ram's real wind-up, the freeze rule, and the body acting out what happens to it, with the real
    /// player components and immune cells in an empty room. The player looks along +Z. No input is pressed.
    /// </summary>
    public sealed class BodyMotionTests
    {
        private const float Grace = 2.6f;

        private readonly List<Object> spawned = new();
        private PlayerVisual visual;

        [SetUp]
        public void SetUp()
        {
            Genome.Restore(0, new string[0]);
            Experience.Restore(0);
            PlayerSpecies.Restore(null, 0f);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in spawned)
                if (o != null) Object.Destroy(o);
            spawned.Clear();
            Experience.Restore(0);
            PlayerSpecies.Restore(null, 0f);
        }

        // ---- The ram's wind-up ----

        [UnityTest]
        public IEnumerator TheRamPullsBackForATenthOfASecondBeforeItGoes()
        {
            ImmuneTarget player = Player(Vector3.zero);
            Neutrophil n = Agent<Neutrophil>(new Vector3(0f, 0f, 1.5f), Vector3.forward); // already in reach
            n.ConfigureFight(10, 60f);
            yield return null;
            SpikeRam ram = player.GetComponent<SpikeRam>();
            float began = Time.time;
            Assert.That(ram.TryRam(), Is.True);
            Assert.That(ram.IsWindingUp, Is.True);
            Assert.That(ram.IsRamming, Is.False);
            Assert.That(ram.IsReady, Is.False);

            float furthestBack = 0f;
            while (ram.LastHit == null && Time.time < began + 1f)
            {
                yield return null;
                if (!ram.IsWindingUp) continue;
                Assert.That(n.Health, Is.EqualTo(n.MaxHealth), "nothing lands during the wind-up");
                furthestBack = Mathf.Min(furthestBack, visual.transform.position.z - player.transform.position.z);
            }
            Assert.That(ram.LastHit, Is.EqualTo(n));
            Assert.That(ram.LastHitAt - began, Is.GreaterThanOrEqualTo(ram.WindUpTime - 0.001f).And.LessThan(ram.WindUpTime + 0.15f));
            Assert.That(furthestBack, Is.LessThan(-0.1f), "you see it pull back");
        }

        [UnityTest]
        public IEnumerator ADashOrAHitCallsTheWindUpOffWithNoCooldown()
        {
            ImmuneTarget player = Player(Vector3.zero);
            yield return new WaitForSeconds(Grace);
            SpikeRam ram = player.GetComponent<SpikeRam>();

            Assert.That(ram.TryRam(), Is.True);
            Assert.That(player.GetComponent<Dash>().TryDash(Vector3.right), Is.True, "you can still dodge out of it");
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.That(ram.IsWindingUp, Is.False);
            Assert.That(ram.IsReady, Is.True, "the ram never went, so there's nothing to wait for");
            Assert.That(ram.LastRamAt, Is.LessThan(0f));

            yield return new WaitForSeconds(1f);
            Assert.That(ram.TryRam(), Is.True);
            Assert.That(player.Strike(1, "Test", player.transform.position + Vector3.forward, 5f), Is.True);
            yield return new WaitForSeconds(0.2f);
            Assert.That(ram.LastRamAt, Is.LessThan(0f), "knocked out of it");
        }

        [UnityTest]
        public IEnumerator TheJabStillGoesOffAtOnce()
        {
            Experience.Restore(LevelMath.TotalFor(3));
            PlayerSpecies.Restore(SpeciesCatalog.ShapeShifter, 0f);
            ImmuneTarget player = Player(Vector3.zero);
            yield return null;
            SpikeRam ram = player.GetComponent<SpikeRam>();
            Assert.That(ram.TryRam(), Is.True);
            Assert.That(ram.IsWindingUp, Is.False);
            Assert.That(ram.IsRamming, Is.True);
        }

        // ---- Freezing ----

        [UnityTest]
        public IEnumerator KeepingStillNearACalmCellMakesYouAQuarterHarderToSpot()
        {
            ImmuneTarget player = Player(Vector3.zero);
            Neutrophil n = Agent<Neutrophil>(new Vector3(0f, 0f, 6f), Vector3.forward); // looking away
            yield return null;
            Assert.That(player.IsFrozen, Is.False);
            float open = player.Visibility;
            yield return new WaitForSeconds(0.6f);
            Assert.That(player.IsFrozen, Is.True);
            Assert.That(player.Visibility, Is.EqualTo(open * 0.75f).Within(1e-3f));
            Assert.That(visual.Move, Is.EqualTo(BodyMove.Freeze), "and it shows");

            player.GetComponent<SwimController>().EndBurst(Vector3.right * 5f);
            yield return null;
            yield return null;
            Assert.That(player.IsFrozen, Is.False, "moving breaks it");
            Assert.That(player.Visibility, Is.EqualTo(open).Within(1e-3f));

            player.GetComponent<SwimController>().EndBurst(Vector3.zero);
            n.TakeRam(0, player.transform.position, 0f, 5f);
            yield return new WaitForSeconds(0.6f);
            Assert.That(player.IsFrozen, Is.False, "not in the middle of a fight");
        }

        [UnityTest]
        public IEnumerator ThereIsNothingToFreezeForOnYourOwn()
        {
            ImmuneTarget player = Player(Vector3.zero);
            Agent<Neutrophil>(new Vector3(0f, 0f, 40f), Vector3.forward);
            yield return new WaitForSeconds(0.8f);
            Assert.That(player.IsFrozen, Is.False);
            Assert.That(player.Visibility, Is.EqualTo(1f));
        }

        // ---- The body ----

        [UnityTest]
        public IEnumerator AHitSendsYouTumblingAndYouEndUpTheRightWayUp()
        {
            ImmuneTarget player = Player(Vector3.zero);
            yield return new WaitForSeconds(Grace);
            Assert.That(player.Strike(1, "Test", new Vector3(0f, 0f, 2f), 7f), Is.True);
            Assert.That(player.LastKnock.z, Is.LessThan(-0.9f));
            float lowest = 1f;
            float until = Time.time + 0.5f;
            while (Time.time < until)
            {
                yield return null;
                lowest = Mathf.Min(lowest, Vector3.Dot(visual.transform.up, Vector3.up));
            }
            Assert.That(lowest, Is.LessThan(-0.5f), "head over heels");
            yield return new WaitForSeconds(1f);
            Assert.That(visual.Move, Is.EqualTo(BodyMove.None));
            Assert.That(Vector3.Dot(visual.transform.up, Vector3.up), Is.GreaterThan(0.95f));
            Assert.That(visual.transform.localScale.x, Is.EqualTo(1f).Within(0.08f), "back in shape");
            Assert.That(Vector3.Distance(visual.transform.position, player.transform.position), Is.LessThan(0.02f));
        }

        [UnityTest]
        public IEnumerator ATightGapSqueezesTheBodyThinAndItPopsBack()
        {
            ImmuneTarget player = Player(new Vector3(0f, 0f, -20f));
            yield return new WaitForSeconds(0.3f);
            Assert.That(visual.Tightness, Is.EqualTo(0f), "open water");
            foreach (float x in new[] { -1.15f, 1.15f })
            {
                GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.transform.position = new Vector3(x, 0f, 0f);
                wall.transform.localScale = new Vector3(1f, 6f, 6f); // 1.3 m between them
                spawned.Add(wall);
            }
            player.GetComponent<SwimController>().Teleport(Vector3.zero);
            yield return new WaitForSeconds(0.5f);
            Assert.That(visual.Tightness, Is.GreaterThan(0.8f));
            Vector3 s = visual.transform.localScale;
            Assert.That(s.z, Is.GreaterThan(1.2f), "long");
            Assert.That(s.x, Is.LessThan(0.93f), "and thin");

            player.GetComponent<SwimController>().Teleport(new Vector3(0f, 0f, -20f));
            float shortest = 1f, until = Time.time + 0.8f;
            while (Time.time < until) { yield return null; shortest = Mathf.Min(shortest, visual.Squeezed); }
            Assert.That(shortest, Is.LessThan(-0.02f), "it springs back past its own shape");
            yield return new WaitForSeconds(0.6f);
            Assert.That(visual.transform.localScale.z, Is.EqualTo(1f).Within(0.05f));
        }

        [UnityTest]
        public IEnumerator BeingSwallowedShowsOverEverythingElse()
        {
            ImmuneTarget player = Player(Vector3.zero);
            Macrophage m = Agent<Macrophage>(new Vector3(0f, 0f, 30f), Vector3.forward);
            yield return new WaitForSeconds(Grace);
            Assert.That(player.GetComponent<Dash>().TryDash(Vector3.right), Is.True);
            yield return null;
            yield return null;
            Assert.That(visual.Move, Is.EqualTo(BodyMove.Dash));
            yield return new WaitForSeconds(0.5f);
            Assert.That(player.Swallow(m), Is.True);
            yield return null;
            yield return null;
            Assert.That(visual.Move, Is.EqualTo(BodyMove.Swallowed));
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
            var swim = go.AddComponent<SwimController>();
            swim.Configure(swimSettings, go.transform);
            var crawl = go.AddComponent<CrawlController>();
            crawl.Configure(crawlSettings, go.transform);
            go.AddComponent<SwarmController>();
            go.AddComponent<DockingController>();
            go.AddComponent<ShellPlates>();
            var target = go.AddComponent<ImmuneTarget>();
            go.AddComponent<SoftLock>().Configure(go.transform);
            go.AddComponent<SpikeRam>().Configure(go.transform);
            go.AddComponent<Dash>().Configure(go.transform);
            var look = new GameObject("Visual");
            look.transform.SetParent(go.transform, false);
            visual = look.AddComponent<PlayerVisual>();
            visual.Configure(swim, crawl, new Transform[0]);
            go.SetActive(true);
            spawned.Add(go);
            return target;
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
    }
}
