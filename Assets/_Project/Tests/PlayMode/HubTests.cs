using System.Collections;
using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Movement;
using Lysogenic.Progression;
using Lysogenic.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>
    /// The real bloodstream hub: the heart gate stays shut until the lungs are taken, red blood cells ride the loop,
    /// the current carries you along the artery without letting you out of it, and the lungs gate takes you through.
    /// </summary>
    public sealed class HubTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-hub-test";
            SaveStore.Delete();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            Time.timeScale = 1f;
            Experience.Restore(0);
            yield return SceneReset.ToEmpty();
        }

        [UnityTest]
        public IEnumerator TheHeartGateOpensOnlyOnceTheLungsAreTaken()
        {
            GameSession session = null;
            yield return StartNewGame(s => session = s);

            ZoneGate heart = Gate("Gate: Heart");
            ZoneGate lungs = Gate("Gate: Lungs");
            Assert.That(lungs.IsOpen && lungs.LeadsSomewhere, Is.True, "the lungs are open from the start");
            Assert.That(heart.IsOpen, Is.False);
            Assert.That(Barrier(heart).enabled, Is.True, "a locked gate is solid");

            // Sitting right in a locked gate does nothing.
            Swimmer().Teleport(heart.transform.position);
            yield return new WaitForSeconds(0.5f);
            Assert.That(session.ZoneName, Is.EqualTo("Zone_Bloodstream"));

            session.SetOrganFinished("Lungs", true);
            yield return null;
            Assert.That(heart.IsOpen, Is.False, "the lungs alone aren't enough: it needs level 5 too");
            Assert.That(Barrier(heart).enabled, Is.True);
            Assert.That(heart.LockedReason, Is.EqualTo("Closed. Reach level 5 (you're level 1, 140 exp to go) to open the way to the heart."));

            Experience.Gain(LevelMath.TotalFor(LevelMath.HeartGateLevel), "test");
            session.SaveNow();
            yield return null;
            Assert.That(heart.IsOpen, Is.True);
            Assert.That(heart.LockedReason, Is.Null);
            Assert.That(Barrier(heart).enabled, Is.False);
            Assert.That(heart.LeadsSomewhere, Is.False, "the heart isn't built yet, so the open gate still goes nowhere");

            // Kept across a quit and continue.
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            session = GameSession.Current;
            session.Continue();
            yield return UntilPlaying(session);
            Assert.That(session.IsOrganFinished("Lungs"), Is.True);
            Assert.That(Gate("Gate: Heart").IsOpen, Is.True);
        }

        [UnityTest]
        public IEnumerator RedBloodCellsRideTheLoopAndTheCurrentCarriesYouAlongTheArtery()
        {
            GameSession session = null;
            yield return StartNewGame(s => session = s);

            PathRider rider = Object.FindFirstObjectByType<PathRider>();
            Assert.That(rider, Is.Not.Null);
            Vector3 was = rider.transform.position;
            yield return new WaitForSeconds(1f);
            Assert.That(Vector3.Distance(was, rider.transform.position), Is.GreaterThan(2f), "red blood cells keep moving");

            // Drop into the middle of the artery and let go: the blood takes you towards the lungs, and keeps you in.
            ProceduralTube artery = GameObject.Find("Pulmonary Artery").GetComponent<ProceduralTube>();
            TubePath.Sample mid = artery.Path.Evaluate(artery.Path.Length * 0.4f);
            SwimController swim = Swimmer();
            swim.Teleport(mid.Position);
            yield return new WaitForSeconds(3f);
            TubePath.Sample now = artery.Path.Nearest(swim.transform.position);
            Assert.That(now.Distance - mid.Distance, Is.GreaterThan(4f), "carried downstream");
            Assert.That(Vector3.Distance(swim.transform.position, now.Position), Is.LessThan(now.Radius), "still inside the vessel");
        }

        [UnityTest]
        public IEnumerator SwimmingIntoTheLungsGateTakesYouToTheLungsAndBackLandsYouAtItsJunction()
        {
            GameSession session = null;
            yield return StartNewGame(s => session = s);

            Swimmer().Teleport(Gate("Gate: Lungs").transform.position);
            yield return UntilZone(session, "Zone_Lungs");

            session.Travel("Zone_Bloodstream", "from-lungs");
            yield return UntilZone(session, "Zone_Bloodstream");
            JunctionChamber lungJunction = GameObject.Find("Lung Junction").GetComponent<JunctionChamber>();
            float d = Vector3.Distance(Swimmer().transform.position, lungJunction.transform.position);
            Assert.That(d, Is.LessThan(lungJunction.Radius), "back inside the lung junction");
        }

        private static IEnumerator StartNewGame(System.Action<GameSession> got)
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            Assert.That(session, Is.Not.Null);
            session.NewGame();
            yield return UntilPlaying(session);
            // A new game starts in the lungs; go straight out to the hub.
            session.Travel("Zone_Bloodstream", "from-lungs");
            yield return UntilZone(session, "Zone_Bloodstream");
            got(session);
        }

        private static IEnumerator UntilPlaying(GameSession session)
        {
            float t = 0f;
            while (session.State != GameSession.Mode.Playing && t < 15f)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.That(session.State, Is.EqualTo(GameSession.Mode.Playing), "the zone loaded");
            yield return null;
        }

        private static IEnumerator UntilZone(GameSession session, string zone)
        {
            float t = 0f;
            while ((session.ZoneName != zone || session.State != GameSession.Mode.Playing) && t < 15f)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.That(session.ZoneName, Is.EqualTo(zone));
            Assert.That(session.State, Is.EqualTo(GameSession.Mode.Playing));
            yield return null;
        }

        private static ZoneGate Gate(string name)
        {
            GameObject go = GameObject.Find(name);
            Assert.That(go, Is.Not.Null, $"no {name}");
            return go.GetComponent<ZoneGate>();
        }

        private static Collider Barrier(ZoneGate gate) => gate.transform.Find("Barrier (while locked)").GetComponent<Collider>();

        private static SwimController Swimmer() => GameObject.FindWithTag("Player").GetComponent<SwimController>();
    }
}
