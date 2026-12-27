using System.Collections;
using System.Collections.Generic;
using Lysogenic.Body;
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
    /// Phase 25.3: the Pacekeeper in an empty room with a heartbeat. It sets the pace while you're in its room, strikes
    /// only on a lub, misses a beat before the skip lunge, and its wave hits swimmers but not anyone gripping a wall.
    /// The real heart is in <see cref="PacekeeperArenaTests"/>; stages, healing and the kits' jobs are every boss's and
    /// are covered by the dust keeper's tests.
    /// </summary>
    public sealed class PacekeeperFightTests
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
        public IEnumerator ItRacesTheHeartWhileYouAreInItsRoomAndLetsGoAfter()
        {
            BodyRhythm heart = Heart();
            ImmuneTarget player = Player(new Vector3(0f, 0f, -9f));
            Pacekeeper k = Boss(new Vector3(0f, 0f, 5f));
            yield return new WaitForSeconds(3f);
            Assert.That(heart.HeartRate, Is.EqualTo(72f * PacekeeperMath.HeartSpeed(1)).Within(4f));
            k.Weaken(13);
            yield return new WaitForSeconds(4f);
            Assert.That(k.Stage, Is.EqualTo(3));
            Assert.That(heart.HeartRate, Is.EqualTo(72f * PacekeeperMath.HeartSpeed(3)).Within(4f));
            player.GetComponent<SwimController>().Teleport(new Vector3(0f, 0f, 60f));
            yield return new WaitForSeconds(5f);
            Assert.That(heart.HeartRate, Is.EqualTo(72f).Within(4f), "you left: it calms down");
        }

        [UnityTest]
        public IEnumerator ItLungesOnTheLubAndItsNucleusOpensAfter()
        {
            BodyRhythm heart = Heart();
            Player(new Vector3(0f, 0f, -9f));
            Pacekeeper k = Boss(new Vector3(0f, 0f, 5f));
            k.ConfigureLunge(25f, 2f, 1.5f);
            for (int i = 0; i < 2; i++)
            {
                yield return Until(() => k.IsWarning, "it warns");
                yield return Until(() => k.IsStriking, "it strikes");
                Assert.That(heart.HeartPhase, Is.LessThan(0.15f), "right on the lub");
                yield return Until(() => k.IsRecovering, "it stalls");
                Assert.That(k.WeakSpotOpen, Is.True);
                int was = k.Health;
                k.TakeRam(1, Vector3.zero, 8f, 0.5f);
                Assert.That(k.Health, Is.EqualTo(was - 2));
                Assert.That(k.WeakSpotOpen, Is.False, "once a stall");
            }
        }

        [UnityTest]
        public IEnumerator BeforeTheSkipLungeTheHeartMissesABeat()
        {
            BodyRhythm heart = Heart();
            Player(new Vector3(0f, 0f, -9f));
            Pacekeeper k = Boss(new Vector3(0f, 0f, 5f));
            k.ConfigureLunge(1f, 2f, 1.5f);
            k.Weaken(13);
            yield return null;
            yield return null;
            k.SetNextAttack(0);
            k.ConfigureLunge(25f, 2f, 1.5f);
            int skipped = 0, beats = 0, beatsSinceGap = -1;
            heart.BeatSkipped += () => { skipped++; beatsSinceGap = 0; };
            heart.Beat += () => { beats++; if (beatsSinceGap >= 0) beatsSinceGap++; };
            yield return Until(() => k.IsWarning, "it warns");
            Assert.That(k.CurrentMove, Is.EqualTo(PacekeeperMath.Move.Skip));
            yield return Until(() => k.IsStriking, "it strikes");
            Assert.That(skipped, Is.EqualTo(1), "one beat went missing");
            Assert.That(beatsSinceGap, Is.EqualTo(1), "and it went on the very next one");
            Assert.That(heart.HeartPhase, Is.LessThan(0.15f));
        }

        [UnityTest]
        public IEnumerator TheWaveHitsASwimmerOnceButPassesOverACrawler()
        {
            Floor();
            ImmuneTarget player = Player(new Vector3(8f, FloorTop + 0.5f, 0f));
            PressureWave wave = Wave();
            yield return new WaitForSeconds(Grace);
            var swim = player.GetComponent<SwimController>();
            ShellPlates plates = player.GetComponent<ShellPlates>();
            player.GetComponent<CrawlController>().Grip(Vector3.up);
            yield return new WaitForFixedUpdate();
            yield return null;
            yield return new WaitForSeconds(0.4f);
            Assert.That(swim.IsCrawling, Is.True, "a grip that lasts");
            int before = plates.Current;
            wave.Run(Vector3.zero, Pacekeeper.WaveSource);
            float letGoAt = -1f;
            yield return Until(() => { if (letGoAt < 0f && !swim.IsCrawling) letGoAt = wave.Front; return !wave.Running; }, "it crosses the room");
            Assert.That(plates.Current, Is.EqualTo(before),
                $"gripping the wall, it passes over you (struck by {player.LastStruckBy}; lost grip with the front at {letGoAt:0.0} m; now at {player.transform.position})");

            swim.Teleport(new Vector3(8f, 0f, 0f));
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.That(swim.IsCrawling, Is.False);
            wave.Run(Vector3.zero, Pacekeeper.WaveSource);
            yield return Until(() => !wave.Running, "it crosses the room");
            Assert.That(plates.Current, Is.EqualTo(before - PacekeeperMath.WavePlates), "swimming, it hits you, once");
            Assert.That(player.LastStruckBy, Is.EqualTo(Pacekeeper.WaveSource));
        }

        // ---- The room ----

        private const float FloorTop = -10f;

        private static IEnumerator Until(System.Func<bool> done, string what, float limit = 10f)
        {
            float t = 0f;
            while (!done() && t < limit) { t += Time.deltaTime; yield return null; }
            Assert.That(done(), Is.True, what);
        }

        private void Floor()
        {
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0f, FloorTop - 0.5f, 0f);
            floor.transform.localScale = new Vector3(40f, 1f, 40f);
            floor.AddComponent<CrawlSurface>();
            spawned.Add(floor);
        }

        private BodyRhythm Heart()
        {
            var go = new GameObject("Body Rhythm");
            spawned.Add(go);
            return go.AddComponent<BodyRhythm>();
        }

        private PressureWave Wave()
        {
            var go = new GameObject("Wave", typeof(MeshFilter), typeof(MeshRenderer));
            spawned.Add(go);
            PressureWave w = go.AddComponent<PressureWave>();
            w.Configure(Vector3.zero, 18f);
            return w;
        }

        private Pacekeeper Boss(Vector3 position)
        {
            var go = new GameObject("The Pacekeeper");
            go.SetActive(false);
            go.AddComponent<Rigidbody>().isKinematic = true;
            go.AddComponent<SphereCollider>().radius = 3.8f;
            Pacekeeper k = go.AddComponent<Pacekeeper>();
            k.Configure("The Pacekeeper", null, 3.8f, Vector3.zero, 18f);
            k.ConfigureArena(Wave());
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
