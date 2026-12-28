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
    /// Phase 29.1: the real kidneys, played with a gamepad. Their gate, the four filters at every size, and the whole way
    /// through, shrinking and swelling as each filter asks.
    /// </summary>
    public sealed class KidneyZoneTests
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
            SaveStore.Slot = "playmode-kidney-test";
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
        public IEnumerator TheGateNeedsTheLiverAndLevelThirteenAndBothGatesLeadBack()
        {
            GameSession session = null;
            yield return StartNewGame(s => session = s);
            session.SetOrganFinished(BodyAtlas.Lungs, true);
            session.SetOrganFinished(BodyAtlas.Heart, true);
            session.SetOrganFinished(BodyAtlas.Stomach, true);
            session.SetOrganFinished(BodyAtlas.Intestines, true);
            Experience.Gain(LevelMath.TotalFor(LevelMath.KidneysGateLevel), "test");
            session.Travel("Zone_Bloodstream", "from-liver");
            yield return UntilZone(session, "Zone_Bloodstream");
            ZoneGate gate = GameObject.Find("Gate: Kidneys").GetComponent<ZoneGate>();
            Assert.That(gate.IsOpen, Is.False, "the liver comes first");
            session.SetOrganFinished(BodyAtlas.Liver, true);
            Assert.That(gate.IsOpen, Is.True);
            yield return null;
            Assert.That(GoalLine.Current.Text, Does.Contain("kidneys"));

            foreach (string back in new[] { "Gate: Bloodstream", "Gate: Way Out" })
            {
                Swimmer().Teleport(gate.transform.position);
                yield return UntilZone(session, "Zone_Kidneys");
                Swimmer().Teleport(GameObject.Find(back).transform.position);
                yield return UntilZone(session, "Zone_Bloodstream");
                Vector3 mouth = GameObject.Find("Entrance: from the Kidneys").transform.position;
                Assert.That(Vector3.Distance(Swimmer().transform.position, mouth), Is.LessThan(4f), back);
                gate = GameObject.Find("Gate: Kidneys").GetComponent<ZoneGate>();
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator EachFilterStopsTheWrongSizeAndLetsTheRightOneThrough()
        {
            yield return IntoTheKidneys();
            var hud = Object.FindAnyObjectByType<Lysogenic.Dev.KidneyHud>();
            Assert.That(SizeFilter.Filters.Count, Is.EqualTo(4));
            var filters = new List<SizeFilter>(SizeFilter.Filters);
            foreach (SizeFilter filter in filters)
            {
                Size wrong = filter.Lets == Size.Small ? Size.Big : Size.Small;
                foreach (Size size in new[] { Size.Usual, wrong, filter.Lets })
                {
                    BodySize.Set(size);
                    Swimmer().Teleport(filter.transform.position - filter.transform.forward * 4f);
                    yield return null;
                    int before = filter.Passed;
                    bool said = false;
                    for (float t = 0f; t < 2.5f && filter.Passed == before; t += Time.deltaTime)
                    {
                        Aim(filter.transform.position + filter.transform.forward * 4f);
                        said |= hud.Showing != null;
                        yield return null;
                    }
                    Assert.That(filter.Passed > before, Is.EqualTo(size == filter.Lets), $"{filter.name}, {size}");
                    Assert.That(said, Is.EqualTo(size != filter.Lets), $"{filter.name}, {size}: it says what it wants");
                }
            }
            Send(Vector2.zero);
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator TheWholeWayThroughFollowingTheGoalLine()
        {
            GameSession session = null;
            yield return IntoTheKidneys(s => session = s);
            var visited = new List<string>();
            var trail = new System.Text.StringBuilder();
            float took = 0f, noted = -10f, pressed = -10f;
            int presses = 0;
            for (; session.ZoneName == "Zone_Kidneys" && took < 180f; took += Time.deltaTime)
            {
                if (session.State != GameSession.Mode.Playing) { yield return null; continue; }
                string id = GoalLine.Current.Id;
                if (id != null && (visited.Count == 0 || visited[visited.Count - 1] != id)) visited.Add(id);
                Vector3 at = Swimmer().transform.position, next = Ahead(session, at, GoalLine.Current.Target.Value);
                Aim(next);
                // At a filter it reads what to do and does it.
                SizeFilter filter = SizeFilter.Blocking(at);
                if (filter != null && took - pressed > 0.5f) { pressed = took; Press(); presses++; }
                if (took - noted > 4f) { noted = took; trail.Append($"{took:0}s {at} to {next}; "); }
                yield return null;
            }
            Send(Vector2.zero);
            string story = string.Join(", ", visited);
            if (session.ZoneName != "Zone_Kidneys") yield return UntilZone(session, "Zone_Bloodstream");
            Debug.Log($"[Lysogenic] Through the kidneys in {took:0} s: {story}. {trail}");
            Assert.That(session.ZoneName, Is.EqualTo("Zone_Bloodstream"), story);
            var order = new List<string>();
            foreach (KidneyPart part in System.Enum.GetValues(typeof(KidneyPart))) if (part < KidneyPart.CollectingDuct) order.Add("kidney-" + part);
            Assert.That(visited, Is.EqualTo(order), "every part once, in order");
            Assert.That(presses, Is.EqualTo(3), "small, big, small");
            Assert.That(BodySize.Now, Is.EqualTo(Size.Usual), "and back to your usual size outside");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator ThereIsNoGapInTheWallsAndASaveCarriesOnThere()
        {
            GameSession session = null;
            yield return IntoTheKidneys(s => session = s);
            var from = new List<(string, Vector3)>();
            foreach (JunctionChamber c in Object.FindObjectsByType<JunctionChamber>(FindObjectsSortMode.None)) from.Add((c.name, c.transform.position));
            foreach (ProceduralTube tube in Object.FindObjectsByType<ProceduralTube>(FindObjectsSortMode.None))
                for (float d = 1f; d < tube.Path.Length - 1f; d += 3f) from.Add(($"{tube.name} at {d:0} m", tube.Path.Evaluate(d).Position));
            Random.State was = Random.state;
            Random.InitState(29);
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

            Swimmer().Teleport(KidneyRoute.Current.Chamber(KidneyPart.RenalVein).transform.position);
            yield return new WaitForSeconds(0.3f);
            session.SaveNow();
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            session = GameSession.Current;
            session.Continue();
            yield return UntilZone(session, "Zone_Kidneys");
            Assert.That(BodyAtlas.ForZone(session.ZoneName).Id, Is.EqualTo(BodyAtlas.Kidneys));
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

        /// <summary>The spike-swap control, pressed with the stick still forward.</summary>
        private void Press() => InputSystem.QueueStateEvent(pad, new GamepadState(GamepadButton.DpadUp) { leftStick = Vector2.up });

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
            Assert.That(way.Count, Is.GreaterThan(0), "every part of the kidneys is joined up");
            return RouteMap.PointAlong(way, 6f);
        }

        private IEnumerator IntoTheKidneys(System.Action<GameSession> got = null)
        {
            map = null;
            GameSession session = null;
            yield return StartNewGame(s => session = s);
            session.SkipToKidneys();
            yield return UntilZone(session, "Zone_Kidneys");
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
