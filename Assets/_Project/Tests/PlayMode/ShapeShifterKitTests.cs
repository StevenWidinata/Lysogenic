using System.Collections;
using System.Collections.Generic;
using Lysogenic.Combat;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Movement;
using Lysogenic.Progression;
using Lysogenic.Species;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>
    /// Phase 16.2: the shape-shifter's quick jab, Shift and New shape, with the real player components in an empty
    /// room. The player looks along +Z. No input is pressed. These build their own room, so they never reset the scene.
    /// </summary>
    public sealed class ShapeShifterKitTests
    {
        private readonly List<Object> spawned = new();

        [SetUp]
        public void SetUp()
        {
            Disguise.Clear();
            Genome.Restore(0, new string[0]);
            Experience.Restore(LevelMath.TotalFor(3));
            PlayerSpecies.Restore(null, 0f);
            Assert.That(PlayerSpecies.Switch(SpeciesCatalog.ShapeShifter), Is.True, "playable at level 3");
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in spawned)
                if (o != null) Object.Destroy(o);
            spawned.Clear();
            Disguise.Clear();
            Genome.Restore(0, new string[0]);
            Experience.Restore(0);
            PlayerSpecies.Restore(null, 0f);
        }

        [UnityTest]
        public IEnumerator TheQuickJabHitsForOnePointAndIsReadySooner()
        {
            ImmuneTarget player = Player(Vector3.zero);
            Neutrophil n = Agent<Neutrophil>(new Vector3(0f, 0f, 3f));
            n.ConfigureFight(10, 60f);
            yield return null;
            SpikeRam ram = player.GetComponent<SpikeRam>();
            Assert.That(player.GetComponent<DockingController>().Spike, Is.EqualTo(ReceptorShape.Wedge), "the Wedge would pierce for 2");

            Assert.That(ram.TryRam(), Is.True);
            float until = Time.time + 1f;
            while (ram.LastHit == null && Time.time < until) yield return new WaitForFixedUpdate();
            Assert.That(ram.LastHit, Is.EqualTo(n), "the jab landed");
            Assert.That(n.Health, Is.EqualTo(n.MaxHealth - 1), "a point of damage");
            Assert.That(ram.Cooldown, Is.LessThan(0.45f), "quicker to repeat than the virus's ram");
            Assert.That(player.GetComponent<ShellPlates>().Max, Is.EqualTo(5), "4 plates, plus the one from level 3");
        }

        [UnityTest]
        public IEnumerator ShiftGrowsYourNextSpikeOutInTheOpenAndShedsTheAntibodies()
        {
            Genome.Restore(0, new[] { MutationTree.BlockSpike });
            ImmuneTarget player = Player(Vector3.zero);
            yield return null;
            var kit = player.GetComponent<SpeciesAbilities>();
            var docker = player.GetComponent<DockingController>();
            player.Stick();
            player.Stick();
            Assert.That(docker.State, Is.EqualTo(DockingController.Phase.None), "out in the open, not in a cell");

            Assert.That(kit.TrySkill(), Is.True);
            Assert.That(docker.Spike, Is.EqualTo(ReceptorShape.Block));
            Assert.That(kit.LastShiftedTo, Is.EqualTo(ReceptorShape.Block));
            Assert.That(player.Stuck, Is.EqualTo(0), "the antibodies fell off");
            Assert.That(Disguise.AntibodiesLost, Is.True, "and lost you");
            Assert.That(Disguise.AllFresh, Is.False, "Shift isn't New shape");
            Assert.That(kit.SkillCooldownLeft, Is.EqualTo(8f).Within(0.1f));
            Assert.That(kit.TrySkill(), Is.False, "it has to cool down");

            yield return new WaitForSeconds(4.2f);
            Assert.That(Disguise.AntibodiesLost, Is.False, "they find you again after a few seconds");
        }

        [UnityTest]
        public IEnumerator WithOnlyTheWedgeShiftStillShakesThemOff()
        {
            ImmuneTarget player = Player(Vector3.zero);
            yield return null;
            var kit = player.GetComponent<SpeciesAbilities>();
            player.Stick();
            Assert.That(kit.TrySkill(), Is.True);
            Assert.That(player.GetComponent<DockingController>().Spike, Is.EqualTo(ReceptorShape.Wedge), "nothing else grown");
            Assert.That(kit.LastShiftedTo, Is.Null);
            Assert.That(player.Stuck, Is.EqualTo(0));
            Assert.That(Disguise.AntibodiesLost, Is.True);
        }

        [UnityTest]
        public IEnumerator NewShapeHidesALearnedSpikeFromTCellsAndStopsTheBodyLearningIt()
        {
            var clockGo = new GameObject("Test Body Clock");
            spawned.Add(clockGo);
            BodyClock clock = clockGo.AddComponent<BodyClock>();
            clock.Configure(600f, daysForAStep: 1f); // fever on day 3, antibodies 5, T cells 7
            clock.RestoreDay(7f); // T cells, and antibodies learn at full speed
            clock.Memory.Set(ReceptorShape.Wedge, 0.5f);
            ImmuneTarget player = Player(Vector3.zero);
            TCell t = Agent<TCell>(new Vector3(0f, 0f, 12f));
            yield return null;
            var kit = player.GetComponent<SpeciesAbilities>();
            Assert.That(t.Hostile, Is.True, "your Wedge is learned");
            Assert.That(kit.TryUltimate(), Is.False, "not charged yet");

            PlayerSpecies.AddCharge(1f);
            Assert.That(kit.TryUltimate(), Is.True);
            Assert.That(PlayerSpecies.Charge, Is.EqualTo(0f), "spent");
            Assert.That(Disguise.AllFresh, Is.True);
            Assert.That(Disguise.FreshLeft, Is.EqualTo(kit.NewShapeSeconds).Within(0.1f));
            Assert.That(t.Hostile, Is.False, "the T cell doesn't know you");

            // The frames before New shape went on still taught it a little: measure from now.
            float known = clock.Memory[ReceptorShape.Wedge];
            yield return new WaitForSeconds(1f);
            Assert.That(clock.Memory[ReceptorShape.Wedge], Is.EqualTo(known).Within(1e-6f), "the body learned nothing meanwhile");

            Disguise.Clear(); // as if it wore off
            Assert.That(t.Hostile, Is.True, "it knows you again");
            yield return new WaitForSeconds(0.5f);
            Assert.That(clock.Memory[ReceptorShape.Wedge], Is.GreaterThan(known + 1e-3f), "and learning carries on");
        }

        [UnityTest]
        public IEnumerator TheBodyChangesShapeWithTheSpecies()
        {
            ImmuneTarget player = Player(Vector3.zero);
            var visual = new GameObject("Visual");
            visual.transform.SetParent(player.transform, false);
            var bodyGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bodyGo.transform.SetParent(visual.transform, false);
            var virusLook = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Hidden/InternalErrorShader"));
            var shifterLook = new Material(virusLook);
            spawned.Add(virusLook);
            spawned.Add(shifterLook);
            SpeciesLook look = visual.AddComponent<SpeciesLook>();
            look.Configure(bodyGo.GetComponent<Renderer>(), virusLook, shifterLook, virusLook, new Transform[0], new GameObject[0], virusLook, shifterLook, virusLook);
            look.Show();
            yield return null;
            Assert.That(look.ShownId, Is.EqualTo(SpeciesCatalog.ShapeShifter));
            Assert.That(look.CoatShown, Is.True, "its coat of nubs");
            Assert.That(bodyGo.GetComponent<Renderer>().sharedMaterial, Is.EqualTo(shifterLook));
            Assert.That(bodyGo.transform.localScale.z, Is.GreaterThan(bodyGo.transform.localScale.x), "a longer bean");

            PlayerSpecies.AddCharge(1f);
            player.GetComponent<SpeciesAbilities>().TryUltimate();
            yield return null;
            Assert.That(look.Glowing, Is.True, "the coat lights up while New shape is on");

            PlayerSpecies.Restore(null, 0f);
            yield return null;
            Assert.That(look.ShownId, Is.EqualTo(SpeciesCatalog.Virus));
            Assert.That(look.CoatShown, Is.False);
            Assert.That(bodyGo.GetComponent<Renderer>().sharedMaterial, Is.EqualTo(virusLook));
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
