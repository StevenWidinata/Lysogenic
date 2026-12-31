using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Lysogenic.Combat;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Movement;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>
    /// Phase 14.2, your moves: the soft lock, the spike ram (each spike differently) and the dash, with the real player
    /// components and immune cells in an empty room. The player looks along +Z. No input is pressed.
    /// </summary>
    public sealed class CombatFlowTests
    {
        private const float Grace = 2.6f; // just past the 2.5 s you can't be caught after arriving

        private readonly List<Object> spawned = new();

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in spawned)
                if (o != null) Object.Destroy(o);
            spawned.Clear();
        }

        [UnityTest]
        public IEnumerator TheLockPicksTheCellInFrontAndSwitchingMovesRight()
        {
            ImmuneTarget player = Player(Vector3.zero);
            Neutrophil middle = Agent<Neutrophil>(new Vector3(0f, 0f, 8f), Vector3.forward);
            Neutrophil left = Agent<Neutrophil>(new Vector3(-4f, 0f, 8f), Vector3.forward);
            Neutrophil right = Agent<Neutrophil>(new Vector3(4f, 0f, 8f), Vector3.forward);
            Agent<Neutrophil>(new Vector3(0f, 0f, -6f), Vector3.back); // behind you: never locked
            yield return null;

            SoftLock aim = player.GetComponent<SoftLock>();
            aim.Refresh();
            Assert.That(aim.Target, Is.EqualTo(middle), "the one in the middle of the view");
            Assert.That(aim.IsPicked, Is.False);

            Assert.That(aim.SwitchTarget(), Is.True);
            Assert.That(aim.Target, Is.EqualTo(right), "switching moves right");
            Assert.That(aim.IsPicked, Is.True);
            aim.Refresh();
            Assert.That(aim.Target, Is.EqualTo(right), "a cell you picked stays locked");

            aim.SwitchTarget();
            Assert.That(aim.Target, Is.EqualTo(left), "past the rightmost it wraps to the left");
            aim.SwitchTarget();
            Assert.That(aim.Target, Is.EqualTo(middle));
        }

        [UnityTest]
        public IEnumerator ACellBehindAWallCantBeLocked()
        {
            ImmuneTarget player = Player(Vector3.zero);
            Agent<Neutrophil>(new Vector3(0f, 0f, 8f), Vector3.forward);
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = new Vector3(0f, 0f, 4f);
            wall.transform.localScale = new Vector3(6f, 6f, 0.5f);
            spawned.Add(wall);
            yield return new WaitForFixedUpdate();

            SoftLock aim = player.GetComponent<SoftLock>();
            aim.Refresh();
            Assert.That(aim.Target, Is.Null);
            Assert.That(aim.SwitchTarget(), Is.False);
        }

        [UnityTest]
        public IEnumerator AWedgeRamHitsHardDazesTheCellAndYouBounceOff()
        {
            ImmuneTarget player = Player(Vector3.zero);
            Neutrophil n = Agent<Neutrophil>(new Vector3(0f, 0f, 4f), Vector3.forward);
            yield return null;
            SpikeRam ram = player.GetComponent<SpikeRam>();
            int before = n.Health;

            Assert.That(ram.TryRam(), Is.True);
            Assert.That(ram.TryRam(), Is.False, "one ram at a time");
            yield return WaitForHit(ram);

            Assert.That(ram.LastHit, Is.EqualTo(n));
            Assert.That(n.Health, Is.EqualTo(before - CombatMath.Ram(ReceptorShape.Wedge).Damage));
            Assert.That(n.IsStunned, Is.True, "dizzy");
            Assert.That(player.GetComponent<Rigidbody>().linearVelocity.z, Is.LessThan(0f), "you bounce back off it");
            Assert.That(ram.IsReady, Is.False, "a short cooldown");
            yield return new WaitForSeconds(0.5f);
            Assert.That(n.transform.position.z, Is.GreaterThan(4.3f), "knocked back, away from you");
        }

        [UnityTest]
        public IEnumerator TheBlockShovesFurtherThanTheWedge()
        {
            float wedge = 0f, block = 0f;
            foreach (ReceptorShape spike in new[] { ReceptorShape.Wedge, ReceptorShape.Block })
            {
                Vector3 o = spike == ReceptorShape.Wedge ? Vector3.zero : new Vector3(40f, 0f, 0f);
                ImmuneTarget player = Player(o);
                player.GetComponent<DockingController>().SetSpike(spike);
                Neutrophil n = Agent<Neutrophil>(o + new Vector3(0f, 0f, 4f), Vector3.forward);
                n.ConfigureFight(10, 60f);
                yield return null;
                SpikeRam ram = player.GetComponent<SpikeRam>();
                Assert.That(ram.TryRam(), Is.True);
                yield return WaitForHit(ram);
                float hitAt = n.transform.position.z;
                yield return new WaitForSeconds(0.6f); // before the Wedge's daze ends and it turns back
                float pushed = n.transform.position.z - hitAt;
                if (spike == ReceptorShape.Wedge) wedge = pushed; else block = pushed;
                Object.Destroy(player.gameObject);
                Object.Destroy(n.gameObject);
                yield return null;
            }
            Assert.That(block, Is.GreaterThan(wedge * 2f), $"block {block:0.00} m vs wedge {wedge:0.00} m");
        }

        [UnityTest]
        public IEnumerator TheStarAlsoHitsTheCellsBesideIt()
        {
            ImmuneTarget player = Player(Vector3.zero);
            player.GetComponent<DockingController>().SetSpike(ReceptorShape.Star);
            Neutrophil first = Agent<Neutrophil>(new Vector3(0f, 0f, 4f), Vector3.forward);
            Neutrophil beside = Agent<Neutrophil>(new Vector3(2f, 0f, 4.5f), Vector3.forward);
            Neutrophil far = Agent<Neutrophil>(new Vector3(9f, 0f, 6f), Vector3.forward);
            yield return null;
            SpikeRam ram = player.GetComponent<SpikeRam>();
            Assert.That(ram.TryRam(), Is.True);
            yield return WaitForHit(ram);

            Assert.That(ram.LastHit, Is.EqualTo(first));
            Assert.That(first.Health, Is.EqualTo(first.MaxHealth - 1));
            Assert.That(beside.Health, Is.EqualTo(beside.MaxHealth - 1), "the spread caught it");
            Assert.That(beside.IsStunned, Is.True);
            Assert.That(far.Health, Is.EqualTo(far.MaxHealth), "too far for the spread");
        }

        [UnityTest]
        public IEnumerator EnoughHitsPopACellAndANewOneSwimsInLater()
        {
            ImmuneTarget player = Player(Vector3.zero);
            Neutrophil n = Agent<Neutrophil>(new Vector3(0f, 0f, 4f), Vector3.forward);
            n.ConfigureFight(2, 1f); // one Wedge ram, back after a second (a minute in the game)
            int popped = 0;
            ImmuneAgent.AnyPopped += OnPopped;
            try
            {
                yield return null;
                SpikeRam ram = player.GetComponent<SpikeRam>();
                SoftLock aim = player.GetComponent<SoftLock>();
                Assert.That(ram.TryRam(), Is.True);
                yield return WaitForHit(ram);

                Assert.That(n.IsPopped, Is.True);
                Assert.That(popped, Is.EqualTo(1));
                Assert.That(n.CanBeHit, Is.False);
                Assert.That(n.GetComponent<Collider>().enabled, Is.False, "gone from the world");
                aim.Refresh();
                Assert.That(aim.Target, Is.Null, "a popped cell can't be locked");

                yield return new WaitForSeconds(1.2f);
                Assert.That(n.IsPopped, Is.False, "a new one swam in");
                Assert.That(n.Health, Is.EqualTo(n.MaxHealth));
                Assert.That(Vector3.Distance(n.transform.position, new Vector3(0f, 0f, 4f)), Is.LessThan(0.5f), "at the old one's post");
                Assert.That(n.State, Is.EqualTo(ImmuneAgent.Mode.Patrol));
                Assert.That(n.GetComponent<Collider>().enabled, Is.True);
            }
            finally
            {
                ImmuneAgent.AnyPopped -= OnPopped;
            }

            void OnPopped(ImmuneAgent a) => popped++;
        }

        [UnityTest]
        public IEnumerator EachKindTakesItsOwnNumberOfHits()
        {
            Player(Vector3.zero);
            Neutrophil n = Agent<Neutrophil>(new Vector3(0f, 0f, 10f), Vector3.forward);
            Macrophage m = Agent<Macrophage>(new Vector3(10f, 0f, 10f), Vector3.forward);
            yield return null;
            Assert.That(n.MaxHealth, Is.EqualTo(6), "three clicks with the Wedge");
            Assert.That(m.MaxHealth, Is.EqualTo(12), "the macrophage is tough");
        }

        [UnityTest]
        public IEnumerator ADizzyCellCantSwallowYouAndThenComesForYou()
        {
            ImmuneTarget player = Player(Vector3.zero);
            Neutrophil n = Agent<Neutrophil>(new Vector3(0f, 0f, 30f), Vector3.forward);
            yield return new WaitForSeconds(Grace);
            Assert.That(player.CanBeCaught, Is.True);

            n.Place(new Vector3(0f, 0f, 1f), Vector3.back); // right on top of you
            n.TakeRam(0, Vector3.zero, 0f, 1f);
            yield return new WaitForSeconds(0.6f);
            Assert.That(n.IsStunned, Is.True);
            Assert.That(player.Plates.Current, Is.EqualTo(player.Plates.Max), "too dizzy to swallow you");

            player.GetComponent<SwimController>().Teleport(new Vector3(0f, 0f, -10f)); // out of reach for when it wakes
            yield return new WaitForSeconds(0.5f);
            Assert.That(n.IsStunned, Is.False);
            Assert.That(n.Awareness, Is.EqualTo(1f).Within(0.01f), "it knows who did that");
        }

        [UnityTest]
        public IEnumerator TheDashCarriesYouAndNothingCanTouchYouForASplitSecond()
        {
            ImmuneTarget player = Player(Vector3.zero);
            yield return new WaitForSeconds(Grace);
            Dash dash = player.GetComponent<Dash>();
            Assert.That(player.CanBeCaught, Is.True);

            Assert.That(dash.TryDash(Vector3.right), Is.True);
            Assert.That(dash.TryDash(Vector3.right), Is.False, "a short cooldown");
            Assert.That(player.CanBeCaught, Is.False, "untouchable");
            Assert.That(player.Plates.TakeHit(1, "test"), Is.False, "hits don't land");
            yield return new WaitForSeconds(0.35f);
            Assert.That(player.transform.position.x, Is.GreaterThan(2f), "it carried you");
            Assert.That(player.CanBeCaught, Is.True, "only for a split second");
            yield return new WaitForSeconds(0.8f);
            Assert.That(dash.IsReady, Is.True);
        }

        [UnityTest]
        public IEnumerator NoRamOrDashWhileSomethingHoldsYou()
        {
            ImmuneTarget player = Player(Vector3.zero);
            Agent<Neutrophil>(new Vector3(0f, 0f, 4f), Vector3.forward);
            var anchor = new GameObject("Anchor").transform;
            spawned.Add(anchor.gameObject);
            yield return null;
            player.GetComponent<SwimController>().HoldAt(anchor);
            Assert.That(player.GetComponent<SpikeRam>().TryRam(), Is.False);
            Assert.That(player.GetComponent<Dash>().TryDash(), Is.False);
        }

        [Test]
        public void TheMovesHaveTheirKeysAndClickNoLongerDocks()
        {
            InputActionAsset actions = InputSystem.actions;
            Assert.That(Paths(actions, "Player/Ram"), Does.Contain("<Mouse>/leftButton"));
            Assert.That(Paths(actions, "Player/Dash"), Does.Contain("<Keyboard>/leftShift"));
            Assert.That(Paths(actions, "Player/SwitchTarget"), Does.Contain("<Keyboard>/x"));
            Assert.That(Paths(actions, "Player/Dock"), Does.Not.Contain("<Mouse>/leftButton"), "left click is the ram now");
            Assert.That(Paths(actions, "Player/Dock"), Does.Contain("<Keyboard>/e"));
        }

        private static string[] Paths(InputActionAsset actions, string action) =>
            actions.FindAction(action, true).bindings.Select(b => b.path).ToArray();

        private static IEnumerator WaitForHit(SpikeRam ram)
        {
            float until = Time.time + 1f;
            while (ram.LastHit == null && Time.time < until) yield return new WaitForFixedUpdate();
            Assert.That(ram.LastHit, Is.Not.Null, "the ram landed");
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

        private T Agent<T>(Vector3 position, Vector3 facing) where T : ImmuneAgent
        {
            var go = new GameObject(typeof(T).Name);
            go.SetActive(false);
            go.AddComponent<Rigidbody>().isKinematic = true;
            go.AddComponent<SphereCollider>().radius = 0.7f;
            T a = go.AddComponent<T>();
            a.ConfigureBase(typeof(T).Name, null, 0.7f);
            a.Place(position, facing);
            go.SetActive(true);
            spawned.Add(go);
            return a;
        }
    }
}
