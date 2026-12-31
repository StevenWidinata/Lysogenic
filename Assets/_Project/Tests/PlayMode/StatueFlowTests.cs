using System.Collections;
using System.Linq;
using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Immune;
using Lysogenic.Infection;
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
    /// Statues and the 3D map in the real game (Phases 37 and 38): a statue at every resting cell, resting wakes it, the map
    /// takes you to it in the same organ and from another one, never in the middle of a chase, and the map only draws what
    /// you've found.
    /// </summary>
    public sealed class StatueFlowTests
    {
        private const string Airway = "Resting Cell: Opening Airway", Bronchi = "Resting Cell: Bronchi";
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-statue-test";
            SaveStore.Delete();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            BodyMapScreen.Current?.Close();
            Genome.Restore(0, new string[0]);
            Experience.Restore(0);
            Explored.Restore(null);
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            Time.timeScale = 1f;
            yield return SceneReset.ToEmpty();
        }

        [UnityTest]
        public IEnumerator EveryRestingCellHasAStatueThatWakesWhenYouRest()
        {
            yield return NewGame();
            foreach (RestingCell c in RestingCell.All)
            {
                Statue s = c.GetComponentInChildren<Statue>();
                Assert.That(s, Is.Not.Null, c.name);
                Assert.That(s.IsAwake, Is.False, c.name);
                Assert.That(s.GetComponentsInChildren<Collider>().Length, Is.EqualTo(0), "nothing to bump into");
                Assert.That(s.GetComponentsInChildren<MonoBehaviour>(true), Is.EqualTo(new MonoBehaviour[] { s }), "only stone: none of your own scripts");
                Assert.That(s.GetComponentsInChildren<MeshFilter>().Length, Is.GreaterThan(5), "your germ stands on it");
                Assert.That(s.transform.up.y, Is.GreaterThan(0.99f), $"{c.name}'s stands upright");
                Zone z = Zone.At(s.transform.position + Vector3.up);
                Assert.That(z, Is.Not.Null, $"{c.name}'s is inside the organ");
            }
            yield return RestAt(Airway);
            Assert.That(Find(Airway).GetComponentInChildren<Statue>().IsAwake, Is.True);
            Assert.That(Find(Bronchi).GetComponentInChildren<Statue>().IsAwake, Is.False);
            Assert.That(GameSession.Current.StatuesAwake(GoalLine.LungsZone), Is.EqualTo(new[] { Airway }));
        }

        [UnityTest]
        public IEnumerator TheMapTakesYouToAnAwakeStatueHereAndFromAnotherPlace()
        {
            yield return NewGame();
            GameSession session = GameSession.Current;
            yield return RestAt(Airway);
            ImmuneTarget you = ImmuneTarget.Current;
            you.GetComponent<SwimController>().Teleport(Find(Bronchi).ExitPoint);
            yield return null;

            BodyMapScreen map = BodyMapScreen.Current;
            map.Open();
            Assert.That(map.Travel(GoalLine.LungsZone, Bronchi), Is.False, "that one's still asleep");
            Time.timeScale = 0f;
            if (!map.IsOpen) map.Open();
            Assert.That(map.Travel(GoalLine.LungsZone, Airway), Is.True);
            Assert.That(map.IsOpen, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            yield return UntilPlaying(session);
            Assert.That(Vector3.Distance(you.transform.position, Find(Airway).ExitPoint), Is.LessThan(1.5f));
            Assert.That(you.Plates.Current, Is.EqualTo(you.Plates.Max));

            // From the bloodstream, back into the lungs.
            session.Travel("Zone_Bloodstream", "from-lungs");
            yield return UntilPlaying(session);
            Assert.That(session.ZoneName, Is.EqualTo("Zone_Bloodstream"));
            for (float t = 0f; !session.CanTravel(out _) && t < 10f; t += Time.unscaledDeltaTime) yield return null;
            Assert.That(session.TravelTo(GoalLine.LungsZone, Airway), Is.True);
            yield return UntilPlaying(session);
            Assert.That(session.ZoneName, Is.EqualTo(GoalLine.LungsZone));
            Assert.That(Vector3.Distance(you.transform.position, Find(Airway).ExitPoint), Is.LessThan(1.5f));
            Assert.That(RestingCell.Last, Is.SameAs(Find(Airway)), "and it's your checkpoint");
        }

        [UnityTest]
        public IEnumerator NoTravellingWhileSomethingIsAfterYou()
        {
            yield return NewGame();
            GameSession session = GameSession.Current;
            yield return RestAt(Airway);
            Assert.That(session.CanTravel(out string why), Is.True, why);
            ImmuneTarget you = ImmuneTarget.Current;
            Neutrophil n = ImmuneAgent.All.OfType<Neutrophil>().First();
            n.transform.position = you.transform.position + Vector3.right * 4f;
            n.SendAfter(you.transform.position);
            for (float t = 0f; !n.IsAfterYou && t < 5f; t += Time.unscaledDeltaTime) yield return null;
            Assume.That(n.IsAfterYou, Is.True, "it's hunting");
            Assert.That(session.CanTravel(out why), Is.False);
            Assert.That(why, Is.Not.Empty);
            Assert.That(session.TravelTo(GoalLine.LungsZone, Airway), Is.False);
        }

        [UnityTest]
        public IEnumerator TheMapIsTheOrganInThreeDimensionsAndFillsInAsYouGo()
        {
            yield return NewGame();
            for (float t = 0f; Explored.Count == 0 && t < 3f; t += Time.unscaledDeltaTime) yield return null;
            Assert.That(Explored.Count, Is.GreaterThan(0), "where you started");
            BodyMapScreen map = BodyMapScreen.Current;
            map.Open();
            Assert.That(map.Showing, Is.EqualTo(BodyMapScreen.View.Organ), "it opens on the organ you're in");
            Assert.That(map.Organ.Pieces, Is.EqualTo(Object.FindObjectsByType<JunctionChamber>(FindObjectsSortMode.None).Length
                                                     + Object.FindObjectsByType<ProceduralTube>(FindObjectsSortMode.None).Length));
            int seen = map.Organ.PiecesSeen;
            Assert.That(seen, Is.GreaterThan(0).And.LessThan(map.Organ.Pieces));
            foreach (float shape in new[] { 0.8f, 1.2f, 2f }) Assert.That(map.Organ.FitsWhole(shape), Is.True, $"all of it on a page {shape} wide to 1 high");
            map.Show(BodyMapScreen.View.Body);
            Assert.That(map.Showing, Is.EqualTo(BodyMapScreen.View.Body));
            map.Close();
            yield return null;
            Assert.That(GameObject.Find("Organ Map"), Is.Null, "gone with the map");

            ImmuneTarget.Current.GetComponent<SwimController>().Teleport(Find(Bronchi).ExitPoint);
            yield return new WaitForSeconds(0.8f);
            map.Open();
            Assert.That(map.Organ.PiecesSeen, Is.GreaterThan(seen), "the bronchi are on it now");
            map.Close();

            // Kept in the save.
            GameSession.Current.SaveNow();
            Assert.That(GameState.FromJson(SaveStore.Read()).explored, Is.EquivalentTo(Explored.All));
        }

        private static IEnumerator NewGame()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession.Current.NewGame();
            yield return UntilPlaying(GameSession.Current);
            BreathedIn.Current?.Stop();
            yield return null;
        }

        private static IEnumerator RestAt(string name)
        {
            ImmuneTarget you = ImmuneTarget.Current;
            you.GetComponent<SwimController>().Teleport(Find(name).ExitPoint);
            yield return null;
            Assert.That(you.Docker.HandleDockPress(), Is.True);
            yield return new WaitForSeconds(0.6f);
            Assert.That(Find(name).IsLit, Is.True);
            you.Docker.HandleDockPress();
            yield return null;
        }

        private static RestingCell Find(string name) => RestingCell.All.FirstOrDefault(c => c.name == name);

        private static IEnumerator UntilPlaying(GameSession s)
        {
            yield return null;
            for (float t = 0f; (s.State != GameSession.Mode.Playing || s.Fade > 0.01f) && t < 20f; t += Time.unscaledDeltaTime) yield return null;
            Assert.That(s.State, Is.EqualTo(GameSession.Mode.Playing));
        }
    }
}
