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
    /// Phase 16.3: the bacterium's tail lash, slime shield and colonies, with the real player components in an empty
    /// room. The player looks along +Z. No input is pressed. These build their own room, so they never reset the scene.
    /// </summary>
    public sealed class BacteriumKitTests
    {
        private const float Grace = 2.6f; // just past the 2.5 s you can't be caught after arriving

        private readonly List<Object> spawned = new();

        [SetUp]
        public void SetUp()
        {
            Experience.Restore(LevelMath.TotalFor(5));
            PlayerSpecies.Restore(null, 0f);
            Assert.That(PlayerSpecies.Switch(SpeciesCatalog.Bacterium), Is.True, "playable at level 5");
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in spawned)
                if (o != null) Object.Destroy(o);
            spawned.Clear();
            foreach (Colony c in new List<Colony>(Colony.All)) Object.Destroy(c.gameObject);
            Experience.Restore(0);
            PlayerSpecies.Restore(null, 0f);
        }

        [UnityTest]
        public IEnumerator TheTailLashHitsEveryCellInTheArcButNotBehind()
        {
            ImmuneTarget player = Player(Vector3.zero);
            Neutrophil ahead = Agent<Neutrophil>(new Vector3(0f, 0f, 2f));
            Neutrophil beside = Agent<Neutrophil>(new Vector3(1.8f, 0f, 1.2f));
            Neutrophil behind = Agent<Neutrophil>(new Vector3(0f, 0f, -2.2f));
            foreach (Neutrophil n in new[] { ahead, beside, behind }) n.ConfigureFight(10, 60f);
            yield return null;
            SpikeRam lash = player.GetComponent<SpikeRam>();
            int hits = -1;
            lash.Lashed += (_, n) => hits = n;

            Assert.That(lash.TryRam(), Is.True);
            Assert.That(hits, Is.EqualTo(2), "the two in front");
            // A point, plus one more at level 5 (levels add to every basic attack).
            int damage = LevelMath.Ram(CombatMath.Lash, Experience.Level).Damage;
            Assert.That(damage, Is.EqualTo(2));
            Assert.That(ahead.Health, Is.EqualTo(ahead.MaxHealth - damage));
            Assert.That(beside.Health, Is.EqualTo(beside.MaxHealth - damage));
            Assert.That(behind.Health, Is.EqualTo(behind.MaxHealth), "nothing behind you");
            Assert.That(ahead.IsStunned, Is.True, "dazed");
            Assert.That(lash.IsRamming, Is.False, "it doesn't dash you anywhere");
            Assert.That(lash.TryRam(), Is.False, "it has to come back round");
            Assert.That(player.GetComponent<ShellPlates>().Max, Is.EqualTo(7), "6 plates, plus the one from level 3");
        }

        [UnityTest]
        public IEnumerator TheSlimeShieldStopsHitsAndSwallowsFromTheFrontOnly()
        {
            ImmuneTarget player = Player(Vector3.zero);
            // Far off in front, so it can't reach you on its own while the arrival grace runs out.
            Macrophage m = Agent<Macrophage>(new Vector3(0f, 0f, 40f));
            yield return new WaitForSeconds(Grace);
            var kit = player.GetComponent<SpeciesAbilities>();
            var plates = player.GetComponent<ShellPlates>();
            int full = plates.Current;

            Assert.That(kit.TrySkill(), Is.True);
            Assert.That(player.ShieldUp, Is.True);
            Assert.That(kit.SkillCooldownLeft, Is.EqualTo(10f).Within(0.1f));
            Assert.That(player.Strike(1, "Neutrophil", new Vector3(0f, 0f, 3f), 5f), Is.False, "a lunge from the front is stopped");
            Assert.That(player.Swallow(m), Is.False, "so is a swallow");
            Assert.That(player.IsSwallowed, Is.False);
            Assert.That(plates.Current, Is.EqualTo(full));
            Assert.That(player.Strike(1, "Neutrophil", new Vector3(0f, 0f, -3f), 5f), Is.True, "but not one from behind");
            Assert.That(plates.Current, Is.EqualTo(full - 1));

            yield return new WaitForSeconds(kit.ShieldSeconds);
            Assert.That(player.ShieldUp, Is.False, "it only lasts a moment");
        }

        [UnityTest]
        public IEnumerator HoldingOnAWallPlantsAColonyYouCanHideHealAndComeBackIn()
        {
            ImmuneTarget player = Player(new Vector3(0f, 0.45f, 0f));
            yield return null;
            var docker = player.GetComponent<DockingController>();
            var plates = player.GetComponent<ShellPlates>();
            Colony planted = null;
            docker.PlantedColony += c => planted = c;

            docker.KeepPlanting = true;
            Assert.That(docker.StartPlanting(Vector3.zero, Vector3.up), Is.True);
            Assert.That(docker.IsPlanting, Is.True);
            Assert.That(docker.IsBusy, Is.True, "held still meanwhile");
            yield return new WaitForSeconds(Colony.PlantTime + 0.3f);
            Assert.That(planted, Is.Not.Null, "it grew");
            Assert.That(docker.IsPlanting, Is.False);
            Assert.That(Colony.All.Count, Is.EqualTo(1));
            Assert.That(PlayerSpecies.Charge, Is.EqualTo(PlayerSpecies.ChargePerInfection).Within(1e-4f), "it charges the ultimate like a cell");
            Assert.That(docker.StartPlanting(new Vector3(3f, 0f, 0f), Vector3.up), Is.False, "too close to the first");

            player.GetComponent<SwimController>().Teleport(new Vector3(20f, 5f, 0f));
            yield return new WaitForSeconds(Grace);
            plates.TakeHit(2, "test");
            Assert.That(docker.EnterColony(planted), Is.True);
            yield return new WaitForSeconds(0.6f);
            Assert.That(docker.IsInColonyInside, Is.True);
            Assert.That(player.IsHidden, Is.True, "nothing can see you in it");
            Assert.That(plates.IsRegrowing, Is.True, "plates grow back");
            Assert.That(Colony.Last, Is.EqualTo(planted), "it's where you come back now");

            docker.LeaveColony();
            player.GetComponent<SwimController>().Teleport(new Vector3(30f, 5f, 0f));
            player.Respawn();
            yield return null;
            Assert.That(Vector3.Distance(player.transform.position, planted.ExitPoint), Is.LessThan(0.5f), "popped: back at the colony");
        }

        [UnityTest]
        public IEnumerator TheBodyLearnsTheCoatAndTCellsLeaveTheBacteriumAlone()
        {
            var clockGo = new GameObject("Test Body Clock");
            spawned.Add(clockGo);
            BodyClock clock = clockGo.AddComponent<BodyClock>();
            clock.Configure(600f, daysForAStep: 1f); // fever on day 3, antibodies 5, T cells 7
            clock.RestoreDay(7f);
            clock.Memory.Set(ReceptorShape.Wedge, 1f);
            clock.Memory.Set(ReceptorShape.Coat, 1f);
            ImmuneTarget player = Player(Vector3.zero);
            TCell t = Agent<TCell>(new Vector3(0f, 0f, 12f));
            yield return null;
            Assert.That(player.ShownShape, Is.EqualTo(ReceptorShape.Coat));
            Assert.That(t.Hostile, Is.False, "T cells hunt infected cells, and it has none");

            clock.Memory.Set(ReceptorShape.Coat, 0f);
            player.GetComponent<DockingController>().KeepPlanting = true;
            player.GetComponent<DockingController>().StartPlanting(Vector3.zero, Vector3.up);
            yield return new WaitForSeconds(Colony.PlantTime + 0.3f);
            Assert.That(clock.Memory[ReceptorShape.Coat], Is.GreaterThan(0.07f), "a colony teaches the body the coat");

            PlayerSpecies.Restore(null, 0f);
            Assert.That(player.ShownShape, Is.EqualTo(ReceptorShape.Wedge), "the virus shows its spike");
            Assert.That(t.Hostile, Is.True, "and a learned spike is hunted");
        }

        [UnityTest]
        public IEnumerator TheBacteriumIsARodWithAFlagellumAndNoSpike()
        {
            ImmuneTarget player = Player(Vector3.zero);
            var visual = new GameObject("Visual");
            visual.transform.SetParent(player.transform, false);
            var bodyGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bodyGo.transform.SetParent(visual.transform, false);
            var spike = new GameObject("Spike");
            spike.transform.SetParent(visual.transform, false);
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Hidden/InternalErrorShader"));
            var rod = new Material(mat);
            spawned.Add(mat);
            spawned.Add(rod);
            SpeciesLook look = visual.AddComponent<SpeciesLook>();
            look.Configure(bodyGo.GetComponent<Renderer>(), mat, mat, rod, new Transform[0], new[] { spike }, mat, mat, mat);
            look.Show();
            yield return null;
            Assert.That(look.ShownId, Is.EqualTo(SpeciesCatalog.Bacterium));
            Assert.That(look.TailShown, Is.True, "its flagellum");
            Assert.That(look.CoatShown, Is.False);
            Assert.That(spike.activeSelf, Is.False, "no spike");
            Assert.That(bodyGo.GetComponent<Renderer>().sharedMaterial, Is.EqualTo(rod));
            Assert.That(bodyGo.transform.localScale.z, Is.GreaterThan(bodyGo.transform.localScale.x * 1.5f), "a rod");

            yield return new WaitForSeconds(Grace);
            player.GetComponent<SpeciesAbilities>().TrySkill();
            yield return null;
            Assert.That(look.ShieldShown, Is.True, "the slime shield shows while it's up");

            PlayerSpecies.Restore(null, 0f);
            yield return null;
            Assert.That(look.TailShown, Is.False);
            Assert.That(spike.activeSelf, Is.True, "the virus has its spike back");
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
