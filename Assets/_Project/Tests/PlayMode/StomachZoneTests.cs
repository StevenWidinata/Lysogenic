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
    /// Phase 26.1: the real stomach, played with a gamepad. Its gate, the acid's burn and what keeps it off you, riding a
    /// crumb up, the squeeze, getting out of the antrum in time as each species, and the whole way round.
    /// </summary>
    public sealed class StomachZoneTests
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
            SaveStore.Slot = "playmode-stomach-test";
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
        public IEnumerator TheGateNeedsTheHeartAndLevelSevenAndBothGatesLeadBack()
        {
            GameSession session = null;
            yield return StartNewGame(s => session = s);
            session.SetOrganFinished(BodyAtlas.Lungs, true);
            Experience.Gain(LevelMath.TotalFor(LevelMath.StomachGateLevel), "test");
            session.Travel("Zone_Bloodstream", "from-heart");
            yield return UntilZone(session, "Zone_Bloodstream");
            ZoneGate gate = GameObject.Find("Gate: Stomach").GetComponent<ZoneGate>();
            Assert.That(gate.IsOpen, Is.False, "the heart comes first");
            session.SetOrganFinished(BodyAtlas.Heart, true);
            Assert.That(gate.IsOpen, Is.True);
            yield return null;
            Assert.That(GoalLine.Current.Text, Does.Contain("stomach"));

            foreach (string back in new[] { "Gate: Bloodstream", "Gate: Way Out" })
            {
                Swimmer().Teleport(gate.transform.position);
                yield return UntilZone(session, "Zone_Stomach");
                Assert.That(Swimmer().transform.position.y, Is.GreaterThan(AcidTide.Current.High + 3f), "you come in on the dry side");
                Assert.That(StomachRoute.Current.PartAt(Swimmer().transform.position), Is.EqualTo(StomachPart.Body));
                Swimmer().Teleport(GameObject.Find(back).transform.position);
                yield return UntilZone(session, "Zone_Bloodstream");
                gate = GameObject.Find("Gate: Stomach").GetComponent<ZoneGate>();
                Assert.That(Vector3.Distance(Swimmer().transform.position, gate.transform.position), Is.LessThan(15f), back);
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheAcidBurnsPlatesOffButNotUnderMucusOrAboveIt()
        {
            yield return IntoTheStomach();
            AcidTide acid = AcidTide.Current;
            var plates = Swimmer().GetComponent<ShellPlates>();
            acid.SkipTo(AcidMath.Stage.High);
            int full = plates.Current;

            // Out in it: nothing for a moment, then a plate.
            Swimmer().Teleport(StomachRoute.Current.Chamber(StomachPart.Antrum).transform.position);
            yield return new WaitForSeconds(0.8f);
            Assert.That(acid.Burning, Is.True);
            Assert.That(plates.Current, Is.EqualTo(full), "a dip costs nothing");
            Assert.That(GoalLine.Current.Id, Is.EqualTo("acid"));
            yield return new WaitForSeconds(1.1f);
            for (float t = 0f; plates.Current == full && t < 2f; t += Time.deltaTime) yield return null;
            Assert.That(plates.Current, Is.EqualTo(full - 1), "once you can be hurt at all (you arrive safe for a moment)");
            Assert.That(plates.LastHitBy, Is.EqualTo(AcidTide.Source));

            // Under a coat of mucus: nothing more, for as long as it stays up.
            foreach (MucusCoat coat in MucusCoat.All)
            {
                // The two in the Grumbler's room are for its acid (26.3), higher up than this ever gets.
                if (coat.name.Contains("Grumbler")) continue;
                acid.SkipTo(AcidMath.Stage.High);
                Swimmer().Teleport(coat.transform.position + coat.transform.up * 1.2f);
                Swimmer().GetComponent<CrawlController>().Grip(coat.transform.up);
                int before = plates.Current;
                for (float t = 0f; t < 2.2f; t += Time.deltaTime)
                {
                    yield return null;
                    Assert.That(plates.Current, Is.GreaterThanOrEqualTo(before), coat.name);
                }
                Assert.That(acid.Sheltered, Is.True, $"{coat.name} is deep enough to need it, and covers you");
            }

            // Above it.
            acid.SkipTo(AcidMath.Stage.High);
            Swimmer().Teleport(StomachRoute.Current.Chamber(StomachPart.Fundus).transform.position);
            yield return new WaitForSeconds(0.2f);
            Assert.That(acid.Burning || acid.Sheltered, Is.False);
            Assert.That(GoalLine.Current.Id, Is.EqualTo("stomach-Fundus"));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ItGurglesGrowlsAndFizzes()
        {
            GameSession session = null;
            yield return IntoTheStomach(s => session = s);
            var sounds = Object.FindAnyObjectByType<HeartbeatSound>();
            AcidTide acid = AcidTide.Current;
            Vector3 dry = StomachRoute.Current.Chamber(StomachPart.Fundus).transform.position;
            for (float t = 0f; t < 3f; t += Time.deltaTime) { Swimmer().Teleport(dry); yield return null; }
            Assert.That(sounds.Where, Is.EqualTo(HeartbeatSound.Place.Stomach));
            Assert.That(sounds.Bed.clip.name, Is.EqualTo("stomach_bed_loop"));
            Assert.That(sounds.Bed.volume, Is.GreaterThan(0.1f));
            Assert.That(sounds.Fizz.volume, Is.LessThan(0.01f), "no acid near the top");
            Assert.That(HeartMusic.Current.Theme, Is.EqualTo(MusicScore.Theme.Stomach));

            bool growled = false;
            acid.Growled += () => growled = Sound.Last == Sfx.StomachGrowl;
            acid.SkipTo(AcidMath.Stage.Rising, -AcidMath.WarnSeconds - 0.1f);
            for (float t = 0f; !growled && t < 2f; t += Time.deltaTime) yield return null;
            Assert.That(growled, Is.True, "a growl of its own before the acid comes");

            acid.SkipTo(AcidMath.Stage.Low);
            Vector3 antrum = StomachRoute.Current.Chamber(StomachPart.Antrum).transform.position;
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                Swimmer().Teleport(new Vector3(antrum.x, acid.Level + 2f, antrum.z));
                yield return null;
            }
            Assert.That(sounds.Fizz.volume, Is.GreaterThan(0.15f), "2 m over it you hear it");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator InTheLesserCurveTheArrowOnlyEverPointsUpIt()
        {
            GameSession session = null;
            yield return IntoTheStomach(s => session = s);
            StomachRoute route = StomachRoute.Current;
            TubePath curve = route.LesserCurve.Path;
            for (float d = 0.5f; d < curve.Length - 8f; d += 2f)
            {
                TubePath.Sample s = curve.Evaluate(d);
                Vector3 at = s.Position + s.Normal * 1.5f;
                if (route.PartAt(at) != StomachPart.LesserCurve) continue;
                Vector3 next = Ahead(session, at, route.NextFrom(StomachPart.LesserCurve, at));
                Assert.That(curve.Nearest(next).Distance, Is.GreaterThan(d + 2f), $"{d:0.0} m up it");
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator StayingInItPopsYouAndYouComeBackDry()
        {
            yield return IntoTheStomach();
            AcidTide acid = AcidTide.Current;
            ImmuneTarget you = ImmuneTarget.Current;
            foreach (RestingCell cell in RestingCell.All)
                Assert.That(cell.ExitPoint.y, Is.GreaterThan(acid.High + 1f), $"{cell.DisplayName}: never back into the acid");
            Assert.That(Lysogenic.Infection.Zone.At(you.transform.position).SpawnPoint.position.y, Is.GreaterThan(acid.High + 1f));
            int pops = you.Pops;
            float t = 0f;
            for (; you.Pops == pops && t < 25f; t += Time.deltaTime)
            {
                if (acid.Stage != AcidMath.Stage.High) acid.SkipTo(AcidMath.Stage.High);
                if (t == 0f) Swimmer().Teleport(StomachRoute.Current.Chamber(StomachPart.Pylorus).transform.position);
                yield return null;
            }
            Debug.Log($"[Lysogenic] Popped by the acid after {t:0.0} s.");
            Assert.That(t, Is.InRange(6f, 14f), "long enough to get out, short enough to matter");
            yield return new WaitForSeconds(0.5f);
            Assert.That(you.transform.position.y, Is.GreaterThan(acid.High));
            Assert.That(acid.Burning, Is.False);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator ACrumbCarriesYouUpDry([Values("Crumb 1", "Crumb 2", "Crumb 3")] string name)
        {
            yield return IntoTheStomach();
            AcidTide acid = AcidTide.Current;
            GameObject crumb = GameObject.Find(name);
            acid.SkipTo(AcidMath.Stage.Rising);
            yield return new WaitForSeconds(0.2f);
            var ride = crumb.GetComponent<Rideable>();
            Swimmer().Teleport(ride.LatchPoint);
            yield return null;
            yield return null;
            Send(Vector2.zero, dock: true);
            yield return null;
            yield return null;
            Send(Vector2.zero);
            yield return null;
            Assert.That(Swimmer().Riding, Is.SameAs(ride));
            var plates = Swimmer().GetComponent<ShellPlates>();
            int full = plates.Current;
            float bottom = crumb.transform.position.y;
            while (acid.Stage != AcidMath.Stage.High)
            {
                yield return new WaitForFixedUpdate();
                Assert.That(acid.Burning, Is.False, $"dry all the way, at {crumb.transform.position}");
                // The way up is clear: no wall within the crumb's own width.
                foreach (Collider c in Physics.OverlapSphere(crumb.transform.position, 1.2f, ~0, QueryTriggerInteraction.Ignore))
                    Assert.That(c.GetComponent<CrawlSurface>(), Is.Null, $"{name} scrapes {c.name} at {crumb.transform.position}");
            }
            yield return new WaitForSeconds(0.3f);
            Assert.That(plates.Current, Is.EqualTo(full));
            Assert.That(crumb.transform.position.y, Is.GreaterThan(bottom + 5f).And.EqualTo(acid.High).Within(0.5f));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator TheSqueezePushesASwimmerDownAndACrawlerHoldsOn()
        {
            yield return IntoTheStomach();
            Transform antrum = StomachRoute.Current.Chamber(StomachPart.Body).transform;
            foreach (bool grip in new[] { false, true })
            {
                while (AcidTide.Current.Squeeze > 0f) yield return null;
                float t = 0f;
                Vector3 wall = new Vector3(0.75f, 0.3f, -0.6f).normalized;
                Vector3 at = antrum.position + (grip ? wall * 16.4f : Vector3.up * 6f);
                while (AcidTide.Current.Squeeze <= 0f && t < 25f) { t += Time.deltaTime; yield return null; }
                Swimmer().Teleport(at);
                yield return null;
                if (grip) Swimmer().GetComponent<CrawlController>().Grip(-wall);
                yield return new WaitForSeconds(0.3f);
                float y = Swimmer().transform.position.y;
                yield return new WaitForSeconds(2.5f);
                float fell = y - Swimmer().transform.position.y;
                Debug.Log($"[Lysogenic] The squeeze moved a {(grip ? "crawler" : "swimmer")} {fell:0.0} m down.");
                if (grip) Assert.That(fell, Is.LessThan(0.3f));
                else Assert.That(fell, Is.InRange(1.5f, 9f));
            }
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator FromTheBottomTheGrowlIsWarningEnough(
            [Values(SpeciesCatalog.Virus, SpeciesCatalog.ShapeShifter, SpeciesCatalog.Bacterium)] string species,
            [Values(StomachPart.Antrum, StomachPart.Pylorus)] StomachPart from)
        {
            GameSession session = null;
            yield return IntoTheStomach(s => session = s);
            if (species != SpeciesCatalog.Virus) Assert.That(PlayerSpecies.Switch(species), Is.True, species);
            AcidTide acid = AcidTide.Current;
            JunctionChamber room = StomachRoute.Current.Chamber(from);
            // As low as you can wait without standing in what's left of the acid.
            Vector3 bottom = room.transform.position + Vector3.down * (room.Radius - 2f);
            bottom.y = Mathf.Max(bottom.y, acid.Low + 1f);
            Swimmer().Teleport(bottom);
            var plates = Swimmer().GetComponent<ShellPlates>();
            int full = plates.Current;
            // It growls: one second to take that in, then up and out.
            acid.SkipTo(AcidMath.Stage.Low, AcidMath.LowSeconds - AcidMath.WarnSeconds - 2f);
            bool growled = false;
            acid.Growled += () => growled = true;
            for (float t = 0f; !growled && t < 40f; t += Time.deltaTime) yield return null;
            Swimmer().Teleport(bottom);
            yield return new WaitForSeconds(1f);
            Vector3 top = StomachRoute.Current.Chamber(from == StomachPart.Antrum ? StomachPart.Body : StomachPart.Fundus).transform.position;
            float took = 0f, noted = -10f;
            var trail = new System.Text.StringBuilder();
            for (; Swimmer().transform.position.y < acid.High + 1f && took < 30f; took += Time.deltaTime)
            {
                Aim(Ahead(session, Swimmer().transform.position, top));
                if (took - noted > 1f) { noted = took; trail.Append($"{took:0}s {Swimmer().transform.position} acid {acid.Level:0}; "); }
                yield return null;
            }
            Debug.Log($"[Lysogenic] {species} out of the {from} in {took:0.0} s, {full - plates.Current} plates lost. {trail}");
            Assert.That(took, Is.LessThan(30f));
            Assert.That(plates.Current, Is.EqualTo(full), "nobody who leaves on the growl gets burnt");
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator TheWholeWayRoundFollowingTheGoalLine()
        {
            GameSession session = null;
            yield return IntoTheStomach(s => session = s);
            var visited = new List<string>();
            var trail = new System.Text.StringBuilder();
            float took = 0f, noted = -10f;
            for (; session.ZoneName == "Zone_Stomach" && took < 150f; took += Time.deltaTime)
            {
                if (session.State != GameSession.Mode.Playing) { yield return null; continue; }
                string id = GoalLine.Current.Id;
                if (id != null && (visited.Count == 0 || visited[visited.Count - 1] != id)) visited.Add(id);
                if (GoalLine.Current.Target.HasValue)
                {
                    Vector3 at = Swimmer().transform.position, next = Ahead(session, at, GoalLine.Current.Target.Value);
                    Aim(next);
                    if (took - noted > 4f) { noted = took; trail.Append($"{took:0}s {at} to {next}; "); }
                }
                else Send(Vector2.zero);
                yield return null;
            }
            Send(Vector2.zero);
            string story = string.Join(", ", visited);
            if (session.ZoneName != "Zone_Stomach") yield return UntilZone(session, "Zone_Bloodstream");
            Debug.Log($"[Lysogenic] Round the stomach in {took:0} s: {story}. {trail}");
            Assert.That(session.ZoneName, Is.EqualTo("Zone_Bloodstream"), story);
            foreach (StomachPart part in System.Enum.GetValues(typeof(StomachPart))) Assert.That(visited, Does.Contain("stomach-" + part), story);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator ThereIsNoGapInTheWallsAndASaveCarriesOnThere()
        {
            GameSession session = null;
            yield return IntoTheStomach(s => session = s);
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

            Swimmer().Teleport(StomachRoute.Current.Chamber(StomachPart.Fundus).transform.position);
            yield return new WaitForSeconds(0.3f);
            session.SaveNow();
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            session = GameSession.Current;
            session.Continue();
            yield return UntilZone(session, "Zone_Stomach");
            Assert.That(BodyAtlas.ForZone(session.ZoneName).Id, Is.EqualTo(BodyAtlas.Stomach));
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
            Assert.That(way.Count, Is.GreaterThan(0), "every part of the stomach is joined up");
            return RouteMap.PointAlong(way, 6f);
        }

        private IEnumerator IntoTheStomach(System.Action<GameSession> got = null)
        {
            map = null;
            GameSession session = null;
            yield return StartNewGame(s => session = s);
            session.SkipToStomach();
            yield return UntilZone(session, "Zone_Stomach");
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
