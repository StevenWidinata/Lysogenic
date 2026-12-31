using System.Collections;
using System.Collections.Generic;
using Lysogenic.Body;
using Lysogenic.Combat;
using Lysogenic.Core;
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
    /// Phase 17.2: the dust keeper (decided 2026-12-10, GDD 6.12), in an empty room: only its glowing nucleus hurts,
    /// once a stall; its stages; healing to the top of your stage when you leave; its lunge swallows you. The real
    /// lungs (the cough waiting for it, its reward) are in <see cref="DustKeeperArenaTests"/>. Phase 17.3: the slam's
    /// ring hits crawlers (not swimmers) and shrinks colonies; stage 2 alternates lunge and slam; stage 3's big breath
    /// pulls swimmers (not crawlers); the arena breathes faster and grows mucus as its stages go on.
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
            GameSettings.PlayAt(ImmuneDifficulty.Normal);
            yield return null;
        }

        /// <summary>32.2: a gentle boss keeps its wounds when you leave and stalls for longer; a fierce one gives you less time.</summary>
        [UnityTest]
        public IEnumerator AGentleBossStaysHurtAndStallsLonger()
        {
            ImmuneTarget player = Player(new Vector3(0f, 0f, -9f));
            DustKeeper k = Keeper(new Vector3(0f, 0f, 5f));
            yield return null;
            float normal = k.StallTime;
            GameSettings.PlayAt(ImmuneDifficulty.Fierce);
            Assert.That(k.StallTime, Is.LessThan(normal));
            GameSettings.PlayAt(ImmuneDifficulty.Gentle);
            Assert.That(k.StallTime, Is.GreaterThan(normal));
            k.Weaken(3);
            player.GetComponent<SwimController>().Teleport(new Vector3(0f, 0f, 60f));
            yield return null;
            yield return null;
            Assert.That(k.PlayerInArena, Is.False);
            Assert.That(k.Health, Is.EqualTo(15), "it didn't heal");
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
            void OnStage(Boss d, int s) => stages.Add(s);
            void OnHealed(Boss d) => healed++;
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

        // ---- Phase 17.3 ----

        [UnityTest]
        public IEnumerator TheSlamsRingHitsACrawlerButNotASwimmerAndShrinksColonies()
        {
            Floor();
            ImmuneTarget player = Player(new Vector3(8f, FloorTop + 0.5f, 0f));
            ShockRing ring = Ring();
            yield return new WaitForSeconds(Grace);
            var swim = player.GetComponent<SwimController>();
            player.GetComponent<CrawlController>().Grip(Vector3.up);
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.That(swim.IsCrawling, Is.True, "on the floor of the arena");
            ShellPlates plates = player.GetComponent<ShellPlates>();
            int before = plates.Current;
            Colony mound = Colony.Create(new Vector3(-8f, FloorTop, 3f), Vector3.up, null, Colony.Origin.Loaded, null, ColonyMath.Mound);
            Colony seedling = Colony.Create(new Vector3(3f, FloorTop, -9f), Vector3.up, null, Colony.Origin.Loaded, null, ColonyMath.Seedling);
            spawned.Add(mound.gameObject);
            spawned.Add(seedling.gameObject);

            ring.Run(Vector3.down, DustKeeper.SlamSource);
            Assert.That(ring.Running, Is.True);
            yield return new WaitForSeconds(DustKeeperMath.RingTime + 0.1f);
            Assert.That(ring.Running, Is.False, "it crossed the arena and stopped");
            Assert.That(plates.Current, Is.EqualTo(before - DustKeeperMath.SlamPlates), "crawling in the ring costs a plate");
            Assert.That(mound.Size, Is.EqualTo(ColonyMath.Seedling), "a mound shrinks to a seedling");
            Assert.That(seedling == null || !seedling.isActiveAndEnabled, Is.True, "a seedling is wiped out");

            // Swimming off the floor: the next ring passes underneath.
            swim.Teleport(new Vector3(8f, FloorTop + 3f, 0f));
            yield return new WaitForSeconds(1f);
            before = plates.Current;
            ring.Run(Vector3.down, DustKeeper.SlamSource);
            yield return new WaitForSeconds(DustKeeperMath.RingTime + 0.1f);
            Assert.That(swim.IsCrawling, Is.False);
            Assert.That(plates.Current, Is.EqualTo(before), "a swimmer is safe");
        }

        [UnityTest]
        public IEnumerator InStageTwoItAlternatesTheLungeWithASlamThatEndsInAStall()
        {
            // Close enough that it still sees you after its lurch (its sight is 14 m), clear of it as it drifts.
            Player(new Vector3(0f, 0f, -6f));
            DustKeeper k = Keeper(new Vector3(0f, 0f, 6f));
            ShockRing ring = Ring();
            k.ConfigureArena(ring, null);
            k.ConfigureLunge(25f, 0.3f, 2f, 1.5f);
            yield return null;
            k.Weaken(7);
            Assert.That(k.Stage, Is.EqualTo(2));
            k.SetNextAttack(1);

            yield return Until(() => k.IsWarning, "it warns");
            Assert.That(k.CurrentMove, Is.EqualTo(DustKeeperMath.Move.Slam));
            Assert.That(ring.Warning, Is.True, "the wall glows where it'll hit");
            Assert.That(k.AttackLength, Is.EqualTo(0f), "no lunge line for a slam");
            yield return Until(() => k.IsSlamming, "it slams");
            Assert.That(ring.Running, Is.True, "the ring runs");
            yield return Until(() => k.IsRecovering, "it stalls after the slam");
            Assert.That(k.WeakSpotOpen, Is.True, "its nucleus glows");
            yield return Until(() => k.IsWarning, "it attacks again");
            Assert.That(k.CurrentMove, Is.EqualTo(DustKeeperMath.Move.Lunge), "then a lunge");
        }

        [UnityTest]
        public IEnumerator InStageThreeItsBigBreathPullsASwimmerButNotACrawler()
        {
            Floor();
            ImmuneTarget player = Player(new Vector3(0f, 0f, -9f));
            DustKeeper k = Keeper(new Vector3(0f, 0f, 5f));
            k.ConfigureLunge(25f, 0.3f, 2f, 1.5f);
            yield return null;
            k.Weaken(12);
            Assert.That(k.Stage, Is.EqualTo(3));
            k.SetNextAttack(2);
            var swim = player.GetComponent<SwimController>();

            yield return Until(() => k.IsBreathing, "it breathes in");
            Assert.That(k.CurrentMove, Is.EqualTo(DustKeeperMath.Move.Breath));
            Assert.That(k.Pull, Is.EqualTo(DustKeeperMath.BreathPull(swim.TopSpeed)).Within(0.01f));
            Assert.That(k.Pull, Is.LessThan(swim.TopSpeed), "a little slower than you swim");
            Vector3 flow = FlowField.Sample(player.transform.position);
            Assert.That(flow.magnitude, Is.EqualTo(k.Pull).Within(0.01f));
            Assert.That(Vector3.Dot(flow, k.transform.position - player.transform.position), Is.GreaterThan(0f), "towards it");
            Assert.That(FlowField.Sample(new Vector3(0f, 0f, 40f)), Is.EqualTo(Vector3.zero), "only in its arena");

            float d0 = Vector3.Distance(player.transform.position, k.transform.position);
            // Drifting eases into the pull (about 3.4 m in the first 1.5 s, 9 m over the whole breath).
            yield return new WaitForSeconds(1.5f);
            float d1 = Vector3.Distance(player.transform.position, k.transform.position);
            Assert.That(d1, Is.LessThan(d0 - 2f), $"a drifting swimmer is pulled in ({d0:0.0} to {d1:0.0} m)");

            // Gripping the floor: it holds on.
            swim.Teleport(new Vector3(0f, FloorTop + 0.5f, -9f));
            player.GetComponent<CrawlController>().Grip(Vector3.up);
            yield return new WaitForFixedUpdate();
            Vector3 p0 = player.transform.position;
            yield return new WaitForSeconds(0.6f);
            Assert.That(k.IsBreathing, Is.True, "still breathing in");
            Assert.That(swim.IsCrawling, Is.True);
            Assert.That(Vector3.Distance(player.transform.position, p0), Is.LessThan(0.3f), "a crawler grips the wall");
        }

        [UnityTest]
        public IEnumerator TheArenaBreathesFasterAndGrowsMucusAsItsStagesGoOn()
        {
            var rhythmGo = new GameObject("Test Rhythm");
            BodyRhythm rhythm = rhythmGo.AddComponent<BodyRhythm>();
            spawned.Add(rhythmGo);
            ImmuneTarget player = Player(new Vector3(0f, 0f, -15f));
            DustKeeper k = Keeper(new Vector3(0f, 0f, 5f));
            k.ConfigureLunge(1f, 0.3f, 2f, 1.5f);
            var blobs = new MucusPatch[DustKeeperMath.MaxMucus];
            Vector3[] spots = { new(16f, 0f, 0f), new(-16f, 0f, 0f), new(0f, 16f, 0f), new(0f, -16f, 0f) };
            for (int i = 0; i < blobs.Length; i++) blobs[i] = Blob(spots[i]);
            k.ConfigureArena(null, blobs);
            float normal = rhythm.BaseBreathRate;
            var swim = player.GetComponent<SwimController>();

            yield return null;
            yield return null;
            Assert.That(rhythm.BreathRateTarget, Is.EqualTo(normal).Within(0.01f), "stage 1 breathes as usual");
            Assert.That(k.MucusShown, Is.EqualTo(0));

            k.Weaken(7);
            yield return null;
            yield return null;
            Assert.That(rhythm.BreathRateTarget, Is.EqualTo(normal * 1.3f).Within(0.01f));
            Assert.That(k.MucusShown, Is.EqualTo(2));
            Assert.That(blobs[0].gameObject.activeSelf && blobs[1].gameObject.activeSelf, Is.True, "the first two");

            k.Weaken(6);
            yield return null;
            yield return null;
            Assert.That(k.Stage, Is.EqualTo(3));
            Assert.That(rhythm.BreathRateTarget, Is.EqualTo(normal * 1.6f).Within(0.01f));
            Assert.That(k.MucusShown, Is.EqualTo(4));

            swim.Teleport(new Vector3(0f, 0f, 60f));
            yield return null;
            yield return null;
            Assert.That(rhythm.BreathRateTarget, Is.EqualTo(normal).Within(0.01f), "only while you're in the arena");
            Assert.That(k.MucusShown, Is.EqualTo(4), "the mucus stays");

            swim.Teleport(new Vector3(0f, 0f, -15f));
            yield return null;
            yield return null;
            Assert.That(rhythm.BreathRateTarget, Is.EqualTo(normal * 1.6f).Within(0.01f), "back in: fast again");

            k.Pop();
            yield return null;
            yield return null;
            Assert.That(rhythm.BreathRateTarget, Is.EqualTo(normal).Within(0.01f), "beaten: the arena calms");
            Assert.That(k.MucusShown, Is.EqualTo(0), "and its mucus goes");
        }

        private const float FloorTop = -9.5f;

        private void Floor()
        {
            var floor = new GameObject("Test Floor");
            floor.transform.position = new Vector3(0f, FloorTop - 0.5f, 0f);
            floor.AddComponent<BoxCollider>().size = new Vector3(40f, 1f, 40f);
            floor.AddComponent<CrawlSurface>();
            spawned.Add(floor);
            Physics.SyncTransforms();
        }

        private ShockRing Ring()
        {
            var go = new GameObject("Test Shock Ring");
            ShockRing ring = go.AddComponent<ShockRing>();
            ring.Configure(Vector3.zero, 18f);
            spawned.Add(go);
            return ring;
        }

        private MucusPatch Blob(Vector3 at)
        {
            var go = new GameObject("Test Mucus");
            go.SetActive(false);
            var look = new GameObject("Blob").transform;
            look.SetParent(go.transform, false);
            MucusPatch m = go.AddComponent<MucusPatch>();
            m.ConfigureFixed(at, -at, look);
            spawned.Add(go);
            return m;
        }

        private static IEnumerator Until(System.Func<bool> done, string what, float limit = 10f)
        {
            float t = 0f;
            while (!done() && t < limit) { t += Time.deltaTime; yield return null; }
            Assert.That(done(), Is.True, what);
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
