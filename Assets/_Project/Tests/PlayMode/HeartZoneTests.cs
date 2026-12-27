using System.Collections;
using System.Collections.Generic;
using Lysogenic.Body;
using Lysogenic.Combat;
using Lysogenic.Core;
using Lysogenic.Game;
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
    /// Phase 25.1: the way through the real heart, played with a gamepad. The gate from the bloodstream and both ways
    /// back, the four valves (a dash on the beat gets each species through, pushing at an outlet doesn't), the lung
    /// vessel's ride, the whole route end to end, and carrying on from a save made inside.
    /// </summary>
    public sealed class HeartZoneTests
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
            SaveStore.Slot = "playmode-heart-test";
            SaveStore.Delete();
            pad = InputSystem.AddDevice<Gamepad>();
            focusWas = InputSystem.settings.backgroundBehavior;
            dashAt = -0.05f;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            InputSystem.RemoveDevice(pad);
            InputSystem.settings.backgroundBehavior = focusWas;
            Time.timeScale = 1f;
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            Experience.Restore(0);
            PlayerSpecies.Restore(null, 0f);
            yield return SceneReset.ToEmpty();
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheGateLeadsInAndBothGatesLeadBackToTheHeartJunction()
        {
            GameSession session = null;
            yield return StartNewGame(s => session = s);
            session.Travel("Zone_Bloodstream", "from-lungs");
            yield return UntilZone(session, "Zone_Bloodstream");
            session.SetOrganFinished("Lungs", true);
            Experience.Gain(LevelMath.TotalFor(LevelMath.HeartGateLevel), "test");
            yield return null;

            Swimmer().Teleport(GameObject.Find("Gate: Heart").transform.position);
            yield return UntilZone(session, "Zone_Heart");
            HeartRoute route = HeartRoute.Current;
            Assert.That(route.PartAt(Swimmer().transform.position), Is.EqualTo(HeartPart.RightAtrium), "you come in at the top of the right atrium");
            Assert.That(BodyRhythm.Current.DubAt, Is.EqualTo(ValveMath.HeartDubAt), "the two sounds spread apart in here");
            Assert.That(GoalLine.Current.Text, Does.StartWith("Right atrium."));
            Assert.That(HeartValve.All.Count, Is.EqualTo(4));

            foreach (string gate in new[] { "Gate: Bloodstream", "Gate: Way Out" })
            {
                Swimmer().Teleport(GameObject.Find(gate).transform.position);
                yield return UntilZone(session, "Zone_Bloodstream");
                Assert.That(BodyRhythm.Current.DubAt, Is.EqualTo(RhythmMath.DubAt), "and close up again outside");
                JunctionChamber junction = GameObject.Find("Heart Junction").GetComponent<JunctionChamber>();
                Assert.That(Vector3.Distance(Swimmer().transform.position, junction.transform.position), Is.LessThan(junction.Radius), gate);
                if (gate == "Gate: Way Out") break;
                session.Travel("Zone_Heart", "from-bloodstream");
                yield return UntilZone(session, "Zone_Heart");
            }
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator EverySpeciesGetsThroughEveryValveWithADashOnTheBeat(
            [Values(SpeciesCatalog.Virus, SpeciesCatalog.ShapeShifter, SpeciesCatalog.Bacterium)] string species)
        {
            yield return IntoTheHeart(); // at level 5, the lowest the gate lets in
            if (species != SpeciesCatalog.Virus) Assert.That(PlayerSpecies.Switch(species), Is.True, species);
            var valves = new List<HeartValve>(HeartValve.All);
            foreach (HeartValve valve in valves)
            {
                int tries = 0;
                bool through = false;
                while (!through && tries < 4)
                {
                    tries++;
                    yield return GoThrough(valve, dash: true, beats: 4, got: t => through = t);
                }
                Debug.Log($"[Lysogenic] {species} through the {valve.name}: try {tries}, {(through ? "through" : "not through")}");
                Assert.That(through, Is.True, $"{species} never got through the {valve.name}");
            }
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator ADashALittleEarlyOrRightOnTheLubGetsThroughAnOutlet(
            [Values(SpeciesCatalog.Virus, SpeciesCatalog.ShapeShifter, SpeciesCatalog.Bacterium)] string species)
        {
            yield return IntoTheHeart();
            if (species != SpeciesCatalog.Virus) Assert.That(PlayerSpecies.Switch(species), Is.True, species);
            HeartValve valve = HeartRoute.Current.ValveOutOf(HeartPart.LeftVentricle);
            // People don't press on the frame it opens: a dash up to an eighth of a second early has to do as well.
            foreach (float offset in new[] { -0.12f, -0.06f, 0f })
            {
                int through = 0, dashed = 0;
                dashAt = offset;
                // Four real dashes. Going a whole try without pressing (out of place, or a slow frame) says nothing about the valve.
                for (int i = 0; i < 12 && dashed < 4; i++)
                {
                    bool made = false;
                    yield return GoThrough(valve, dash: true, beats: 4, got: t => made = t);
                    if (dashes == 0) continue;
                    dashed++;
                    if (made) through++;
                }
                Assert.That(dashed, Is.EqualTo(4), $"{species} got to dash at {offset} s");
                Debug.Log($"[Lysogenic] {species}, dashing {offset:0.00} s from the opening: {through} of 4 through");
                Assert.That(through, Is.GreaterThanOrEqualTo(3), $"{species} at {offset} s");
            }
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator SwimmingWithTheBloodIsEnoughForAnInletButAnOutletNeedsTiming(
            [Values(SpeciesCatalog.Virus, SpeciesCatalog.ShapeShifter, SpeciesCatalog.Bacterium)] string species)
        {
            yield return IntoTheHeart();
            if (species != SpeciesCatalog.Virus) Assert.That(PlayerSpecies.Switch(species), Is.True, species);
            foreach (HeartValve valve in new List<HeartValve>(HeartValve.All))
            {
                bool through = false;
                yield return GoThrough(valve, dash: false, beats: 16, got: t => through = t);
                Debug.Log($"[Lysogenic] Holding forward as the {species} at the {valve.name} for 16 beats: {(through ? "through" : "held off")}");
                Assert.That(through, Is.EqualTo(valve.Kind == ValveKind.Inlet), $"holding forward at the {valve.name}");
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ASlowFrameDoesntHoldAValveOpenOrShut()
        {
            yield return IntoTheHeart();
            BodyRhythm body = BodyRhythm.Current;
            foreach (HeartValve valve in HeartValve.All)
            {
                float beat = 60f / body.HeartRate, open = ValveMath.OpenShare(valve.Kind, body.DubAt, body.HeartRate) * beat;
                float changed = -1f, start = Time.fixedTime;
                bool was = valve.IsOpen;
                int spells = 0, step = 0;
                while (Time.fixedTime - start < 7f)
                {
                    // A quarter-second hitch now and then, out of step with the beat.
                    if (++step % 29 == 0) System.Threading.Thread.Sleep(250);
                    yield return new WaitForFixedUpdate();
                    if (valve.IsOpen == was) continue;
                    if (changed >= 0f)
                    {
                        spells++;
                        Assert.That(Time.fixedTime - changed, Is.EqualTo(was ? open : beat - open).Within(0.07f), $"{valve.name}, {(was ? "open" : "shut")}");
                    }
                    was = valve.IsOpen;
                    changed = Time.fixedTime;
                }
                Assert.That(spells, Is.GreaterThan(8), valve.name);
            }
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator ACrawlerGrippingTheWallStepsThroughEitherWay([Values(1, -1)] int way)
        {
            yield return IntoTheHeart();
            var crawl = Swimmer().GetComponent<CrawlController>();
            foreach (HeartValve valve in new List<HeartValve>(HeartValve.All))
            {
                Vector3 along = valve.transform.forward * way, wall = valve.transform.right;
                Swimmer().Teleport(valve.transform.position - along * 2.2f + wall * (valve.Radius - 0.5f));
                yield return null;
                crawl.Grip(-wall);
                float t = 0f;
                bool through = false;
                while (t < 12f && !through)
                {
                    Vector3 at = Swimmer().transform.position;
                    Aim(at + along * 5f, t > 1f ? 1f : 0f);
                    through = valve.Along(at) * way > 1.2f;
                    t += Time.deltaTime;
                    yield return null;
                }
                Send(Vector2.zero);
                Debug.Log($"[Lysogenic] Crawling {(way > 0 ? "with" : "against")} the blood at the {valve.name}: {(through ? $"through after {t:0.0} s" : "not through")}, {(crawl.IsCrawling ? "still gripping" : "knocked off")}");
                Assert.That(through, Is.True, $"{valve.name}, {(way > 0 ? "with" : "against")} the blood");
            }
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator AFeveredRacingHeartCanStillBeTimed()
        {
            yield return IntoTheHeart();
            BodyRhythm.Current.SetModifier("test", 1.75f, 1f);
            for (float t = 0f; t < 10f && BodyRhythm.Current.HeartRate < 120f; t += Time.deltaTime) yield return null;
            Assert.That(BodyRhythm.Current.HeartRate, Is.GreaterThanOrEqualTo(120f));
            foreach (HeartValve valve in new List<HeartValve>(HeartValve.All))
            {
                bool through = false;
                for (int tries = 0; tries < 5 && !through; tries++) yield return GoThrough(valve, dash: true, beats: 6, got: t => through = t);
                Assert.That(through, Is.True, $"the {valve.name} at {BodyRhythm.Current.HeartRate:0} beats a minute");
            }
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator TheBloodCarriesYouRoundTheLungVesselAndYouCanRideARedCell()
        {
            yield return IntoTheHeart();
            HeartRoute route = HeartRoute.Current;
            TubePath path = GameObject.Find("Lung Vessel").GetComponent<ProceduralTube>().Path;

            // Hands off: only the blood.
            Swimmer().Teleport(path.Evaluate(4f).Position);
            float t = 0f;
            for (; t < 25f && route.PartAt(Swimmer().transform.position) != HeartPart.LeftAtrium; t += Time.deltaTime) yield return null;
            Debug.Log($"[Lysogenic] The lung vessel carried you {path.Length:0} m to the left atrium in {t:0.0} s");
            Assert.That(t, Is.LessThan(20f), "carried round to the left atrium");

            // On a red blood cell: it lets go of you at the end rather than taking you back to the start.
            Swimmer().Teleport(path.Evaluate(path.Length * 0.4f).Position);
            Rideable ride = null;
            for (t = 0f; t < 10f && ride == null; t += Time.deltaTime)
            {
                ride = Rideable.FindNearest(Swimmer().transform.position, 40f);
                if (ride != null && path.Nearest(ride.transform.position).Distance > path.Length * 0.6f) ride = null;
                yield return null;
            }
            Assert.That(ride, Is.Not.Null, "red cells ride the lung vessel");
            Swimmer().Teleport(ride.transform.position + Vector3.up * 1.2f);
            yield return null;
            yield return null;
            Send(Vector2.zero, dock: true);
            yield return null;
            yield return null;
            Send(Vector2.zero);
            Assert.That(Swimmer().Riding, Is.Not.Null, "on it");
            Vector3 was = Swimmer().transform.position;
            for (t = 0f; t < 20f && Swimmer().Riding != null; t += Time.deltaTime)
            {
                Assert.That(Vector3.Distance(was, Swimmer().transform.position), Is.LessThan(5f), "no jumps");
                was = Swimmer().transform.position;
                yield return null;
            }
            Assert.That(Swimmer().Riding, Is.Null, "let go at the end");
            for (t = 0f; t < 5f && route.PartAt(Swimmer().transform.position) != HeartPart.LeftAtrium; t += Time.deltaTime) yield return null;
            Assert.That(route.PartAt(Swimmer().transform.position), Is.EqualTo(HeartPart.LeftAtrium));
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator TheWholeWayThroughFollowingTheGoalLine()
        {
            GameSession session = null;
            yield return IntoTheHeart(s => session = s);
            HeartRoute route = HeartRoute.Current;
            var visited = new List<string>();
            float start = Time.time;
            while (session.ZoneName == "Zone_Heart" && Time.time - start < 150f)
            {
                if (session.State != GameSession.Mode.Playing) { yield return null; continue; }
                Vector3 at = Swimmer().transform.position;
                HeartPart part = route.PartAt(at);
                string id = GoalLine.Current.Id;
                if (visited.Count == 0 || visited[visited.Count - 1] != id) visited.Add(id);
                HeartValve valve = route.ValveOutOf(part);
                if (valve != null) Steer(valve, dash: true);
                else Aim(Ahead(session, at, route.NextFrom(part)), 1f);
                yield return null;
            }
            Send(Vector2.zero);
            float took = Time.time - start;
            string story = string.Join(", ", visited);
            // Through the last gate: the bloodstream takes a moment to load.
            if (session.ZoneName != "Zone_Heart") yield return UntilZone(session, "Zone_Bloodstream");
            Debug.Log($"[Lysogenic] Through the heart in {took:0} s: {story}. Thrown back {HeartValve.Missed} times.");
            Assert.That(session.ZoneName, Is.EqualTo("Zone_Bloodstream"), $"out by the aorta within 150 s; got through {story}");
            foreach (HeartPart part in System.Enum.GetValues(typeof(HeartPart)))
                Assert.That(visited, Does.Contain("heart-" + part), story);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator ASaveMadeInTheHeartCarriesOnThereAndTheMapShowsYouInIt()
        {
            GameSession session = null;
            yield return IntoTheHeart(s => session = s);
            Swimmer().Teleport(HeartRoute.Current.Chamber(HeartPart.LeftVentricle).transform.position);
            yield return new WaitForSeconds(0.3f);
            session.SaveNow();

            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            session = GameSession.Current;
            session.Continue();
            yield return UntilZone(session, "Zone_Heart");
            Assert.That(BodyAtlas.ForZone(session.ZoneName).Id, Is.EqualTo(BodyAtlas.Heart));
            Assert.That(session.CanRestartOrgan, Is.True, "it's an organ, so it can be restarted");
            Debug.Log($"[Lysogenic] Carried on in the {HeartRoute.Current.PartAt(Swimmer().transform.position)}");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator ThereIsNoGapInTheWalls()
        {
            yield return IntoTheHeart();
            // Walls only stop you from the inside, so a line that finds nothing has slipped out through a gap.
            var from = new List<(string, Vector3)>();
            foreach (JunctionChamber c in Object.FindObjectsByType<JunctionChamber>(FindObjectsSortMode.None)) from.Add((c.name, c.transform.position));
            foreach (ProceduralTube tube in Object.FindObjectsByType<ProceduralTube>(FindObjectsSortMode.None))
                for (float d = 1f; d < tube.Path.Length - 1f; d += 3f) from.Add(($"{tube.name} at {d:0} m", tube.Path.Evaluate(d).Position));
            Random.State was = Random.state;
            Random.InitState(25);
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
        }

        // ---- Playing it ----

        /// <summary>From a few metres in front of a valve, facing it, until through it or <paramref name="beats"/> have gone by.</summary>
        private IEnumerator GoThrough(HeartValve valve, bool dash, int beats, System.Action<bool> got)
        {
            Swimmer().Teleport(valve.transform.position - valve.transform.forward * 5f);
            int counted = 0;
            void Count() => counted++;
            BodyRhythm.Current.Beat += Count;
            float t = 0f;
            var story = new System.Text.StringBuilder();
            string last = null;
            dashes = 0;
            dashedAt = -100f;
            // A dash under way is seen through, even past the last beat.
            while ((counted < beats || Time.time - dashedAt < DashTakes) && valve.Along(Swimmer().transform.position) < 1.5f && t < 20f)
            {
                if (t > 1f) Steer(valve, dash); // a second to turn the camera round
                else Aim(valve.transform.position, 0f);
                SwimController you = Swimmer();
                string now = $"{(you.IsBursting ? "burst " : "")}{(you.IsCrawling ? "crawl " : "")}{(you.IsHeld ? "held " : "")}{(valve.IsOpen ? "open" : "shut")}";
                if (now != last) story.Append($"{t:0.00}s {now} at {valve.Along(you.transform.position):0.0} (aside {valve.Aside(you.transform.position):0.0}); ");
                last = now;
                t += Time.deltaTime;
                yield return null;
            }
            BodyRhythm.Current.Beat -= Count;
            Send(Vector2.zero);
            float along = valve.Along(Swimmer().transform.position);
            bool made = along >= 1.5f && valve.Aside(Swimmer().transform.position) < valve.Radius + 1f;
            if (!made && dash) Debug.Log($"[Lysogenic] Not through the {valve.name}, {(dashes == 0 ? "never dashed" : "dashed")}: {story}");
            got(made);
        }

        /// <summary>Seconds after a valve starts to open (negative: before) that <see cref="Steer"/> dashes at.</summary>
        private float dashAt = -0.05f;
        private int dashes;
        private float dashedAt = -100f;
        /// <summary>From pressing dash to being through or thrown back, s.</summary>
        private const float DashTakes = 0.8f;

        /// <summary>How far in front of a valve someone about to dash waits, m.</summary>
        private const float WaitAt = 3.2f;

        /// <summary>Lean on a valve; with <paramref name="dash"/>, dash on the beat it opens on.</summary>
        private void Steer(HeartValve valve, bool dash)
        {
            Vector3 at = Swimmer().transform.position;
            float along = valve.Along(at);
            bool inFront = valve.Aside(at) < valve.Radius * 0.6f;
            Vector3 aim = inFront ? valve.transform.position + valve.transform.forward * 3f : valve.transform.position - valve.transform.forward * 5f;
            BodyRhythm body = BodyRhythm.Current;
            float beat = 60f / body.HeartRate;
            float until = Mathf.Repeat(ValveMath.OpensAt(valve.Kind, body.DubAt) - body.HeartPhase, 1f) * beat;
            float since = until > beat * 0.5f ? beat - until : -until;
            bool now = dash && inFront && along > -4f && along < 0f && since >= dashAt && since < dashAt + 0.06f;
            if (now && Time.time - dashedAt > DashTakes) { dashes++; dashedAt = Time.time; }
            bool going = Time.time - dashedAt < DashTakes;
            // Waiting to dash, you hang back just out of the slap a shutting valve gives, instead of leaning on it: leaning
            // gets you thrown further off than you can dash from, beat after beat.
            // Drifting in while it is open is no better: you get there as it shuts.
            bool wait = dash && !going && inFront && along > -WaitAt && along < 0f;
            Aim(aim, wait ? 0f : 1f, now);
        }

        private void Aim(Vector3 at, float forward, bool dash = false)
        {
            var cam = Object.FindAnyObjectByType<Lysogenic.Cameras.ThirdPersonCamera>();
            Vector3 dir = at - Swimmer().transform.position;
            cam.RequestLook(dir);
            bool facing = Vector3.Angle(cam.transform.forward, dir) < 25f;
            Send(facing ? new Vector2(0f, forward) : Vector2.zero, dash: dash);
        }

        private void Send(Vector2 stick, bool dash = false, bool dock = false)
        {
            var state = new GamepadState { leftStick = stick };
            if (dash) state = state.WithButton(DashButton);
            if (dock) state.rightTrigger = 1f;
            InputSystem.QueueStateEvent(pad, state);
        }

        private static GamepadButton DashButton
        {
            get
            {
                foreach (InputBinding b in InputSystem.actions.FindAction("Player/Dash", true).bindings)
                {
                    if (!b.effectivePath.StartsWith("<Gamepad>")) continue;
                    switch (b.effectivePath.Substring("<Gamepad>/".Length))
                    {
                        case "buttonSouth": return GamepadButton.South;
                        case "buttonEast": return GamepadButton.East;
                        case "buttonWest": return GamepadButton.West;
                        case "buttonNorth": return GamepadButton.North;
                        case "leftShoulder": return GamepadButton.LeftShoulder;
                        case "rightShoulder": return GamepadButton.RightShoulder;
                        case "leftStickPress": return GamepadButton.LeftStick;
                        case "rightStickPress": return GamepadButton.RightStick;
                    }
                }
                Assert.Fail("no dash button on the gamepad");
                return default;
            }
        }

        /// <summary>A few metres on along the vessels towards somewhere.</summary>
        private static Vector3 Ahead(GameSession session, Vector3 from, Vector3 to)
        {
            RouteMap map = RouteMap.FromScene(SceneManager.GetSceneByName(session.ZoneName));
            List<Vector3> way = map.Route(from, to);
            Assert.That(way.Count, Is.GreaterThan(0), "every part of the heart is joined up");
            return RouteMap.PointAlong(way, 6f);
        }

        private IEnumerator IntoTheHeart(System.Action<GameSession> got = null)
        {
            GameSession session = null;
            yield return StartNewGame(s => session = s);
            session.SkipToHeart();
            yield return UntilZone(session, "Zone_Heart");
            // These are about the valves: nobody hunting you while they are timed (HeartCellsTests has the immune cells).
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
