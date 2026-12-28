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
    /// Phase 30.1: the real brain, played with a gamepad. Its gate, a ride on every signal, and the whole way through.
    /// </summary>
    public sealed class BrainZoneTests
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
            SaveStore.Slot = "playmode-brain-test";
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
        public IEnumerator TheGateNeedsTheKidneysAndLevelFifteenAndBothGatesLeadBack()
        {
            GameSession session = null;
            yield return StartNewGame(s => session = s);
            session.SetOrganFinished(BodyAtlas.Lungs, true);
            session.SetOrganFinished(BodyAtlas.Heart, true);
            session.SetOrganFinished(BodyAtlas.Stomach, true);
            session.SetOrganFinished(BodyAtlas.Intestines, true);
            session.SetOrganFinished(BodyAtlas.Liver, true);
            Experience.Gain(LevelMath.TotalFor(LevelMath.BrainGateLevel), "test");
            session.Travel("Zone_Bloodstream", "from-kidneys");
            yield return UntilZone(session, "Zone_Bloodstream");
            ZoneGate gate = GameObject.Find("Gate: Brain").GetComponent<ZoneGate>();
            Assert.That(gate.IsOpen, Is.False, "the kidneys come first");
            session.SetOrganFinished(BodyAtlas.Kidneys, true);
            Assert.That(gate.IsOpen, Is.True);
            yield return null;
            Assert.That(GoalLine.Current.Text, Does.Contain("brain"));

            foreach (string back in new[] { "Gate: Bloodstream", "Gate: Way Out" })
            {
                Swimmer().Teleport(gate.transform.position);
                yield return UntilZone(session, "Zone_Brain");
                Swimmer().Teleport(GameObject.Find(back).transform.position);
                yield return UntilZone(session, "Zone_Bloodstream");
                Vector3 mouth = GameObject.Find("Entrance: from the Brain").transform.position;
                Assert.That(Vector3.Distance(Swimmer().transform.position, mouth), Is.LessThan(4f), back);
                gate = GameObject.Find("Gate: Brain").GetComponent<ZoneGate>();
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator EverySignalCarriesYouTheWholeWayMuchFasterThanSwimming()
        {
            yield return IntoTheBrain();
            var hud = Object.FindAnyObjectByType<Lysogenic.Dev.BrainHud>();
            Assert.That(NerveSignal.Signals.Count, Is.EqualTo(4));
            foreach (NerveSignal signal in new List<NerveSignal>(NerveSignal.Signals))
            {
                float length = signal.Nerve.Path.Length;
                for (float t = 0f; signal.State != NerveSignal.Phase.Resting && t < 12f; t += Time.deltaTime) yield return null;
                float seen = ImmuneTarget.Current.Visibility;
                Swimmer().Teleport(signal.Nerve.Path.Evaluate(0f).Position);
                for (float t = 0f; hud.Showing == null && t < 3f; t += Time.deltaTime) yield return null;
                Assert.That(hud.Showing, Is.Not.Null, $"{signal.name}: it says there's one to grab");
                Send(Vector2.zero, dock: true);
                yield return null;
                yield return null;
                Send(Vector2.zero);
                Assert.That(Swimmer().Riding, Is.EqualTo(signal.Ride), signal.name);
                Assert.That(ImmuneTarget.Current.Visibility, Is.LessThan(seen * 0.5f), "hidden in its light");
                float took = 0f;
                for (; Swimmer().Riding != null && took < 12f; took += Time.deltaTime) yield return null;
                float reached = signal.Nerve.Path.Nearest(Swimmer().transform.position).Distance;
                Debug.Log($"[Lysogenic] {signal.name}: {length:0} m in {took:0.0} s, let go at {reached:0} m going {Swimmer().Velocity.magnitude:0} m/s");
                Assert.That(reached, Is.GreaterThan(length - NerveSignal.LetGo - 2f), signal.name);
                Assert.That(took, Is.LessThan(length / Swimmer().TopSpeed * 0.8f), $"{signal.name}: worth catching");
                yield return new WaitForSeconds(1.5f);
                Assert.That(Swimmer().Riding, Is.Null, "and it doesn't take you back");
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator YouHearTheBrainAndTheSignalYouRide()
        {
            yield return IntoTheBrain();
            var sounds = Object.FindAnyObjectByType<Lysogenic.Body.HeartbeatSound>();
            for (float t = 0f; (sounds.Bed.clip == null || sounds.Bed.clip.name != "brain_bed_loop") && t < 4f; t += Time.deltaTime) yield return null;
            Assert.That(sounds.Bed.clip.name, Is.EqualTo("brain_bed_loop"));
            Assert.That(Lysogenic.Audio.HeartMusic.Current.Theme, Is.EqualTo(Lysogenic.Audio.MusicScore.Theme.Brain));
            NerveSignal signal = NerveSignal.Signals[0];
            for (float t = 0f; signal.State != NerveSignal.Phase.Resting && t < 12f; t += Time.deltaTime) yield return null;
            Swimmer().Teleport(signal.Nerve.Path.Evaluate(0f).Position);
            for (float t = 0f; signal.State != NerveSignal.Phase.Building && t < 3f; t += Time.deltaTime) yield return null;
            float quiet = sounds.Signal.volume;
            yield return new WaitForSeconds(0.3f);
            Send(Vector2.zero, dock: true);
            yield return null;
            yield return null;
            Send(Vector2.zero);
            float loudest = 0f;
            for (float t = 0f; t < 5f; t += Time.deltaTime) { loudest = Mathf.Max(loudest, sounds.Signal.volume); yield return null; }
            Assert.That(loudest, Is.GreaterThan(quiet + 0.1f), "a rush all round you");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator OneGoingByShovesYouTheWayItsGoing()
        {
            yield return IntoTheBrain();
            NerveSignal signal = NerveSignal.Signals[0];
            TubePath path = signal.Nerve.Path;
            for (float t = 0f; signal.State != NerveSignal.Phase.Building && t < 12f; t += Time.deltaTime) yield return null;
            float middle = path.Length * 0.5f;
            Swimmer().Teleport(path.Evaluate(middle).Position);
            for (float t = 0f; signal.State != NerveSignal.Phase.Resting && t < 12f; t += Time.deltaTime) yield return null;
            Assert.That(path.Nearest(Swimmer().transform.position).Distance, Is.GreaterThan(middle + 0.3f));
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator TheWholeWayThroughFollowingTheGoalLine()
        {
            GameSession session = null;
            yield return IntoTheBrain(s => session = s);
            var visited = new List<string>();
            var trail = new System.Text.StringBuilder();
            float took = 0f, noted = -10f;
            for (; session.ZoneName == "Zone_Brain" && took < 180f; took += Time.deltaTime)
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
            if (session.ZoneName != "Zone_Brain") yield return UntilZone(session, "Zone_Bloodstream");
            Debug.Log($"[Lysogenic] Through the brain in {took:0} s: {story}. {trail}");
            Assert.That(session.ZoneName, Is.EqualTo("Zone_Bloodstream"), story);
            var order = new List<string>();
            foreach (BrainPart part in System.Enum.GetValues(typeof(BrainPart))) if (part <= BrainPart.Sinus) order.Add("brain-" + part);
            Assert.That(visited, Is.EqualTo(order), "every part once, in order");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator ThereIsNoGapInTheWallsAndASaveCarriesOnThere()
        {
            GameSession session = null;
            yield return IntoTheBrain(s => session = s);
            var from = new List<(string, Vector3)>();
            foreach (JunctionChamber c in Object.FindObjectsByType<JunctionChamber>(FindObjectsSortMode.None)) from.Add((c.name, c.transform.position));
            foreach (ProceduralTube tube in Object.FindObjectsByType<ProceduralTube>(FindObjectsSortMode.None))
                for (float d = 1f; d < tube.Path.Length - 1f; d += 3f) from.Add(($"{tube.name} at {d:0} m", tube.Path.Evaluate(d).Position));
            Random.State was = Random.state;
            Random.InitState(30);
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

            Swimmer().Teleport(BrainRoute.Current.Chamber(BrainPart.Sinus).transform.position);
            yield return new WaitForSeconds(0.3f);
            session.SaveNow();
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            session = GameSession.Current;
            session.Continue();
            yield return UntilZone(session, "Zone_Brain");
            Assert.That(BodyAtlas.ForZone(session.ZoneName).Id, Is.EqualTo(BodyAtlas.Brain));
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
            Assert.That(way.Count, Is.GreaterThan(0), "every part of the brain is joined up");
            return RouteMap.PointAlong(way, 6f);
        }

        private IEnumerator IntoTheBrain(System.Action<GameSession> got = null)
        {
            map = null;
            GameSession session = null;
            yield return StartNewGame(s => session = s);
            session.SkipToBrain();
            yield return UntilZone(session, "Zone_Brain");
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
