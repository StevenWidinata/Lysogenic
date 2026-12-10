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
    /// Phase 17.4: a job for every kit against the dust keeper (decided 2026-12-10, GDD 6.12), in an empty room.
    /// Sneaking weakens it only while it isn't hunting you, 6 times in all; a swarm of copies and a bloom each make it
    /// stall once a stage, and copies never hurt it; New shape makes it lose track of you until you ram it. Taking a
    /// real arena cell is in <see cref="DustKeeperArenaTests"/>.
    /// </summary>
    public sealed class DustKeeperKitTests
    {
        private const float Grace = 2.6f;

        private readonly List<Object> spawned = new();

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Disguise.Clear();
            foreach (Colony c in new List<Colony>(Colony.All)) Object.Destroy(c.gameObject);
            foreach (Object o in spawned)
                if (o != null) Object.Destroy(o);
            spawned.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator SneakingWeakensItOnlyWhileItIsntHuntingYouAndSixTimesAtMost()
        {
            ImmuneTarget player = Player(new Vector3(0f, 0f, -9f));
            yield return new WaitForSeconds(Grace);
            DustKeeper k = Keeper(new Vector3(0f, 0f, 5f));
            k.ConfigureLunge(1f, 0.3f, 2f, 1.5f);
            yield return Until(() => k.HuntingYou, "it notices you and comes after you");
            Plant(new Vector3(0f, -16f, 0f));
            Assert.That(k.Health, Is.EqualTo(DustKeeperMath.Health), "planted under its nose: no weakening");
            Assert.That(k.Sneaks, Is.EqualTo(0));

            // Out of its sac: it goes back to drifting, and doesn't hunt you.
            player.GetComponent<SwimController>().Teleport(new Vector3(0f, 0f, 60f));
            yield return null;
            yield return null;
            Assert.That(k.HuntingYou, Is.False);
            int told = 0;
            void OnSneaked(DustKeeper d, int n) => told = n;
            DustKeeper.Sneaked += OnSneaked;
            try
            {
                Plant(new Vector3(0f, 16f, 0f));
                Assert.That(k.Health, Is.EqualTo(DustKeeperMath.Health - DustKeeperMath.SneakDamage), "a ninth off");
                Assert.That(told, Is.EqualTo(1));
                Plant(new Vector3(0f, 0f, 40f));
                Assert.That(k.Sneaks, Is.EqualTo(1), "a colony outside its sac doesn't count");
                for (int i = 0; i < 6; i++) Plant(Quaternion.Euler(0f, i * 60f, 0f) * new Vector3(14f, 6f, 0f));
                Assert.That(k.Sneaks, Is.EqualTo(DustKeeperMath.SneakCap), "six in all");
                Assert.That(k.Health, Is.EqualTo(DustKeeperMath.StageTop(3)), "only the last stage is left");
                Assert.That(k.Stage, Is.EqualTo(3));
            }
            finally { DustKeeper.Sneaked -= OnSneaked; }
        }

        [UnityTest]
        public IEnumerator ASwarmOfCopiesMakesItStallOnceAStageWithoutHurtingIt()
        {
            Player(new Vector3(0f, 0f, 60f));
            DustKeeper k = Keeper(new Vector3(0f, 0f, 5f));
            k.ConfigureLunge(1f, 0.3f, 2f, 1f);
            yield return null;
            var opened = new List<string>();
            void OnOpened(DustKeeper d, string why) => opened.Add(why);
            DustKeeper.Opened += OnOpened;
            try
            {
                Vector3 from = k.transform.position + Vector3.back * 4.5f;
                for (int i = 0; i < 5; i++) Assert.That(k.TakeCopyHit(from), Is.True, "it deals with copies itself");
                Assert.That(k.IsRecovering, Is.False, "five isn't a swarm");
                yield return new WaitForSeconds(DustKeeperMath.SwarmWindow + 0.2f);
                k.TakeCopyHit(from);
                Assert.That(k.IsRecovering, Is.False, "the old hits dropped out");

                for (int i = 0; i < 5; i++) k.TakeCopyHit(from);
                Assert.That(k.IsRecovering, Is.True, "six in three seconds: it stalls");
                Assert.That(k.WeakSpotOpen, Is.True, "its nucleus glows");
                Assert.That(k.Health, Is.EqualTo(DustKeeperMath.Health), "copies never hurt it");
                Assert.That(opened, Is.EqualTo(new[] { DustKeeper.ByCopies }));

                yield return Until(() => !k.IsRecovering, "the stall ends");
                for (int i = 0; i < 6; i++) k.TakeCopyHit(from);
                Assert.That(k.IsRecovering, Is.False, "once a stage");

                k.Weaken(7);
                Assert.That(k.Stage, Is.EqualTo(2));
                for (int i = 0; i < 6; i++) k.TakeCopyHit(from);
                Assert.That(k.IsRecovering, Is.True, "a new stage, a new swarm");
                Assert.That(opened.Count, Is.EqualTo(2));
            }
            finally { DustKeeper.Opened -= OnOpened; }
        }

        [UnityTest]
        public IEnumerator BloomingWithAColonyInItsSacMakesItStallOnceAStage()
        {
            Player(new Vector3(0f, 0f, 60f));
            DustKeeper k = Keeper(new Vector3(0f, 0f, 5f));
            k.ConfigureLunge(1f, 0.3f, 2f, 1f);
            yield return null;
            Assert.That(k.BloomNear(new Vector3(0f, -10f, 0f), 30f), Is.False, "no colony in its sac");
            Colony c = Colony.Create(new Vector3(0f, -16f, 0f), Vector3.up, null, Colony.Origin.Loaded, null, ColonyMath.Mound);
            Assert.That(k.BloomNear(new Vector3(0f, 0f, 70f), 30f), Is.False, "the colony is out of the bloom's reach");
            Assert.That(k.BloomNear(c.transform.position + Vector3.up, 30f), Is.True);
            Assert.That(k.IsRecovering && k.WeakSpotOpen, Is.True, "it stalls with its nucleus open");
            Assert.That(k.Sneaks, Is.EqualTo(0), "a colony that was already there isn't a sneak");
            yield return Until(() => !k.IsRecovering, "the stall ends");
            Assert.That(k.BloomNear(c.transform.position, 30f), Is.False, "once a stage");
        }

        [UnityTest]
        public IEnumerator NewShapeMakesItLoseTrackOfYouUntilYouRamIt()
        {
            ImmuneTarget player = Player(new Vector3(0f, 0f, -9f));
            yield return new WaitForSeconds(Grace);
            DustKeeper k = Keeper(new Vector3(0f, 0f, 5f));
            k.ConfigureLunge(1f, 0.3f, 2f, 1f);
            int lost = 0;
            void OnLost(DustKeeper d) => lost++;
            DustKeeper.LostYou += OnLost;
            try
            {
                yield return Until(() => k.IsHunting, "it comes after you");
                Disguise.WearNewShape(20f);
                yield return null;
                yield return null;
                Assert.That(k.IsHunting, Is.False, "it lost track of you");
                Assert.That(k.FooledByShape, Is.True);
                Assert.That(lost, Is.EqualTo(1));
                for (float t = 0f; t < 1.5f; t += Time.deltaTime)
                {
                    Assert.That(k.IsHunting, Is.False, "and doesn't find you again by looking");
                    Assert.That(k.Awareness, Is.EqualTo(0f));
                    yield return null;
                }
                k.TakeRam(1, player.transform.position, 8f, 0.5f);
                Assert.That(k.FooledByShape, Is.False, "rammed, it knows where you are");
                yield return Until(() => k.IsHunting, "it comes after you again", 4f);
            }
            finally { DustKeeper.LostYou -= OnLost; }
        }

        private static void Plant(Vector3 at) =>
            Colony.Create(at, Vector3.up, null, Colony.Origin.Planted, null, ColonyMath.Seedling);

        private static IEnumerator Until(System.Func<bool> done, string what, float limit = 10f)
        {
            float t = 0f;
            while (!done() && t < limit) { t += Time.deltaTime; yield return null; }
            Assert.That(done(), Is.True, what);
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
