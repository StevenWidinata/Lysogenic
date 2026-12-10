using System.Collections;
using System.Collections.Generic;
using Lysogenic.Combat;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Movement;
using Lysogenic.Progression;
using Lysogenic.Species;
using Lysogenic.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>
    /// Phase 16.4: colonies that grow and bud, count towards the zone's control, are scraped by neutrophils and eaten
    /// by macrophages, and the bacterium's Bloom. Built in an empty room with a crawlable floor (its top at y = 0)
    /// inside one zone. These build their own room, so they never reset the scene.
    /// </summary>
    public sealed class ColonyLifeTests
    {
        private readonly List<Object> spawned = new();
        private Zone zone;

        [SetUp]
        public void SetUp()
        {
            var floor = new GameObject("Test Floor");
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.AddComponent<BoxCollider>().size = new Vector3(90f, 1f, 90f);
            floor.AddComponent<CrawlSurface>();
            spawned.Add(floor);
            var zoneGo = new GameObject("Test Zone");
            zone = zoneGo.AddComponent<Zone>();
            zone.Configure("Test room", new Vector3(90f, 20f, 90f), null);
            spawned.Add(zoneGo);
            Physics.SyncTransforms();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (ColonySpore s in Object.FindObjectsByType<ColonySpore>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.Destroy(s.gameObject);
            foreach (Colony c in new List<Colony>(Colony.All)) Object.Destroy(c.gameObject);
            foreach (Object o in spawned)
                if (o != null) Object.Destroy(o);
            spawned.Clear();
            Genome.Restore(0, null);
            Experience.Restore(0);
            PlayerSpecies.Restore(null, 0f);
        }

        [UnityTest]
        public IEnumerator AColonyGrowsAndAMatBudsASeedlingOnTheWallNearby()
        {
            Colony c = Make(Vector3.zero, ColonyMath.Seedling);
            int spread = 0;
            Colony.Spread += OnSpread;
            void OnSpread(Colony _) => spread++;
            try
            {
                yield return null;
                Assert.That(c.Zone, Is.EqualTo(zone));
                Assert.That(zone.ColonyPoints, Is.EqualTo(1), "a seedling counts as a cell");
                c.Advance(ColonyMath.GrowTime);
                Assert.That(c.Size, Is.EqualTo(ColonyMath.Mound));
                c.Advance(ColonyMath.GrowTime);
                Assert.That(c.IsMat, Is.True);
                Assert.That(zone.ColonyPoints, Is.EqualTo(2), "a mat counts as two");

                c.Advance(ColonyMath.BudTime);
                yield return new WaitForSeconds(ColonySpore.FlightTime + 0.3f);
                Assert.That(Colony.All.Count, Is.EqualTo(2), "it budded");
                Assert.That(spread, Is.EqualTo(1));
                Colony bud = Colony.All[0] == c ? Colony.All[1] : Colony.All[0];
                Assert.That(bud.IsSeedling, Is.True);
                Assert.That(bud.Zone, Is.EqualTo(zone));
                float d = Vector3.Distance(bud.transform.position, c.transform.position);
                Assert.That(d, Is.InRange(Colony.MinSpacing, ColonyMath.BudMax + 1f), "on the wall nearby, with room between");
                Assert.That(Mathf.Abs(bud.transform.position.y), Is.LessThan(0.05f), "on the floor");
                Assert.That(zone.ColonyPoints, Is.EqualTo(3));
            }
            finally { Colony.Spread -= OnSpread; }
        }

        [UnityTest]
        public IEnumerator BudsStopWhenTheZoneIsFull()
        {
            Colony mat = null;
            for (int i = 0; i < ColonyMath.MaxPerZone; i++)
            {
                Colony c = Make(new Vector3(-30f + (i % 4) * 15f, 0f, -20f + (i / 4) * 15f), i == 0 ? ColonyMath.Mat : ColonyMath.Seedling);
                if (i == 0) mat = c;
            }
            yield return null;
            Assert.That(Colony.CountIn(zone), Is.EqualTo(ColonyMath.MaxPerZone));
            Assert.That(Colony.ZoneHasRoom(zone), Is.False);
            Assert.That(mat.Bud(), Is.False, "the walls here are full");
        }

        [UnityTest]
        public IEnumerator ANeutrophilScrapesAColonyDownASizeAndASeedlingAway()
        {
            Colony mound = Make(Vector3.zero, ColonyMath.Mound);
            Colony seedling = Make(new Vector3(30f, 0f, 0f), ColonyMath.Seedling);
            Neutrophil a = Agent<Neutrophil>(new Vector3(0f, 1.2f, 4f));
            Neutrophil b = Agent<Neutrophil>(new Vector3(30f, 1.2f, 4f));
            string lostTo = null;
            Colony.Lost += OnLost;
            void OnLost(Colony _, string by) => lostTo = by;
            try
            {
                float t = 0f;
                bool sawScrape = false;
                while ((mound.Size == ColonyMath.Mound || seedling != null) && t < 12f)
                {
                    sawScrape |= mound.BeingScraped && a.Scraping == mound;
                    t += Time.deltaTime;
                    yield return null;
                }
                Assert.That(sawScrape, Is.True, "it went to the mound and scraped it");
                Assert.That(mound.Size, Is.EqualTo(ColonyMath.Seedling), "down a size");
                Assert.That(mound.BeingScraped, Is.False);
                Assert.That(a.State, Is.Not.EqualTo(ImmuneAgent.Mode.Scrape), "done with it");
                Assert.That(seedling == null, Is.True, "the seedling is gone");
                Assert.That(lostTo, Is.EqualTo("Neutrophil"));
                Assert.That(b.State, Is.Not.EqualTo(ImmuneAgent.Mode.Scrape));
            }
            finally { Colony.Lost -= OnLost; }
        }

        [UnityTest]
        public IEnumerator KnockingAScraperOffSavesTheColony()
        {
            Colony mound = Make(Vector3.zero, ColonyMath.Mound);
            Neutrophil n = Agent<Neutrophil>(new Vector3(0f, 1.2f, 4f));
            n.ConfigureFight(10, 60f);
            float t = 0f;
            while (mound.ScrapeProgress < 0.25f && t < 8f)
            {
                t += Time.deltaTime;
                yield return null;
            }
            Assert.That(mound.ScrapeProgress, Is.GreaterThanOrEqualTo(0.25f), "scraping");
            mound.Advance(0f);
            float grownBefore = mound.Growth;

            n.TakeRam(1, mound.transform.position + Vector3.up, 6f, 1f);
            Assert.That(mound.BeingScraped, Is.False, "knocked off it");
            Assert.That(n.Scraping, Is.Null);
            yield return new WaitForSeconds(0.5f);
            Assert.That(mound.Size, Is.EqualTo(ColonyMath.Mound), "it keeps its size");
            Assert.That(mound.Growth, Is.GreaterThan(grownBefore), "and grows again");
        }

        [UnityTest]
        public IEnumerator AMacrophageEatsASeedlingItBumpsIntoButNotABiggerColony()
        {
            Colony seedling = Make(Vector3.zero, ColonyMath.Seedling);
            Colony mound = Make(new Vector3(1.2f, 0f, 0f), ColonyMath.Mound);
            Macrophage m = Agent<Macrophage>(new Vector3(0.4f, 1.1f, 0.3f));
            yield return null;
            yield return null;
            Assert.That(seedling == null, Is.True, "eaten whole");
            Assert.That(mound != null && mound.isActiveAndEnabled, Is.True, "too big to eat");
            Assert.That(m.State, Is.EqualTo(ImmuneAgent.Mode.Digest));
        }

        [UnityTest]
        public IEnumerator BloomGrowsTheColoniesNearYouAndThrowsSpores()
        {
            Experience.Restore(LevelMath.TotalFor(5));
            PlayerSpecies.Restore(null, 0f);
            Assert.That(PlayerSpecies.Switch(SpeciesCatalog.Bacterium), Is.True);
            ImmuneTarget player = Player(new Vector3(0f, 3f, 0f));
            var kit = player.GetComponent<SpeciesAbilities>();
            Colony far = Make(new Vector3(35f, 0f, 30f), ColonyMath.Seedling);
            string refused = null;
            int grew = -1, thrown = -1;
            SpeciesAbilities.Refused += OnRefused;
            SpeciesAbilities.Bloomed += OnBloomed;
            void OnRefused(string why) => refused = why;
            void OnBloomed(int g, int s) { grew = g; thrown = s; }
            try
            {
                yield return null;
                PlayerSpecies.AddCharge(1f);
                Assert.That(PlayerSpecies.UltimateReady, Is.True);
                Assert.That(kit.TryUltimate(), Is.False, "no colony within 30 m");
                Assert.That(refused, Does.Contain("30 m"));
                Assert.That(PlayerSpecies.UltimateReady, Is.True, "the charge is kept");

                Colony near = Make(new Vector3(4f, 0f, 0f), ColonyMath.Mound);
                yield return null;
                float alert = zone.Alert;
                Assert.That(kit.TryUltimate(), Is.True);
                Assert.That(near.IsMat, Is.True, "grew a size");
                Assert.That(far.IsSeedling, Is.True, "too far away");
                Assert.That(grew, Is.EqualTo(1));
                Assert.That(thrown, Is.EqualTo(ColonyMath.SporesEach));
                Assert.That(PlayerSpecies.Charge, Is.Zero, "spent");
                Assert.That(zone.Alert, Is.GreaterThan(alert + 0.4f), "loud");
                yield return new WaitForSeconds(ColonySpore.FlightTime + 0.3f);
                Assert.That(Colony.All.Count, Is.EqualTo(2 + ColonyMath.SporesEach), "the spores grew into seedlings");
                foreach (Colony c in Colony.All)
                    if (c != near && c != far)
                    {
                        Assert.That(c.IsSeedling, Is.True);
                        Assert.That(Vector3.Distance(c.transform.position, near.transform.position), Is.InRange(Colony.MinSpacing, ColonyMath.SporeMax + 1f));
                    }
            }
            finally
            {
                SpeciesAbilities.Refused -= OnRefused;
                SpeciesAbilities.Bloomed -= OnBloomed;
            }
        }

        [UnityTest]
        public IEnumerator LosingTheColonyYoureInPutsYouOutAtItsDoor()
        {
            Experience.Restore(LevelMath.TotalFor(5));
            PlayerSpecies.Restore(null, 0f);
            Assert.That(PlayerSpecies.Switch(SpeciesCatalog.Bacterium), Is.True);
            ImmuneTarget player = Player(new Vector3(0f, 2f, 0f));
            Colony c = Make(Vector3.zero, ColonyMath.Seedling);
            yield return null;
            var docker = player.GetComponent<DockingController>();
            Assert.That(docker.EnterColony(c), Is.True);
            yield return new WaitForSeconds(0.6f);
            Assert.That(docker.IsInColonyInside, Is.True);
            Vector3 door = c.ExitPoint;

            c.Remove("Macrophage");
            yield return null;
            yield return null;
            Assert.That(docker.IsInColony, Is.False, "out of it");
            Assert.That(docker.IsBusy, Is.False);
            Assert.That(player.IsHidden, Is.False, "and out in the open");
            Assert.That(Vector3.Distance(player.transform.position, door), Is.LessThan(1f), "at its door, not in the wall");
            Assert.That(Colony.Last, Is.Null, "nowhere to come back to");
        }

        [UnityTest]
        public IEnumerator BiofilmMutationsPlantFasterAndBloomWider()
        {
            Experience.Restore(LevelMath.TotalFor(5));
            PlayerSpecies.Restore(null, 0f);
            Assert.That(PlayerSpecies.Switch(SpeciesCatalog.Bacterium), Is.True);
            Genome.Grant(MutationTree.QuickPlanting, MutationTree.FastGrowth, MutationTree.ToughMats, MutationTree.WideBloom);
            ImmuneTarget player = Player(new Vector3(0f, 0.45f, 0f));
            yield return null;
            var docker = player.GetComponent<DockingController>();
            Colony planted = null;
            docker.PlantedColony += c => planted = c;
            docker.KeepPlanting = true;
            Assert.That(docker.StartPlanting(Vector3.zero, Vector3.up), Is.True);
            yield return new WaitForSeconds(1.3f);
            Assert.That(planted, Is.Not.Null, "Quick planting: a second, not two");
            docker.KeepPlanting = false;

            planted.Advance(40f);
            Assert.That(planted.Size, Is.EqualTo(ColonyMath.Mound), "Fast growth: a size every 40 s");

            // 40 m away: out of a plain Bloom's reach, inside a wide one.
            Colony far = Make(new Vector3(32f, 0f, 24f), ColonyMath.Seedling);
            player.GetComponent<SwimController>().Teleport(new Vector3(0f, 3f, 0f));
            int thrown = -1;
            SpeciesAbilities.Bloomed += OnBloomed;
            void OnBloomed(int g, int s) => thrown = s;
            try
            {
                yield return null;
                PlayerSpecies.AddCharge(1f);
                Assert.That(player.GetComponent<SpeciesAbilities>().TryUltimate(), Is.True);
                Assert.That(far.Size, Is.EqualTo(ColonyMath.Mound), "Wide bloom reaches 45 m");
                Assert.That(thrown, Is.EqualTo(6), "three spores from each");
            }
            finally { SpeciesAbilities.Bloomed -= OnBloomed; }
        }

        private Colony Make(Vector3 at, int size) => Colony.Create(at, Vector3.up, null, Colony.Origin.Loaded, null, size);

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
            go.AddComponent<Rigidbody>().useGravity = false;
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
            go.AddComponent<SpikeRam>().Configure(go.transform);
            go.AddComponent<SpeciesAbilities>();
            go.SetActive(true);
            spawned.Add(go);
            return target;
        }
    }
}
