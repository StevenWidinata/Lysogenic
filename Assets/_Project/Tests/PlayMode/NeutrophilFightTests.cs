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
    /// Phase 14.3, the neutrophil fight: the warning, the lunge, the stall with its weak spot, and the perfect dodge,
    /// with the real player components in an empty room. No input is pressed.
    /// </summary>
    public sealed class NeutrophilFightTests
    {
        private const float Grace = 2.6f; // just past the 2.5 s you can't be caught after arriving

        private readonly List<Object> spawned = new();

        [TearDown]
        public void TearDown()
        {
            SlowMotion.End();
            foreach (Object o in spawned)
                if (o != null) Object.Destroy(o);
            spawned.Clear();
        }

        [UnityTest]
        public IEnumerator ItWarnsThenLungesThenStallsWithItsWeakSpotOpen()
        {
            ImmuneTarget player = Player(new Vector3(0f, 0f, 5f));
            yield return new WaitForSeconds(Grace);
            Neutrophil n = Agent(Vector3.zero, Vector3.forward);

            yield return WaitFor(() => n.IsWarning, 4f, "it warns first");
            Assert.That(n.WeakSpotOpen, Is.False);
            Assert.That(Vector3.Angle(n.LungeDirection, Vector3.forward), Is.LessThan(10f), "the line points at you");
            float warnedAt = Time.time;

            yield return WaitFor(() => n.IsLunging, 2f, "then it lunges");
            Assert.That(Time.time - warnedAt, Is.GreaterThanOrEqualTo(n.WarnTime - 0.05f), "after the whole warning");

            yield return WaitFor(() => n.IsWarning, 2f, "then it turns on you again (the chain: ChainFlowTests)");
            Assert.That(player.Plates.Current, Is.EqualTo(player.Plates.Max - 1), "the lunge knocked a plate off");
            Assert.That(n.WeakSpotOpen, Is.False);
            Assert.That(n.transform.position.z, Is.GreaterThan(5f), "it shot past you");
            yield return WaitFor(() => n.IsStalled, 6f, "and at the end of its chain it stalls");
            Assert.That(n.WeakSpotOpen, Is.True, "its nucleus is showing");
        }

        [UnityTest]
        public IEnumerator GettingOffTheLineMakesItMiss()
        {
            ImmuneTarget player = Player(new Vector3(0f, 0f, 5f));
            yield return new WaitForSeconds(Grace);
            Neutrophil n = Agent(Vector3.zero, Vector3.forward);
            yield return WaitFor(() => n.IsWarning && n.AimLocked, 5f, "the line is set");
            player.GetComponent<SwimController>().Teleport(new Vector3(4f, 0f, 5f)); // step aside
            yield return WaitFor(() => n.Slash == 2, 3f, "it went by and turned");
            Assert.That(player.Plates.Current, Is.EqualTo(player.Plates.Max), "it missed");
        }

        [UnityTest]
        public IEnumerator ARamOnTheWeakSpotDoesDoubleDamage()
        {
            ImmuneTarget player = Player(new Vector3(0f, 0f, 5f));
            yield return new WaitForSeconds(Grace);
            Neutrophil n = Agent(Vector3.zero, Vector3.forward);
            n.ConfigureFight(10, 60f);

            n.TakeRam(1, player.transform.position, 0f, 0f);
            Assert.That(n.Health, Is.EqualTo(9), "an ordinary hit");
            Assert.That(n.LastHitWeakSpot, Is.False);

            yield return WaitFor(() => n.IsStalled, 12f, "its chain is over and it stalled");
            n.TakeRam(1, player.transform.position, 0f, 0.1f);
            Assert.That(n.Health, Is.EqualTo(7), "the weak spot doubles it");
            Assert.That(n.LastHitWeakSpot, Is.True);
        }

        [UnityTest]
        public IEnumerator ADashAtTheEndOfTheWarningIsAPerfectDodge()
        {
            ImmuneTarget player = Player(new Vector3(0f, 0f, 5f));
            yield return new WaitForSeconds(Grace);
            Neutrophil n = Agent(Vector3.zero, Vector3.forward);
            Dash dash = player.GetComponent<Dash>();

            yield return WaitFor(() => n.IsWarning, 4f, "it warns");
            Assert.That(n.ThreatensPerfectDodge(player.transform.position), Is.False, "too early to be perfect");
            yield return WaitFor(() => n.IsWarning && n.ModeTime >= n.WarnTime - 0.2f, 2f, "the end of the warning");
            Assert.That(n.ThreatensPerfectDodge(player.transform.position), Is.True);

            Assert.That(dash.TryDash(Vector3.right), Is.True);
            Assert.That(dash.LastPerfectAt, Is.EqualTo(Time.time).Within(0.001f), "a perfect dodge");
            Assert.That(Time.timeScale, Is.LessThan(1f), "time slows");
            Assert.That(SlowMotion.Active, Is.True);

            yield return new WaitForSecondsRealtime(1.3f);
            Assert.That(Time.timeScale, Is.EqualTo(1f), "and comes back");
            Assert.That(SlowMotion.Active, Is.False);
            Assert.That(player.Plates.Current, Is.EqualTo(player.Plates.Max), "the lunge missed you");
        }

        [UnityTest]
        public IEnumerator AnEarlyDashIsJustADash()
        {
            ImmuneTarget player = Player(new Vector3(0f, 0f, 5f));
            yield return new WaitForSeconds(Grace);
            Neutrophil n = Agent(Vector3.zero, Vector3.forward);
            Dash dash = player.GetComponent<Dash>();
            yield return WaitFor(() => n.IsWarning, 4f, "it warns");
            Assert.That(dash.TryDash(Vector3.right), Is.True);
            Assert.That(dash.LastPerfectAt, Is.LessThan(0f));
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        [UnityTest]
        public IEnumerator RammingItDuringTheWarningStopsTheLunge()
        {
            ImmuneTarget player = Player(new Vector3(0f, 0f, 5f));
            yield return new WaitForSeconds(Grace);
            Neutrophil n = Agent(Vector3.zero, Vector3.forward);
            yield return WaitFor(() => n.IsWarning, 4f, "it warns");
            n.TakeRam(1, player.transform.position, 3f, 0.8f);
            float until = Time.time + 0.7f;
            bool lunged = false;
            while (Time.time < until) { lunged |= n.IsLunging; yield return null; }
            Assert.That(lunged, Is.False, "too dizzy to lunge");
            Assert.That(player.Plates.Current, Is.EqualTo(player.Plates.Max));
        }

        private static IEnumerator WaitFor(System.Func<bool> condition, float seconds, string what)
        {
            float until = Time.time + seconds;
            while (!condition() && Time.time < until) yield return null;
            Assert.That(condition(), Is.True, what);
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

        private Neutrophil Agent(Vector3 position, Vector3 facing)
        {
            var go = new GameObject("Neutrophil");
            go.SetActive(false);
            go.AddComponent<Rigidbody>().isKinematic = true;
            go.AddComponent<SphereCollider>().radius = 0.7f;
            Neutrophil a = go.AddComponent<Neutrophil>();
            a.ConfigureBase("Neutrophil", null, 0.7f);
            a.Place(position, facing);
            go.SetActive(true);
            spawned.Add(go);
            return a;
        }
    }
}
