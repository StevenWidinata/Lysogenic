using System.Collections;
using System.Collections.Generic;
using Lysogenic.Combat;
using Lysogenic.Core;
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
    /// <summary>Phase 36.3: each germ's own powers at work, with the real player components in an empty room. The player looks along +Z; no input device.</summary>
    public sealed class GermPowersTests
    {
        private readonly List<Object> spawned = new();
        private ImmuneDifficulty was;

        [SetUp]
        public void SetUp()
        {
            was = GameSettings.Difficulty;
            GameSettings.PlayAt(ImmuneDifficulty.Normal);
            Disguise.Clear();
            Genome.Restore(0, null);
            Experience.Restore(LevelMath.TotalFor(5));
            PlayerSpecies.Restore(null, 0f);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in spawned)
                if (o != null) Object.Destroy(o);
            spawned.Clear();
            foreach (Colony c in new List<Colony>(Colony.All)) Object.Destroy(c.gameObject);
            Disguise.Clear();
            SlowMotion.End();
            Genome.Restore(0, null);
            Experience.Restore(0);
            PlayerSpecies.Restore(null, 0f);
            GameSettings.PlayAt(was);
        }

        // ---- The virus

        [UnityTest]
        public IEnumerator SharpTipMakesTheFinisherHitHarderAndPackHuntSendsTwoCopies()
        {
            Genome.Grant(MutationTree.SharpTip, MutationTree.PackHunt);
            ImmuneTarget you = Player();
            you.SafeFor(100f);
            Neutrophil n = Agent<Neutrophil>(new Vector3(0f, 0f, 3f));
            var swarm = you.GetComponent<SwarmController>();
            swarm.Spawn(new Vector3(0f, 1.5f, -1f), 3);
            var ram = you.GetComponent<SpikeRam>();
            var damage = new List<int>();
            int before = n.Health, sent = 0;
            ram.Landed += (_, _, _) => sent = Mathf.Max(sent, swarm.AttackingCount);
            ram.Hurt += _ => { damage.Add(before - n.Health); before = n.Health; };
            yield return null;
            for (float t = 0f; damage.Count < 4 && t < 8f; t += Time.deltaTime)
            {
                if (ram.IsReady) ram.TryRam();
                yield return null;
                sent = Mathf.Max(sent, swarm.AttackingCount);
            }
            Assert.That(damage.Count, Is.GreaterThanOrEqualTo(4), "a whole flurry landed");
            Assert.That(damage[3], Is.GreaterThanOrEqualTo(damage[0] + 2), "the last one is the hard one");
            for (float t = 0f; sent < 2 && t < 0.5f; t += Time.deltaTime) { sent = Mathf.Max(sent, swarm.AttackingCount); yield return null; }
            Assert.That(sent, Is.EqualTo(2), "two copies went after it");
        }

        [UnityTest]
        public IEnumerator YouShedFiveDecoysAndOneLeavesWhoeverEatsItDizzy()
        {
            Genome.Grant(MutationTree.MoreDecoys, MutationTree.PoppingDecoys);
            ImmuneTarget you = Player();
            yield return null;
            var swarm = you.GetComponent<SwarmController>();
            Assert.That(you.GetComponent<SpeciesAbilities>().TrySkill(), Is.True);
            Assert.That(swarm.DecoyCount, Is.EqualTo(5));
            var at = new List<Vector3>();
            yield return Until(() => { swarm.DecoyPositions(at); return at.Count == 5; }, "they float where they were sent", 4f);
            Neutrophil n = Agent<Neutrophil>(at[0]);
            yield return Until(() => swarm.DecoyCount < 5, "it swallows the one it's touching", 4f);
            Assert.That(n.IsStunned, Is.True, "and it goes off inside");
            yield return new WaitForSeconds(3.3f);
            Assert.That(n.IsStunned, Is.False);
        }

        [UnityTest]
        public IEnumerator APlateBuildsItselfBackAfterTwentyQuietSeconds()
        {
            Genome.Grant(MutationTree.SelfAssembly);
            ImmuneTarget you = Player();
            yield return null;
            ShellPlates plates = you.Plates;
            Assert.That(plates.TakeHit(2, "test"), Is.True);
            int left = plates.Current;
            Time.timeScale = 10f;
            yield return new WaitForSeconds(15f);
            Assert.That(plates.Current, Is.EqualTo(left), "not yet");
            yield return new WaitForSeconds(7f);
            Assert.That(plates.Current, Is.EqualTo(left + 1));
            yield return new WaitForSeconds(21f);
            Time.timeScale = 1f;
            Assert.That(plates.Current, Is.EqualTo(plates.Max), "and the next after twenty more");
        }

        // ---- The shape-shifter

        [UnityTest]
        public IEnumerator TheFirstHitOnSomethingUnawareIsDoubledAndACounterAddsFour()
        {
            Assert.That(PlayerSpecies.Switch(SpeciesCatalog.ShapeShifter), Is.True);
            ImmuneTarget you = Player();
            you.SafeFor(100f);
            you.Unnoticed = true;
            Neutrophil n = Agent<Neutrophil>(new Vector3(0f, 0f, 3f));
            n.Place(n.transform.position, Vector3.forward);
            var ram = you.GetComponent<SpikeRam>();
            yield return null;
            Genome.Grant(MutationTree.Ambush, MutationTree.Counter);
            int plain = LevelMath.Ram(CombatMath.Jab, Experience.Level).Damage;
            ram.TryRam();
            yield return Until(() => n.Health < n.MaxHealth, "the jab lands", 1.5f);
            Assert.That(n.MaxHealth - n.Health, Is.EqualTo(plain * 2), "it hadn't noticed you");

            int before = n.Health;
            typeof(Dash).GetProperty(nameof(Dash.LastPerfectAt)).SetValue(you.GetComponent<Dash>(), Time.time);
            yield return Until(() => ram.IsReady, "ready again", 1.5f);
            ram.TryRam();
            yield return Until(() => n.Health < before, "the next one lands", 1.5f);
            Assert.That(before - n.Health, Is.GreaterThanOrEqualTo(plain + 4), "straight after a perfect dodge");
            int third = n.Health;
            yield return Until(() => ram.IsReady, "ready again", 1.5f);
            ram.TryRam();
            yield return Until(() => n.Health < third, "and another", 1.5f);
            Assert.That(third - n.Health, Is.LessThan(plain + 4), "only once for each dodge");
        }

        [UnityTest]
        public IEnumerator YouDodgeTwiceThenWait()
        {
            Assert.That(PlayerSpecies.Switch(SpeciesCatalog.ShapeShifter), Is.True);
            Genome.Grant(MutationTree.SecondDodge);
            Dash dash = Player().GetComponent<Dash>();
            yield return null;
            Assert.That(dash.TryDash(Vector3.right), Is.True);
            yield return new WaitForSeconds(0.45f);
            Assert.That(dash.TryDash(Vector3.right), Is.True, "again, at once");
            yield return new WaitForSeconds(0.45f);
            Assert.That(dash.TryDash(Vector3.right), Is.False, "now it has to come back");
            yield return new WaitForSeconds(dash.Cooldown + 0.3f);
            Assert.That(dash.TryDash(Vector3.right), Is.True);
        }

        [UnityTest]
        public IEnumerator AShiftLeavesYourOldSkinAndAPoppedCellLendsYouItsFace()
        {
            Assert.That(PlayerSpecies.Switch(SpeciesCatalog.ShapeShifter), Is.True);
            Genome.Grant(MutationTree.OldSkin, MutationTree.QuickShift, MutationTree.StolenFace, MutationTree.SlipOut);
            ImmuneTarget you = Player();
            Neutrophil n = Agent<Neutrophil>(new Vector3(0f, 0f, 25f));
            Macrophage m = Agent<Macrophage>(new Vector3(0f, 0f, -25f));
            yield return new WaitForSeconds(2.6f);
            var kit = you.GetComponent<SpeciesAbilities>();
            Assert.That(kit.TrySkill(), Is.True);
            Assert.That(you.GetComponent<SwarmController>().DecoyCount, Is.EqualTo(1));
            Assert.That(kit.SkillCooldownLeft, Is.EqualTo(5f).Within(0.1f));

            Assert.That(you.Visibility, Is.GreaterThan(0f));
            n.Pop();
            yield return null;
            Assert.That(you.Visibility, Is.EqualTo(0f), "you look like one of them");
            yield return new WaitForSeconds(4.1f);
            Assert.That(you.Visibility, Is.GreaterThan(0f));

            Assert.That(you.Swallow(m), Is.True);
            int presses = 0;
            while (!you.Struggle.Free && presses < 30) { you.Struggle.Press(); presses++; }
            Assert.That(presses, Is.LessThanOrEqualTo(Mathf.CeilToInt(BreakFreeMeter.DefaultPresses * 0.5f)), "half as many presses");
        }

        // ---- The bacterium

        [UnityTest]
        public IEnumerator TheToxinKeepsWorkingAndTheTailReachesFurther()
        {
            Assert.That(PlayerSpecies.Switch(SpeciesCatalog.Bacterium), Is.True);
            ImmuneTarget you = Player();
            you.SafeFor(100f);
            var lash = you.GetComponent<SpikeRam>();
            Neutrophil n = Agent<Neutrophil>(new Vector3(0f, 0f, 2f));
            yield return null;
            Genome.Grant(MutationTree.Toxin, MutationTree.LongLash);
            Assert.That(lash.TryRam(), Is.True);
            int after = n.Health;
            Assert.That(after, Is.LessThan(n.MaxHealth));
            Assert.That(you.GetComponent<MutationPowers>().Poisoned, Is.EqualTo(1));
            yield return new WaitForSeconds(3.4f);
            Assert.That(after - n.Health, Is.EqualTo(3), "a point a second for three");
            yield return new WaitForSeconds(1.2f);
            Assert.That(after - n.Health, Is.EqualTo(3), "then it stops");
            Assert.That(you.GetComponent<MutationPowers>().Poisoned, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator AThickWallAddsAPlateIronPutsOneBackAndThePumpSparesEverySecond()
        {
            Assert.That(PlayerSpecies.Switch(SpeciesCatalog.Bacterium), Is.True);
            ImmuneTarget you = Player();
            Neutrophil a = Agent<Neutrophil>(new Vector3(0f, 0f, 25f)), b = Agent<Neutrophil>(new Vector3(0f, 0f, -25f));
            yield return new WaitForSeconds(2.6f);
            int max = you.Plates.Max;
            Genome.Grant(MutationTree.ThickWall, MutationTree.IronThief, MutationTree.DrugPump);
            Assert.That(you.Plates.Max, Is.EqualTo(max + 1));
            Assert.That(you.Plates.Current, Is.EqualTo(max + 1), "it arrives whole");

            int hurt = 0;
            for (int i = 0; i < 4; i++)
            {
                int before = you.Plates.Current;
                you.Burn(1, "test acid");
                if (you.Plates.Current < before) hurt++;
                yield return new WaitForSeconds(1.6f);
            }
            Assert.That(hurt, Is.EqualTo(2), "two of four");

            int left = you.Plates.Current;
            a.Pop();
            Assert.That(you.Plates.Current, Is.EqualTo(left + 1));
            b.Pop();
            Assert.That(you.Plates.Current, Is.EqualTo(left + 1), "not again so soon");
        }

        [UnityTest]
        public IEnumerator TheSlimeShieldStaysUpLongerAndHoldsOnToWhoeverHitsIt()
        {
            Assert.That(PlayerSpecies.Switch(SpeciesCatalog.Bacterium), Is.True);
            Genome.Grant(MutationTree.LongSlime, MutationTree.StickySlime);
            ImmuneTarget you = Player();
            Neutrophil n = Agent<Neutrophil>(new Vector3(0f, 0f, 3f));
            yield return new WaitForSeconds(2.6f);
            Assert.That(you.GetComponent<SpeciesAbilities>().TrySkill(), Is.True);
            Assert.That(you.ShieldLeft, Is.EqualTo(4f).Within(0.1f));
            you.Strike(1, "Neutrophil", n.transform.position, 1f);
            Assert.That(you.Plates.Current, Is.EqualTo(you.Plates.Max), "the shield took it");
            Assert.That(n.IsStunned, Is.True, "stuck to the slime");
        }

        [UnityTest]
        public IEnumerator NextToAColonyYouHitHarderAndSwimFaster()
        {
            Assert.That(PlayerSpecies.Switch(SpeciesCatalog.Bacterium), Is.True);
            Genome.Grant(MutationTree.Quorum);
            Player();
            yield return new WaitForSeconds(0.4f);
            Assert.That(Genome.NearColony, Is.False);
            Assert.That(Genome.QuorumDamage, Is.EqualTo(0));
            Colony.Create(new Vector3(0f, -4f, 6f), Vector3.up, null, planted: false);
            yield return new WaitForSeconds(0.4f);
            Assert.That(Genome.NearColony, Is.True);
            Assert.That(Genome.QuorumDamage, Is.EqualTo(1));
            Assert.That(Genome.SwimSpeed, Is.EqualTo(1.15f).Within(1e-3f));
        }

        private static IEnumerator Until(System.Func<bool> done, string what, float limit)
        {
            for (float t = 0f; !done() && t < limit; t += Time.deltaTime) yield return null;
            Assert.That(done(), Is.True, what);
        }

        private ImmuneTarget Player()
        {
            var go = new GameObject("Test Player");
            go.AddComponent<Rigidbody>();
            go.AddComponent<SphereCollider>().radius = 0.45f;
            var swim = ScriptableObject.CreateInstance<SwimSettings>();
            var crawl = ScriptableObject.CreateInstance<CrawlSettings>();
            spawned.Add(swim);
            spawned.Add(crawl);
            go.SetActive(false);
            go.AddComponent<SwimController>().Configure(swim, go.transform);
            go.AddComponent<CrawlController>().Configure(crawl, go.transform);
            go.AddComponent<SwarmController>();
            go.AddComponent<DockingController>();
            go.AddComponent<ShellPlates>();
            var target = go.AddComponent<ImmuneTarget>();
            go.AddComponent<SoftLock>().Configure(go.transform);
            go.AddComponent<SpikeRam>().Configure(go.transform);
            go.AddComponent<Dash>().Configure(go.transform);
            go.AddComponent<SpeciesAbilities>();
            go.SetActive(true);
            spawned.Add(go);
            return target;
        }

        private T Agent<T>(Vector3 position) where T : ImmuneAgent
        {
            var go = new GameObject(typeof(T).Name);
            go.SetActive(false);
            go.AddComponent<Rigidbody>().isKinematic = true;
            go.AddComponent<SphereCollider>().radius = 0.7f;
            T a = go.AddComponent<T>();
            a.ConfigureBase(typeof(T).Name, null, 0.7f);
            a.ConfigureFight(60, 60f);
            a.Place(position, Vector3.forward);
            go.SetActive(true);
            spawned.Add(go);
            return a;
        }
    }
}
