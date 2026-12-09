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
    /// <summary>Exp bits from popped immune cells, and what a level does, with the real player components. No input is pressed.</summary>
    public sealed class ExpFlowTests
    {
        private readonly List<Object> spawned = new();
        private readonly List<int> rewards = new();

        [SetUp]
        public void SetUp()
        {
            Experience.Restore(0);
            rewards.Clear();
            ExpDrops.Rewarded += OnRewarded;
            var z = new GameObject("Test Zone");
            spawned.Add(z);
            z.AddComponent<Zone>().Configure("Test room", new Vector3(80f, 40f, 80f), null);
        }

        [TearDown]
        public void TearDown()
        {
            ExpDrops.Rewarded -= OnRewarded;
            foreach (Object o in spawned)
                if (o != null) Object.Destroy(o);
            spawned.Clear();
            Experience.Restore(0);
        }

        private void OnRewarded(ImmuneAgent a, int exp) => rewards.Add(exp);

        [UnityTest]
        public IEnumerator APoppedNeutrophilLeavesBitsThatDriftToYouWhenYouSwimClose()
        {
            ImmuneTarget player = Player(new Vector3(0f, 0f, 25f));
            ExpDrops drops = player.GetComponent<ExpDrops>();
            Neutrophil n = Agent<Neutrophil>(Vector3.zero);
            yield return null;
            n.Pop();
            Assert.That(rewards, Is.EqualTo(new[] { 10 }));
            Assert.That(drops.Count, Is.EqualTo(2), "10 exp bursts into two bits");

            yield return new WaitForSeconds(1f);
            Assert.That(drops.Count, Is.EqualTo(2), "too far away: they wait for you");
            Assert.That(Experience.Exp, Is.EqualTo(0));

            player.GetComponent<SwimController>().Teleport(new Vector3(0f, 0f, 5f));
            float t = 0f;
            while (drops.Count > 0 && t < 3f) { t += Time.deltaTime; yield return null; }
            Assert.That(drops.Count, Is.EqualTo(0), "they drifted to you");
            Assert.That(Experience.Exp, Is.EqualTo(10));
        }

        [UnityTest]
        public IEnumerator TheCellAtAPostPaysFullThenHalfThenNothing()
        {
            Player(new Vector3(0f, 0f, 25f));
            Macrophage m = Agent<Macrophage>(Vector3.zero);
            yield return null;
            m.Pop();
            m.Return();
            m.Pop();
            m.Return();
            m.Pop();
            Assert.That(rewards, Is.EqualTo(new[] { 25, 12, 0 }));
            Assert.That(m.TimesPopped, Is.EqualTo(3));
        }

        [UnityTest]
        public IEnumerator LevelThreeAddsAWholePlateAndMakesYouFaster()
        {
            ImmuneTarget player = Player(new Vector3(0f, 0f, 25f));
            yield return new WaitForSeconds(2.6f);
            ShellPlates plates = player.Plates;
            Assert.That(plates.Max, Is.EqualTo(5));
            plates.TakeHit(2, "test");
            Assert.That(plates.Current, Is.EqualTo(3));

            Experience.Gain(LevelMath.TotalFor(3), "test");
            Assert.That(Experience.Level, Is.EqualTo(3));
            Assert.That(plates.Max, Is.EqualTo(6), "a sixth plate");
            Assert.That(plates.Current, Is.EqualTo(4), "and it arrives whole; the cracked ones stay cracked");
            Assert.That(Experience.SpeedFactor, Is.GreaterThan(1f));

            plates.RefillAll();
            Assert.That(plates.Current, Is.EqualTo(6));
            Experience.Restore(0); // a save from before
            Assert.That(plates.Max, Is.EqualTo(5));
            Assert.That(plates.Current, Is.EqualTo(5));
        }

        [UnityTest]
        public IEnumerator AHigherLevelRamShovesHarder()
        {
            ImmuneTarget player = Player(Vector3.zero);
            yield return new WaitForSeconds(0.1f);
            Neutrophil low = Agent<Neutrophil>(new Vector3(0f, 0f, 1.6f));
            yield return null;
            SpikeRam ram = player.GetComponent<SpikeRam>();
            Assert.That(ram.TryRam(), Is.True);
            yield return new WaitForSeconds(0.3f);
            Assert.That(low.Health, Is.EqualTo(1), "a Wedge does 2 at level 1");

            Experience.Gain(LevelMath.TotalFor(5), "test");
            yield return new WaitForSeconds(ram.Cooldown + 0.5f);
            low.Return(); // full health again, at its post
            yield return null;
            player.GetComponent<SwimController>().Teleport(Vector3.zero);
            yield return null;
            Assert.That(ram.TryRam(), Is.True);
            yield return new WaitForSeconds(0.3f);
            Assert.That(low.IsPopped, Is.True, "3 damage at level 5 pops a neutrophil in one ram");
        }

        private T Agent<T>(Vector3 position) where T : ImmuneAgent
        {
            var go = new GameObject(typeof(T).Name);
            go.SetActive(false);
            go.AddComponent<Rigidbody>().isKinematic = true;
            go.AddComponent<SphereCollider>().radius = 0.7f;
            T a = go.AddComponent<T>();
            a.ConfigureBase(typeof(T).Name, null, 0.7f);
            a.Place(position, Vector3.back);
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
            go.AddComponent<ExpDrops>();
            var target = go.AddComponent<ImmuneTarget>();
            go.SetActive(true);
            spawned.Add(go);
            return target;
        }
    }
}
