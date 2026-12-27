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
    /// Phase 27.1: the real intestines, played with a gamepad. Their gate, the squeeze that carries you on, gripping
    /// against it, going back the wrong way as each species, and the whole way through.
    /// </summary>
    public sealed class IntestinesZoneTests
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
            SaveStore.Slot = "playmode-intestines-test";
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
        public IEnumerator TheGateNeedsTheStomachAndLevelNineAndBothGatesLeadBack()
        {
            GameSession session = null;
            yield return StartNewGame(s => session = s);
            session.SetOrganFinished(BodyAtlas.Lungs, true);
            session.SetOrganFinished(BodyAtlas.Heart, true);
            Experience.Gain(LevelMath.TotalFor(LevelMath.IntestinesGateLevel), "test");
            session.Travel("Zone_Bloodstream", "from-stomach");
            yield return UntilZone(session, "Zone_Bloodstream");
            ZoneGate gate = GameObject.Find("Gate: Intestines").GetComponent<ZoneGate>();
            Assert.That(gate.IsOpen, Is.False, "the stomach comes first");
            session.SetOrganFinished(BodyAtlas.Stomach, true);
            Assert.That(gate.IsOpen, Is.True);
            yield return null;
            Assert.That(GoalLine.Current.Text, Does.Contain("intestines"));

            foreach (string back in new[] { "Gate: Bloodstream", "Gate: Way Out" })
            {
                Swimmer().Teleport(gate.transform.position);
                yield return UntilZone(session, "Zone_Intestines");
                Swimmer().Teleport(GameObject.Find(back).transform.position);
                yield return UntilZone(session, "Zone_Bloodstream");
                Vector3 mouth = GameObject.Find("Entrance: from the Intestines").transform.position;
                Assert.That(Vector3.Distance(Swimmer().transform.position, mouth), Is.LessThan(4f), back);
                gate = GameObject.Find("Gate: Intestines").GetComponent<ZoneGate>();
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator TheSqueezeCarriesADrifterOnAndACrawlerHoldsOn()
        {
            yield return IntoTheGut();
            TubePath path = GutRoute.Current.Tube(GutPart.Ascending).Path;
            Send(Vector2.zero);
            Swimmer().Teleport(path.Evaluate(20f).Position);
            float least = 20f;
            for (float t = 0f; t < 12f; t += Time.deltaTime)
            {
                yield return null;
                least = Mathf.Min(least, path.Nearest(Swimmer().transform.position).Distance);
            }
            float drifted = path.Nearest(Swimmer().transform.position).Distance - 20f;
            Assert.That(drifted, Is.GreaterThan(6f), "two rings went by");
            Assert.That(least, Is.GreaterThan(18.5f), "and never the wrong way");

            var crawler = Swimmer().GetComponent<CrawlController>();
            TubePath.Sample s = path.Evaluate(30f);
            Swimmer().Teleport(s.Position + s.Normal * (s.Radius - 0.7f));
            crawler.Grip(-s.Normal);
            yield return null;
            Assert.That(crawler.IsCrawling, Is.True);
            Vector3 held = Swimmer().transform.position;
            for (float t = 0f; t < 7f; t += Time.deltaTime) yield return null;
            Assert.That(Vector3.Distance(Swimmer().transform.position, held), Is.LessThan(1f), "gripping the wall, it goes past you");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator YouHearTheSqueezeOnlyWhileItHasHoldOfYou()
        {
            yield return IntoTheGut();
            var sounds = Object.FindAnyObjectByType<HeartbeatSound>();
            Assert.That(sounds.Where, Is.EqualTo(HeartbeatSound.Place.Intestines));
            Assert.That(HeartMusic.Current.Theme, Is.EqualTo(MusicScore.Theme.Intestines));
            TubePath path = GutRoute.Current.Tube(GutPart.Ascending).Path;
            float loudest = 0f, quietest = 1f;
            for (float t = 0f; t < 10f; t += Time.deltaTime)
            {
                Swimmer().Teleport(path.Evaluate(25f).Position);
                yield return null;
                if (t < 2f) continue;
                loudest = Mathf.Max(loudest, sounds.Squeeze.volume);
                quietest = Mathf.Min(quietest, sounds.Squeeze.volume);
            }
            Assert.That(sounds.Bed.clip.name, Is.EqualTo("gut_bed_loop"));
            Assert.That(sounds.Bed.volume, Is.GreaterThan(0.1f));
            Assert.That(loudest, Is.GreaterThan(0.12f), "as a ring goes by");
            Assert.That(quietest, Is.LessThan(0.02f), "still between two of them");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator YouCanStillGoBackAgainstIt([Values("virus", "shape-shifter", "bacterium")] string species)
        {
            GameSession session = null;
            yield return IntoTheGut(s => session = s);
            if (species != SpeciesCatalog.Virus) Assert.That(PlayerSpecies.Switch(species), Is.True, species);
            yield return null;
            TubePath path = GutRoute.Current.Tube(GutPart.Descending).Path;
            Swimmer().Teleport(path.Evaluate(50f).Position);
            float took = 0f, at = 50f;
            for (; at > 20f && took < 40f; took += Time.deltaTime)
            {
                Aim(path.Evaluate(Mathf.Max(0f, at - 6f)).Position);
                yield return null;
                at = path.Nearest(Swimmer().transform.position).Distance;
            }
            Send(Vector2.zero);
            Debug.Log($"[Lysogenic] {species} 30 m back against the squeeze in {took:0.0} s.");
            Assert.That(at, Is.LessThanOrEqualTo(20f), $"still {at:0} m along after {took:0} s");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator PhagesClearTheLocalsTheSquattersMoveInAndThatsSaved()
        {
            GameSession session = null;
            yield return IntoTheGut(s => session = s);
            var plates = Swimmer().GetComponent<Lysogenic.Combat.ShellPlates>();
            GutCrowd patch = GameObject.Find("Locals 1").GetComponent<GutCrowd>();
            Vector3 among = patch.transform.position + patch.transform.up * 2f;
            yield return new WaitForSeconds(3f); // you arrive safe for a moment

            // On your own: it costs a plate to hang about.
            int full = plates.Current;
            for (float t = 0f; t < 4f && plates.Current == full; t += Time.deltaTime) { Swimmer().Teleport(among); yield return null; }
            Assert.That(plates.Current, Is.EqualTo(full - 1));
            Assert.That(plates.LastHitBy, Is.EqualTo(GutCrowd.Source));
            Assert.That(patch.Holds, Is.EqualTo(GutCrowd.Side.Locals));

            // With a phage: swim up to it, and bring it.
            PhagePack pack = PhagePack.Current;
            Transform phage = GameObject.Find("Phage 1").transform;
            for (float t = 0f; t < 3f && pack.Following == 0; t += Time.deltaTime) { Swimmer().Teleport(phage.position); yield return null; }
            Assert.That(pack.Following, Is.EqualTo(1));
            Vector3 near = patch.transform.position + patch.transform.up * 7f;
            for (float t = 0f; t < 20f && patch.Holds == GutCrowd.Side.Locals; t += Time.deltaTime) { Swimmer().Teleport(near); yield return null; }
            Assert.That(patch.Holds, Is.EqualTo(GutCrowd.Side.Squatters), "eaten bare, then taken over");
            yield return null;
            Assert.That(pack.Following, Is.EqualTo(2), "one more came out than went in");
            for (float t = 0f; t < 5f && patch.Strength < 1f; t += Time.deltaTime) { Swimmer().Teleport(near); yield return null; }

            // Now it hides you, and nobody stings.
            int left = plates.Current;
            float open = ImmuneTarget.Current.Visibility;
            for (float t = 0f; t < 4f; t += Time.deltaTime) { Swimmer().Teleport(among); yield return null; }
            Assert.That(ImmuneTarget.Current.Visibility, Is.LessThan(open * 0.6f));
            Assert.That(plates.Current, Is.GreaterThanOrEqualTo(left));

            session.SaveNow();
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            session = GameSession.Current;
            session.Continue();
            yield return UntilZone(session, "Zone_Intestines");
            Assert.That(GameObject.Find("Locals 1").GetComponent<GutCrowd>().Holds, Is.EqualTo(GutCrowd.Side.Squatters), "and it stays theirs");
            Assert.That(GameObject.Find("Locals 2").GetComponent<GutCrowd>().Holds, Is.EqualTo(GutCrowd.Side.Locals));
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator TheWholeWayThroughFollowingTheGoalLine()
        {
            GameSession session = null;
            yield return IntoTheGut(s => session = s);
            var visited = new List<string>();
            var trail = new System.Text.StringBuilder();
            float took = 0f, noted = -10f;
            for (; session.ZoneName == "Zone_Intestines" && took < 180f; took += Time.deltaTime)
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
            if (session.ZoneName != "Zone_Intestines") yield return UntilZone(session, "Zone_Bloodstream");
            Debug.Log($"[Lysogenic] Through the intestines in {took:0} s: {story}. {trail}");
            Assert.That(session.ZoneName, Is.EqualTo("Zone_Bloodstream"), story);
            var order = new List<string>();
            foreach (GutPart part in System.Enum.GetValues(typeof(GutPart))) order.Add("gut-" + part);
            Assert.That(visited, Is.EqualTo(order), "every part once, in order");
            Assert.That(ImmuneTarget.Current.Pops, Is.EqualTo(0), "and the Locals don't pop someone who keeps moving");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator ThereIsNoGapInTheWallsAndASaveCarriesOnThere()
        {
            GameSession session = null;
            yield return IntoTheGut(s => session = s);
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

            Swimmer().Teleport(GutRoute.Current.Chamber(GutPart.Sigmoid).transform.position);
            yield return new WaitForSeconds(0.3f);
            session.SaveNow();
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            session = GameSession.Current;
            session.Continue();
            yield return UntilZone(session, "Zone_Intestines");
            Assert.That(BodyAtlas.ForZone(session.ZoneName).Id, Is.EqualTo(BodyAtlas.Intestines));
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
            Assert.That(way.Count, Is.GreaterThan(0), "every part of the intestines is joined up");
            return RouteMap.PointAlong(way, 6f);
        }

        private IEnumerator IntoTheGut(System.Action<GameSession> got = null)
        {
            map = null;
            GameSession session = null;
            yield return StartNewGame(s => session = s);
            session.SkipToIntestines();
            yield return UntilZone(session, "Zone_Intestines");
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
