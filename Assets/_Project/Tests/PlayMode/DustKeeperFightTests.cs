using System.Collections;
using System.Collections.Generic;
using Lysogenic.Combat;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Movement;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>
    /// Phase 17.2: the dust keeper (decided 2026-12-10, GDD 6.12), in an empty room: only its glowing nucleus hurts,
    /// once a stall; its stages; healing to the top of your stage when you leave; its lunge swallows you. The real
    /// lungs (the cough waiting for it, its reward) are in <see cref="DustKeeperArenaTests"/>.
    /// </summary>
    public sealed class DustKeeperFightTests
    {
        private const float Grace = 2.6f; // just past the 2.5 s you can't be caught after arriving

        private readonly List<Object> spawned = new();
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (Object o in spawned)
                if (o != null) Object.Destroy(o);
            spawned.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator OnlyItsGlowingNucleusHurtsOnceAStallUntilItIsBeaten()
        {
            ImmuneTarget player = Player(new Vector3(0f, 0f, -9f));
            DustKeeper k = Keeper(new Vector3(0f, 0f, 5f));
            k.ConfigureLunge(25f, 0.3f, 2f, 1.5f);
            Assert.That(k.Health, Is.EqualTo(18));
            k.TakeRam(1, player.transform.position, 8f, 0.5f);
            Assert.That(k.Health, Is.EqualTo(18), "anywhere but the nucleus does nothing");

            yield return UntilStalled(k);
            Assert.That(k.WeakSpotOpen, Is.True, "its nucleus glows after the lunge");
            k.TakeRam(1, player.transform.position, 8f, 0.5f);
            Assert.That(k.Health, Is.EqualTo(16), "a ram on the nucleus does double");
            Assert.That(k.WeakSpotOpen, Is.False, "once a stall");
            Assert.That(k.IsStunned, Is.False, "a ram doesn't daze it");
            k.TakeRam(1, player.transform.position, 8f, 0.5f);
            Assert.That(k.Health, Is.EqualTo(16));

            k.Weaken(100);
            Assert.That(k.Health, Is.EqualTo(1), "weakening never lands the last blow");
            yield return new WaitForSeconds(1.6f);
            yield return UntilStalled(k);
            k.TakeRam(1, player.transform.position, 8f, 0.5f);
            Assert.That(k.IsBeaten, Is.True);
            yield return new WaitForSeconds(0.5f);
            Assert.That(k.IsBeaten, Is.True, "beaten is beaten: nothing swims in to replace it");
        }

        [UnityTest]
        public IEnumerator ItGoesThroughThreeStagesAndHealsOnlyToTheTopOfYoursWhenYouLeave()
        {
            ImmuneTarget player = Player(new Vector3(0f, 0f, -9f));
            DustKeeper k = Keeper(new Vector3(0f, 0f, 5f));
            var stages = new List<int>();
            int healed = 0;
            void OnStage(DustKeeper d, int s) => stages.Add(s);
            void OnHealed(DustKeeper d) => healed++;
            DustKeeper.StageReached += OnStage;
            DustKeeper.Healed += OnHealed;
            try
            {
                yield return null;
                Assert.That(k.Stage, Is.EqualTo(1));
                k.Weaken(7);
                Assert.That(k.Health, Is.EqualTo(11));
                Assert.That(k.Stage, Is.EqualTo(2));
                k.Weaken(5);
                Assert.That(k.Health, Is.EqualTo(6));
                Assert.That(k.Stage, Is.EqualTo(3));
                Assert.That(stages, Is.EqualTo(new[] { 2, 3 }));
                k.Weaken(2);
                Assert.That(k.Health, Is.EqualTo(4));

                player.GetComponent<SwimController>().Teleport(new Vector3(0f, 0f, 60f));
                yield return null;
                yield return null;
                Assert.That(k.PlayerInArena, Is.False);
                Assert.That(k.Health, Is.EqualTo(6), "healed to the top of stage 3, not further");
                Assert.That(k.Stage, Is.EqualTo(3));
                Assert.That(healed, Is.EqualTo(1));
            }
            finally
            {
                DustKeeper.StageReached -= OnStage;
                DustKeeper.Healed -= OnHealed;
            }
        }

        [UnityTest]
        public IEnumerator ItsLungeSwallowsYou()
        {
            ImmuneTarget player = Player(new Vector3(0f, 0f, -3f));
            yield return new WaitForSeconds(Grace);
            DustKeeper k = Keeper(new Vector3(0f, 0f, 8f));
            k.ConfigureLunge(25f, 0.3f, 14f, 1f);
            float t = 0f;
            while (!player.IsSwallowed && t < 8f) { t += Time.deltaTime; yield return null; }
            Assert.That(player.IsSwallowed, Is.True, "caught by the lunge, you're inside it");
            Assert.That(player.SwallowedBy, Is.EqualTo(k));
            Assert.That(k.IsHolding, Is.True);
        }

        private static IEnumerator UntilStalled(DustKeeper k)
        {
            float t = 0f;
            while (!k.IsRecovering && t < 10f) { t += Time.deltaTime; yield return null; }
            Assert.That(k.IsRecovering, Is.True, "it lunged and stalled");
        }

        private DustKeeper Keeper(Vector3 position)
        {
            var go = new GameObject("The Dust Keeper");
            go.SetActive(false);
            go.AddComponent<Rigidbody>().isKinematic = true;
            go.AddComponent<SphereCollider>().radius = 4f;
            DustKeeper k = go.AddComponent<DustKeeper>();
            k.Configure("The dust keeper", null, 4f, Vector3.zero, 18f);
            k.Place(position, Vector3.back);
            go.SetActive(true);
            spawned.Add(go);
            return k;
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
            go.AddComponent<SwimController>().Configure(swimSettings, go.transform);
            go.AddComponent<CrawlController>().Configure(crawlSettings, go.transform);
            go.AddComponent<SwarmController>();
            go.AddComponent<DockingController>();
            go.AddComponent<ShellPlates>();
            var target = go.AddComponent<ImmuneTarget>();
            go.AddComponent<SoftLock>().Configure(go.transform);
            go.AddComponent<SpikeRam>().Configure(go.transform);
            go.AddComponent<Dash>().Configure(go.transform);
            go.SetActive(true);
            spawned.Add(go);
            return target;
        }
    }
}
