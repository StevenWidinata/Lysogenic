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
    /// The immune cells' own combos (Phase 33.2) in a hand-built room: each kind's chain runs its whole course, and a
    /// perfect dodge or a block breaks it and leaves the cell open for longer. No input device is used.
    /// </summary>
    public sealed class ChainFlowTests
    {
        private const float Grace = 2.6f; // just past the 2.5 s you can't be caught after arriving

        private readonly List<Object> spawned = new();
        private BodyClock clock;

        [SetUp]
        public void SetUp()
        {
            var z = new GameObject("Test Zone");
            spawned.Add(z);
            Transform spawn = new GameObject("Test Spawn").transform;
            spawn.position = new Vector3(0f, 0f, -35f);
            spawned.Add(spawn.gameObject);
            z.AddComponent<Zone>().Configure("Test room", new Vector3(120f, 60f, 120f), spawn);
            var c = new GameObject("Test Clock");
            spawned.Add(c);
            clock = c.AddComponent<BodyClock>();
            clock.Configure(600f, daysForAStep: 1f);
        }

        [TearDown]
        public void TearDown()
        {
            SlowMotion.End();
            foreach (Object o in spawned)
                if (o != null) Object.Destroy(o);
            spawned.Clear();
        }

        // ---- The neutrophil: three slashes ----

        [UnityTest]
        public IEnumerator TheNeutrophilSlashesThreeTimesThenTires()
        {
            ImmuneTarget player = Player(new Vector3(0f, 0f, 5f));
            yield return new WaitForSeconds(Grace);
            Neutrophil n = Agent<Neutrophil>(Vector3.zero, Vector3.forward);
            float first = 0f;
            for (int i = 1; i <= ChainMath.Slashes; i++)
            {
                int which = i;
                yield return WaitFor(() => n.IsWarning && n.Slash == which && n.AimLocked, 6f, $"slash {i} is set");
                if (i == 1) first = n.WarnTime;
                else Assert.That(n.WarnTime, Is.LessThan(first), "the later ones come quicker");
                Assert.That(n.WeakSpotOpen, Is.False);
                StepAside(player, n, 4f);
                yield return WaitFor(() => n.IsLunging, 2f, $"slash {i}");
            }
            yield return WaitFor(() => n.IsStalled, 2f, "then it's tired");
            Assert.That(n.Slash, Is.EqualTo(3));
            Assert.That(n.WeakSpotOpen, Is.True);
            Assert.That(n.ChainBroken, Is.False, "you only stepped aside");
            Assert.That(player.Plates.Current, Is.EqualTo(player.Plates.Max), "all three missed");
        }

        [UnityTest]
        public IEnumerator OneChainCostsTwoPlatesAtMost()
        {
            ImmuneTarget player = Player(new Vector3(0f, 0f, 5f));
            yield return new WaitForSeconds(Grace);
            Neutrophil n = Agent<Neutrophil>(Vector3.zero, Vector3.forward);
            yield return WaitFor(() => n.IsStalled, 12f, "its chain is over");
            Assert.That(player.Plates.Current, Is.LessThan(player.Plates.Max));
            Assert.That(player.Plates.Current, Is.GreaterThanOrEqualTo(player.Plates.Max - ChainMath.MostLanded));
        }

        [UnityTest]
        public IEnumerator APerfectDodgeBreaksTheChainAndItIsOpenForLonger()
        {
            ImmuneTarget player = Player(new Vector3(0f, 0f, 5f));
            yield return new WaitForSeconds(Grace);
            Neutrophil n = Agent<Neutrophil>(Vector3.zero, Vector3.forward);
            yield return WaitFor(() => n.IsWarning && n.ModeTime >= n.WarnTime - 0.2f, 6f, "the end of the warning");
            Assert.That(player.GetComponent<Dash>().TryDash(Vector3.right), Is.True);
            Assert.That(n.ChainBroken, Is.True);
            yield return WaitFor(() => n.IsStalled, 3f, "it goes by and stalls");
            Assert.That(n.Slash, Is.EqualTo(1), "the other two never come");
            Assert.That(player.Plates.Current, Is.EqualTo(player.Plates.Max));
            float open = 0f;
            while (n.WeakSpotOpen && open < 6f) { open += Time.deltaTime; yield return null; }
            Assert.That(open, Is.EqualTo(ChainMath.Rest(1.8f, true)).Within(0.2f));
        }

        [UnityTest]
        public IEnumerator ABlockBreaksTheChain()
        {
            ImmuneTarget player = Player(new Vector3(0f, 0f, 5f));
            yield return new WaitForSeconds(Grace);
            Neutrophil n = Agent<Neutrophil>(Vector3.zero, Vector3.forward);
            Shield(player, n);
            yield return WaitFor(() => n.IsStalled, 6f, "it bounces off");
            Assert.That(player.LastBlockedAt, Is.GreaterThan(0f));
            Assert.That(n.ChainBroken, Is.True);
            Assert.That(n.Slash, Is.EqualTo(1));
            Assert.That(player.Plates.Current, Is.EqualTo(player.Plates.Max));
        }

        [UnityTest]
        public IEnumerator BonkingIntoAWallEndsTheChain()
        {
            ImmuneTarget player = Player(new Vector3(0f, 0f, 4f));
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = new Vector3(0f, 0f, 7f);
            wall.transform.localScale = new Vector3(20f, 20f, 1f);
            spawned.Add(wall);
            yield return new WaitForSeconds(Grace);
            Neutrophil n = Agent<Neutrophil>(Vector3.zero, Vector3.forward);
            yield return WaitFor(() => n.AimLocked, 6f, "the line is set");
            StepAside(player, n, 4f);
            yield return WaitFor(() => n.IsStalled, 2f, "into the wall");
            Assert.That(n.Slash, Is.EqualTo(1));
            Assert.That(n.WeakSpotOpen, Is.True);
        }

        // ---- The T cell: a feint, then the stab ----

        [UnityTest]
        public IEnumerator TheTCellFeintsThenStabs()
        {
            clock.Memory.Expose(ReceptorShape.Wedge, 0.6f);
            ImmuneTarget player = Player(new Vector3(0f, 0f, 4f));
            yield return new WaitForSeconds(Grace);
            TCell t = Agent<TCell>(Vector3.zero, Vector3.forward);
            yield return WaitFor(() => t.IsWarning, 6f, "it aims");
            Assert.That(t.IsFeinting, Is.True, "the first is a feint");
            bool locked = false, perfect = false;
            while (t.IsFeinting)
            {
                locked |= t.AimLocked;
                perfect |= t.ThreatensPerfectDodge(player.transform.position);
                yield return null;
            }
            Assert.That(locked, Is.False, "its line never turns thick");
            Assert.That(perfect, Is.False, "and there's nothing to dodge");
            Assert.That(player.Plates.Current, Is.EqualTo(player.Plates.Max), "it can't hit you");
            Assert.That(t.IsWarning, Is.True, "straight on to the real one");
            yield return WaitFor(() => t.AimLocked, 2f, "whose line does turn thick");
            yield return WaitFor(() => t.IsRecovering, 2f, "it stabs");
            Assert.That(player.Plates.Current, Is.EqualTo(player.Plates.Max - 2));
            Assert.That(t.WeakSpotOpen, Is.True);
        }

        // ---- The macrophage: a grab, then a slam ----

        [UnityTest]
        public IEnumerator TheMacrophageGrabsAndCaughtYouAreSwallowed()
        {
            ImmuneTarget player = Player(new Vector3(0f, 0f, 3.8f));
            yield return new WaitForSeconds(Grace);
            Macrophage m = Agent<Macrophage>(Vector3.zero, Vector3.forward);
            Alert(m, player);
            yield return WaitFor(() => m.IsWarning, 8f, "it draws back");
            Assert.That(m.IsSlamming, Is.False);
            yield return WaitFor(() => player.IsSwallowed, 2f, "it grabs you");
            Assert.That(m.State, Is.EqualTo(ImmuneAgent.Mode.Hold));
            Assert.That(player.Plates.Current, Is.EqualTo(player.Plates.Max));
        }

        [UnityTest]
        public IEnumerator MissingItsGrabItSlamsAndThenIsOpen()
        {
            ImmuneTarget player = Player(new Vector3(0f, 0f, 3.8f));
            yield return new WaitForSeconds(Grace);
            Macrophage m = Agent<Macrophage>(Vector3.zero, Vector3.forward);
            Alert(m, player);
            yield return WaitFor(() => m.AimLocked, 8f, "its way is set");
            StepAside(player, m, 3f);
            yield return WaitFor(() => m.IsWarning && m.IsSlamming, 2f, "it missed, and rears up");
            Assert.That(player.IsSwallowed, Is.False);
            Assert.That(m.WeakSpotOpen, Is.False);
            yield return WaitFor(() => m.IsRecovering, 3f, "it slammed");
            Assert.That(player.Plates.Current, Is.EqualTo(player.Plates.Max - 2), "close by, that hurts");
            Assert.That(m.WeakSpotOpen, Is.True, "its nucleus shows");
        }

        [UnityTest]
        public IEnumerator GettingClearOfTheSlamCostsNothing()
        {
            ImmuneTarget player = Player(new Vector3(0f, 0f, 3.8f));
            yield return new WaitForSeconds(Grace);
            Macrophage m = Agent<Macrophage>(Vector3.zero, Vector3.forward);
            Alert(m, player);
            yield return WaitFor(() => m.AimLocked, 8f, "its way is set");
            StepAside(player, m, 3f);
            yield return WaitFor(() => m.IsWarning && m.IsSlamming, 2f, "it rears up");
            player.GetComponent<SwimController>().Teleport(m.transform.position + Vector3.right * (m.SlamRadius + 1.5f));
            yield return WaitFor(() => m.IsRecovering, 3f, "it slammed");
            Assert.That(player.Plates.Current, Is.EqualTo(player.Plates.Max));
        }

        [UnityTest]
        public IEnumerator DodgingTheGrabAtTheLastMomentMeansNoSlam()
        {
            ImmuneTarget player = Player(new Vector3(0f, 0f, 3.8f));
            yield return new WaitForSeconds(Grace);
            Macrophage m = Agent<Macrophage>(Vector3.zero, Vector3.forward);
            Alert(m, player);
            yield return WaitFor(() => m.IsWarning && m.ModeTime >= m.WarnTime - 0.2f, 8f, "the end of its warning");
            Assert.That(player.GetComponent<Dash>().TryDash(Vector3.right), Is.True);
            Assert.That(m.ChainBroken, Is.True);
            bool slam = false;
            float t = 0f;
            while (!m.IsRecovering && t < 3f) { slam |= m.IsSlamming; t += Time.deltaTime; yield return null; }
            Assert.That(m.IsRecovering, Is.True);
            Assert.That(slam, Is.False);
            Assert.That(player.IsSwallowed, Is.False);
            Assert.That(player.Plates.Current, Is.EqualTo(player.Plates.Max));
        }

        [UnityTest]
        public IEnumerator ABlockedGrabLeavesItOpen()
        {
            ImmuneTarget player = Player(new Vector3(0f, 0f, 3.8f));
            yield return new WaitForSeconds(Grace);
            Macrophage m = Agent<Macrophage>(Vector3.zero, Vector3.forward);
            Alert(m, player);
            Shield(player, m);
            yield return WaitFor(() => m.IsRecovering, 8f, "it bounces off");
            Assert.That(m.ChainBroken, Is.True);
            Assert.That(player.IsSwallowed, Is.False);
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

        /// <summary>
        /// It knows you're there and comes for you. Left to notice you by itself it might not: you hold still in these tests,
        /// and holding still hides you.
        /// </summary>
        private static void Alert(ImmuneAgent a, ImmuneTarget player) => a.TakeRam(0, player.transform.position, 0f, 0.05f);

        private static IEnumerator WaitFor(System.Func<bool> done, float seconds, string what)
        {
            float t = 0f;
            var story = new System.Text.StringBuilder();
            ImmuneAgent.Mode? last = null;
            while (!done() && t < seconds)
            {
                foreach (ImmuneAgent a in ImmuneAgent.All)
                    if (a.State != last) { last = a.State; story.Append($" {t:0.00}:{a.State}{(a.SeesPlayer ? "" : "(blind)")}@{a.transform.position}"); }
                t += Time.deltaTime;
                yield return null;
            }
            Assert.That(done(), Is.True, $"{what} |{story}");
        }

        /// <summary>Out of the way of the line it has just set.</summary>
        private static void StepAside(ImmuneTarget player, ImmuneAgent from, float metres)
        {
            Vector3 side = Vector3.Cross(Vector3.up, from.AttackDirection).normalized;
            if (side.sqrMagnitude < 0.5f) side = Vector3.right;
            player.GetComponent<SwimController>().Teleport(player.transform.position + side * metres);
        }

        /// <summary>A slime shield held up at <paramref name="at"/>.</summary>
        private void Shield(ImmuneTarget player, ImmuneAgent at)
        {
            var facing = new GameObject("Test Facing");
            spawned.Add(facing);
            facing.transform.rotation = Quaternion.LookRotation(at.transform.position - player.transform.position);
            player.RaiseShield(20f, facing.transform);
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
            go.AddComponent<Dash>();
            var target = go.AddComponent<ImmuneTarget>();
            go.SetActive(true);
            spawned.Add(go);
            return target;
        }
    }
}
