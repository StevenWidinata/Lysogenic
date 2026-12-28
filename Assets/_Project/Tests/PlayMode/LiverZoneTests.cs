using System.Collections;
using System.Collections.Generic;
using Lysogenic.Audio;
using Lysogenic.Body;
using Lysogenic.Combat;
using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Immune;
using Lysogenic.Movement;
using Lysogenic.Progression;
using Lysogenic.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>
    /// Phase 28.1: the real liver, played with a gamepad. Its gate, being broken down for standing still, the gallbladder's
    /// shelter, and the whole way through.
    /// </summary>
    public sealed class LiverZoneTests
    {
        private string slotWas;
        private Gamepad pad;
        private InputSettings.BackgroundBehavior focusWas;

        [SetUp]
        public void SetUp()
        {
            Experience.Restore(0);
            Genome.Restore(0, new string[0]);
            PlayerSpecies.Restore(null, 0f);
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-liver-test";
            SaveStore.Delete();
            pad = InputSystem.AddDevice<Gamepad>();
            focusWas = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            InputSystem.RemoveDevice(pad);
            InputSystem.settings.backgroundBehavior = focusWas;
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            Experience.Restore(0);
            PlayerSpecies.Restore(null, 0f);
            yield return SceneReset.ToEmpty();
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheGateNeedsTheIntestinesAndLevelElevenAndBothGatesLeadBack()
        {
            GameSession session = null;
            yield return StartNewGame(s => session = s);
            session.SetOrganFinished(BodyAtlas.Lungs, true);
            session.SetOrganFinished(BodyAtlas.Heart, true);
            session.SetOrganFinished(BodyAtlas.Stomach, true);
            Experience.Gain(LevelMath.TotalFor(LevelMath.LiverGateLevel), "test");
            session.Travel("Zone_Bloodstream", "from-intestines");
            yield return UntilZone(session, "Zone_Bloodstream");
            ZoneGate gate = GameObject.Find("Gate: Liver").GetComponent<ZoneGate>();
            Assert.That(gate.IsOpen, Is.False, "the intestines come first");
            session.SetOrganFinished(BodyAtlas.Intestines, true);
            Assert.That(gate.IsOpen, Is.True);
            yield return null;
            Assert.That(GoalLine.Current.Text, Does.Contain("liver"));

            foreach (string back in new[] { "Gate: Bloodstream", "Gate: Way Out" })
            {
                Swimmer().Teleport(gate.transform.position);
                yield return UntilZone(session, "Zone_Liver");
                Swimmer().Teleport(GameObject.Find(back).transform.position);
                yield return UntilZone(session, "Zone_Bloodstream");
                Vector3 mouth = GameObject.Find("Entrance: from the Liver").transform.position;
                Assert.That(Vector3.Distance(Swimmer().transform.position, mouth), Is.LessThan(4f), back);
                gate = GameObject.Find("Gate: Liver").GetComponent<ZoneGate>();
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ItBreaksYouDownIfYouStopButNotIfYouKeepMovingOrRestInTheGallbladder()
        {
            yield return IntoTheLiver();
            var plates = Swimmer().GetComponent<Lysogenic.Combat.ShellPlates>();
            var hud = Object.FindAnyObjectByType<Lysogenic.Dev.LiverHud>();
            LiverRoute route = LiverRoute.Current;
            TubePath path = route.Tube(LiverPart.Sinusoids, Vector3.left * 20f).Path;
            yield return new WaitForSeconds(3f); // you arrive safe for a moment

            int full = plates.Current;
            bool said = false;
            Vector3 here = path.Evaluate(20f).Position;
            for (float t = 0f; t < DetoxMath.First + 1f && plates.Current == full; t += Time.deltaTime)
            {
                Swimmer().Teleport(here);
                yield return null;
                said |= hud.Showing != null;
            }
            Assert.That(plates.Current, Is.EqualTo(full - 1));
            Assert.That(plates.LastHitBy, Is.EqualTo(Detox.Source));
            Assert.That(said, Is.True, "it said so first");

            yield return new WaitForSeconds(2f);
            int left = plates.Current;
            for (float t = 0f; t < 12f; t += Time.deltaTime)
            {
                Swimmer().Teleport(path.Evaluate(10f + Mathf.PingPong(t * 1.5f, 20f)).Position);
                yield return null;
                Assert.That(Detox.Current.Hold, Is.EqualTo(0f), "a slow crawl is enough");
            }
            Vector3 bile = route.Chamber(LiverPart.Gallbladder).transform.position;
            for (float t = 0f; t < 9f; t += Time.deltaTime) { Swimmer().Teleport(bile); yield return null; }
            Assert.That(plates.Current, Is.GreaterThanOrEqualTo(left));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator YouHearItFizzWhileItBreaksYouDown()
        {
            yield return IntoTheLiver();
            var sounds = Object.FindAnyObjectByType<HeartbeatSound>();
            Assert.That(sounds.Where, Is.EqualTo(HeartbeatSound.Place.Liver));
            Assert.That(HeartMusic.Current.Theme, Is.EqualTo(MusicScore.Theme.Liver));
            Vector3 here = LiverRoute.Current.Tube(LiverPart.Sinusoids, Vector3.left * 20f).Path.Evaluate(20f).Position;
            float before = 1f, after = 0f;
            yield return new WaitForSeconds(3f);
            for (float t = 0f; t < 6.5f; t += Time.deltaTime)
            {
                Swimmer().Teleport(here);
                yield return null;
                if (t < 2.5f) before = sounds.Detoxing.volume; else after = Mathf.Max(after, sounds.Detoxing.volume);
            }
            Assert.That(before, Is.LessThan(0.02f));
            Assert.That(after, Is.GreaterThan(0.12f));
            Assert.That(sounds.Medicine.volume, Is.LessThan(0.01f), "no medicine yet");
            Assert.That(sounds.Bed.clip.name, Is.EqualTo("liver_bed_loop"));
            Assert.That(sounds.Bed.volume, Is.GreaterThan(0.1f));
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator TheWholeWayThroughFollowingTheGoalLine()
        {
            GameSession session = null;
            yield return IntoTheLiver(s => session = s);
            var visited = new List<string>();
            var trail = new System.Text.StringBuilder();
            float took = 0f, noted = -10f;
            for (; session.ZoneName == "Zone_Liver" && took < 180f; took += Time.deltaTime)
            {
                if (session.State != GameSession.Mode.Playing) { yield return null; continue; }
                string id = GoalLine.Current.Id;
                if (id != null && (visited.Count == 0 || visited[visited.Count - 1] != id)) visited.Add(id);
                Vector3 at = Swimmer().transform.position, next = Ahead(session, at, GoalLine.Current.Target.Value);
                Aim(next);
                if (took - noted > 4f) { noted = took; trail.Append($"{took:0}s {at} to {next}; "); }
                yield return null;
            }
            Send(Vector2.zero);
            string story = string.Join(", ", visited);
            if (session.ZoneName != "Zone_Liver") yield return UntilZone(session, "Zone_Bloodstream");
            Debug.Log($"[Lysogenic] Through the liver in {took:0} s: {story}. {trail}");
            Assert.That(session.ZoneName, Is.EqualTo("Zone_Bloodstream"), story);
            var order = new List<string>();
            foreach (LiverPart part in System.Enum.GetValues(typeof(LiverPart))) if (part != LiverPart.Gallbladder) order.Add("liver-" + part);
            Assert.That(visited, Is.EqualTo(order), "every part once, in order");
            Assert.That(ImmuneTarget.Current.Pops, Is.EqualTo(0), "and nothing breaks down someone who keeps moving");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator ThereIsNoGapInTheWallsAndASaveCarriesOnThere()
        {
            GameSession session = null;
            yield return IntoTheLiver(s => session = s);
            var from = new List<(string, Vector3)>();
            foreach (JunctionChamber c in Object.FindObjectsByType<JunctionChamber>(FindObjectsSortMode.None)) from.Add((c.name, c.transform.position));
            foreach (ProceduralTube tube in Object.FindObjectsByType<ProceduralTube>(FindObjectsSortMode.None))
                for (float d = 1f; d < tube.Path.Length - 1f; d += 3f) from.Add(($"{tube.name} at {d:0} m", tube.Path.Evaluate(d).Position));
            Random.State was = Random.state;
            Random.InitState(26);
            var gaps = new List<string>();
            foreach ((string name, Vector3 at) in from)
            {
                int missed = 0;
                for (int i = 0; i < 400; i++)
                    if (!Physics.Raycast(at, Random.onUnitSphere, 400f, ~0, QueryTriggerInteraction.Ignore)) missed++;
                if (missed > 0) gaps.Add($"{name}: {missed} of 400");
            }
            Random.state = was;
            Assert.That(gaps, Is.Empty, string.Join("; ", gaps));

            Swimmer().Teleport(LiverRoute.Current.Chamber(LiverPart.CentralVein).transform.position);
            yield return new WaitForSeconds(0.3f);
            session.SaveNow();
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            session = GameSession.Current;
            session.Continue();
            yield return UntilZone(session, "Zone_Liver");
            Assert.That(BodyAtlas.ForZone(session.ZoneName).Id, Is.EqualTo(BodyAtlas.Liver));
            Assert.That(session.CanRestartOrgan, Is.True);
        }

        // ---- Playing it ----

        private void Aim(Vector3 at)
        {
            var cam = Object.FindAnyObjectByType<Lysogenic.Cameras.ThirdPersonCamera>();
            Vector3 dir = at - Swimmer().transform.position;
            cam.RequestLook(dir);
            Send(Vector3.Angle(cam.transform.forward, dir) < 25f ? Vector2.up : Vector2.zero);
        }

        private void Send(Vector2 stick, bool dock = false)
        {
            var state = new GamepadState { leftStick = stick };
            if (dock) state.rightTrigger = 1f;
            InputSystem.QueueStateEvent(pad, state);
        }

        private RouteMap map;

        private Vector3 Ahead(GameSession session, Vector3 from, Vector3 to)
        {
            map ??= RouteMap.FromScene(SceneManager.GetSceneByName(session.ZoneName));
            List<Vector3> way = map.Route(from, to);
            Assert.That(way.Count, Is.GreaterThan(0), "every part of the liver is joined up");
            return RouteMap.PointAlong(way, 6f);
        }

        private IEnumerator IntoTheLiver(System.Action<GameSession> got = null)
        {
            map = null;
            GameSession session = null;
            yield return StartNewGame(s => session = s);
            session.SkipToLiver();
            yield return UntilZone(session, "Zone_Liver");
            GameObject immune = GameObject.Find("Immune Cells");
            if (immune != null) immune.SetActive(false);
            got?.Invoke(session);
        }

        private static IEnumerator StartNewGame(System.Action<GameSession> got)
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            yield return UntilZone(session, "Zone_Lungs");
            got(session);
        }

        private static IEnumerator UntilZone(GameSession session, string zone)
        {
            for (float t = 0f; (session.ZoneName != zone || session.State != GameSession.Mode.Playing) && t < 20f; t += Time.unscaledDeltaTime) yield return null;
            Assert.That(session.ZoneName, Is.EqualTo(zone));
            Assert.That(session.State, Is.EqualTo(GameSession.Mode.Playing));
            yield return null;
            yield return null;
        }

        private static SwimController Swimmer() => GameObject.FindWithTag("Player").GetComponent<SwimController>();
    }
}
