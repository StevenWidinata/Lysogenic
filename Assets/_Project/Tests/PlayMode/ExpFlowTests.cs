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
    /// Exp bits from popped immune cells, exp for slipping past one unseen, and what a level does, with the real
    /// player components. No input is pressed.
    /// </summary>
    public sealed class ExpFlowTests
    {
        private readonly List<Object> spawned = new();
        private readonly List<int> rewards = new();
        private readonly List<int> slips = new();

        [SetUp]
        public void SetUp()
        {
            Experience.Restore(0);
            rewards.Clear();
            slips.Clear();
            ExpDrops.Rewarded += OnRewarded;
            SneakExp.SlippedPast += OnSlipped;
            var z = new GameObject("Test Zone");
            spawned.Add(z);
            z.AddComponent<Zone>().Configure("Test room", new Vector3(80f, 40f, 80f), null);
        }

        [TearDown]
        public void TearDown()
        {
            ExpDrops.Rewarded -= OnRewarded;
            SneakExp.SlippedPast -= OnSlipped;
            foreach (Object o in spawned)
                if (o != null) Object.Destroy(o);
            spawned.Clear();
            Experience.Restore(0);
        }

        private void OnRewarded(ImmuneAgent a, int exp) => rewards.Add(exp);
        private void OnSlipped(ImmuneAgent a, int exp) => slips.Add(exp);

        [UnityTest]
        public IEnumerator SlippingBehindANeutrophilPaysOncePerVisit()
        {
            // It looks down -z; you swim across behind it, 3 m off.
            ImmuneTarget player = Player(new Vector3(-16f, 0f, 3f));
            Neutrophil n = Agent<Neutrophil>(Vector3.zero);
            yield return null;
            yield return Swim(player, new Vector3(-16f, 0f, 3f), new Vector3(16f, 0f, 3f), 6f);
            Assert.That(n.Awareness, Is.EqualTo(0f), "it never saw you");
            Assert.That(slips, Is.EqualTo(new[] { LevelMath.ExpForSlipPast }));
            Assert.That(Experience.Exp, Is.EqualTo(LevelMath.ExpForSlipPast));
            Assert.That(player.GetComponent<SneakExp>().PaidFor(n), Is.True);

            yield return Swim(player, new Vector3(16f, 0f, 3f), new Vector3(-16f, 0f, 3f), 6f);
            Assert.That(Experience.Exp, Is.EqualTo(LevelMath.ExpForSlipPast), "once per cell per visit");
        }

        [UnityTest]
        public IEnumerator SwimmingPastInFrontOfItPaysNothing()
        {
            // The same crossing, but in front of it, where it can see you.
            ImmuneTarget player = Player(new Vector3(-16f, 0f, -3f));
            Agent<Neutrophil>(Vector3.zero);
            yield return null;
            yield return Swim(player, new Vector3(-16f, 0f, -3f), new Vector3(16f, 0f, -3f), 3f);
            Assert.That(slips, Is.Empty);
            Assert.That(Experience.Exp, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator BackingOffOrBlinkingPastPaysNothing()
        {
            ImmuneTarget player = Player(new Vector3(-16f, 0f, 3f));
            Agent<Neutrophil>(Vector3.zero);
            yield return null;
            yield return Swim(player, new Vector3(-16f, 0f, 3f), new Vector3(-2f, 0f, 3f), 6f);
            yield return Swim(player, new Vector3(-2f, 0f, 3f), new Vector3(-16f, 0f, 3f), 6f);
            Assert.That(slips, Is.Empty, "back the way you came");

            yield return Swim(player, new Vector3(-16f, 0f, 3f), new Vector3(-2f, 0f, 3f), 6f);
            player.GetComponent<SwimController>().Teleport(new Vector3(16f, 0f, 3f));
            yield return null;
            yield return null;
            Assert.That(slips, Is.Empty, "a teleport isn't sneaking");
        }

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
            Assert.That(low.MaxHealth - low.Health, Is.EqualTo(2), "a Wedge does 2 at level 1");

            Experience.Gain(LevelMath.TotalFor(5), "test");
            yield return new WaitForSeconds(ram.Cooldown + 0.5f);
            low.Return(); // full health again, at its post
            yield return null;
            player.GetComponent<SwimController>().Teleport(Vector3.zero);
            yield return null;
            Assert.That(ram.TryRam(), Is.True);
            yield return new WaitForSeconds(0.3f);
            Assert.That(low.MaxHealth - low.Health, Is.EqualTo(3), "and 3 at level 5");
        }

        /// <summary>Swim in a straight line at <paramref name="speed"/> m/s.</summary>
        private static IEnumerator Swim(ImmuneTarget player, Vector3 from, Vector3 to, float speed)
        {
            var swim = player.GetComponent<SwimController>();
            float length = Vector3.Distance(from, to), gone = 0f;
            while (gone < length)
            {
                gone = Mathf.Min(length, gone + speed * Time.deltaTime);
                swim.Teleport(Vector3.Lerp(from, to, gone / length));
                yield return null;
            }
            yield return null;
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
            go.AddComponent<SneakExp>();
            var target = go.AddComponent<ImmuneTarget>();
            go.SetActive(true);
            spawned.Add(go);
            return target;
        }
    }
}
