using System.Collections;
using System.Collections.Generic;
using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>
    /// The real game: three resting cells in the lungs and two in the bloodstream, none of them host cells. Resting
    /// in one lights it and saves it as your checkpoint; it stays lit after a reload, and being popped brings you back
    /// to it.
    /// </summary>
    public sealed class RestingCellTests
    {
        private const string Airway = "Resting Cell: Opening Airway";
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-resting-test";
            SaveStore.Delete();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Lysogenic.Progression.Genome.Restore(0, new string[0]);
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            Time.timeScale = 1f;
            yield return SceneReset.ToEmpty();
        }

        [UnityTest]
        public IEnumerator TheLungsHaveThreeRestingCellsThatArentHostCells()
        {
            yield return NewGame();
            List<RestingCell> lungs = InZone("Zone_Lungs");
            Assert.That(lungs.Count, Is.EqualTo(3));
            Assert.That(lungs.Exists(c => c.name == Airway), Is.True);
            Assert.That(lungs.Exists(c => c.name == "Resting Cell: Bronchi"), Is.True);
            Assert.That(lungs.Exists(c => c.name == "Resting Cell: Before the Right Air Sacs"), Is.True);
            foreach (RestingCell c in lungs)
            {
                Assert.That(c.GetComponent<HostCell>(), Is.Null);
                Assert.That(c.IsLit, Is.False, "a new game starts with none lit");
                Assert.That(Zone.At(c.ExitPoint), Is.Not.Null, $"{c.name} opens into the lungs");
            }
            Assert.That(RestingCell.Last, Is.Null);
        }

        [UnityTest]
        public IEnumerator RestingLightsAndSavesItAndBeingPoppedBringsYouBack()
        {
            GameSession session = null;
            yield return NewGame(s => session = s);
            ImmuneTarget player = Player();
            RestingCell airway = Find(Airway);
            Zone lungs = Zone.At(airway.ExitPoint);
            player.GetComponent<Lysogenic.Movement.SwimController>().Teleport(airway.ExitPoint);
            yield return null;

            Assert.That(player.Docker.RestingCandidate, Is.SameAs(airway));
            Assert.That(player.Docker.HandleDockPress(), Is.True);
            yield return new WaitForSeconds(0.6f);
            Assert.That(airway.IsLit, Is.True);
            Assert.That(RestingCell.Last, Is.SameAs(airway));
            Assert.That(lungs.TakenCount, Is.EqualTo(0), "resting takes no cell");
            GameState saved = GameState.FromJson(SaveStore.Read());
            Assert.That(saved.Checkpoint, Is.EqualTo("Zone_Lungs/" + Airway), "saved the moment it lit");
            player.Docker.HandleDockPress();

            // Reload: it's still lit, and still where you come back.
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            session = GameSession.Current;
            session.Continue();
            yield return UntilPlaying(session);
            airway = Find(Airway);
            Assert.That(airway.IsLit, Is.True);
            Assert.That(RestingCell.Last, Is.SameAs(airway));
            Assert.That(Find("Resting Cell: Bronchi").IsLit, Is.False);

            // Popped far away, in the bronchi: back at the airway's resting cell with every plate.
            player = Player();
            player.GetComponent<Lysogenic.Movement.SwimController>().Teleport(Find("Resting Cell: Bronchi").ExitPoint);
            yield return null;
            player.Plates.TakeHit(player.Plates.Max, "test");
            Assert.That(player.Pops, Is.EqualTo(1));
            Assert.That(Vector3.Distance(player.transform.position, airway.ExitPoint), Is.LessThan(0.5f));
            Assert.That(player.Plates.Current, Is.EqualTo(player.Plates.Max));
        }

        /// <summary>
        /// Phase 22.5: a spike that fits nothing nearby never leaves you stuck. The goal line sends you to a resting cell,
        /// and the spike swaps there; out in the open it still doesn't.
        /// </summary>
        [UnityTest]
        public IEnumerator YouCanSwapSpikesInARestingCell()
        {
            yield return NewGame();
            ImmuneTarget player = Player();
            Assert.That(player.Docker.SwapSpike(), Is.False, "nothing grown to swap to, and out in the open");
            Lysogenic.Progression.Genome.Grant(Lysogenic.Progression.MutationTree.BlockSpike);
            player.Docker.SetSpike(ReceptorShape.Block);
            Assert.That(player.Docker.SwapSpike(), Is.False, "not out in the open");
            BreathedIn.Current?.Stop();
            // Every cell a Block opens is taken: the cells left need the Wedge.
            foreach (HostCell c in new List<HostCell>(HostCell.Cells))
                if (c.Type != null && c.Type.receptor == ReceptorShape.Block) c.InfectBySwarm(ReceptorShape.Block);
            yield return null;
            yield return null;
            Assert.That(GoalLine.Current.Text, Does.Contain("Swap to your Wedge spike in a resting cell"));

            player.GetComponent<Lysogenic.Movement.SwimController>().Teleport(Find(Airway).ExitPoint);
            yield return null;
            Assert.That(player.Docker.HandleDockPress(), Is.True);
            yield return new WaitForSeconds(0.6f);
            Assert.That(player.Docker.SwapSpike(), Is.True);
            Assert.That(player.Docker.Spike, Is.EqualTo(ReceptorShape.Wedge));
            yield return null;
            Assert.That(GoalLine.Current.Text, Does.Not.Contain("Swap to"));
        }

        [UnityTest]
        public IEnumerator TheBloodstreamHasTwoRestingCells()
        {
            GameSession session = null;
            yield return NewGame(s => session = s);
            session.Travel("Zone_Bloodstream", "from-lungs");
            float t = 0f;
            while ((session.ZoneName != "Zone_Bloodstream" || session.State != GameSession.Mode.Playing) && t < 15f)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            yield return null;
            List<RestingCell> blood = InZone("Zone_Bloodstream");
            Assert.That(blood.Count, Is.EqualTo(2));
            foreach (RestingCell c in blood)
                Assert.That(Zone.At(c.ExitPoint), Is.Not.Null, $"{c.name} opens into the bloodstream");
            Assert.That(InZone("Zone_Lungs").Count, Is.EqualTo(0), "the lungs' ones went with the lungs");
        }

        private static List<RestingCell> InZone(string zone)
        {
            var list = new List<RestingCell>();
            foreach (RestingCell c in RestingCell.All)
                if (c.gameObject.scene.name == zone) list.Add(c);
            return list;
        }

        private static RestingCell Find(string name)
        {
            foreach (RestingCell c in RestingCell.All)
                if (c.name == name) return c;
            Assert.Fail($"No {name}");
            return null;
        }

        private static IEnumerator NewGame(System.Action<GameSession> got = null)
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            Assert.That(session, Is.Not.Null);
            session.NewGame();
            yield return UntilPlaying(session);
            Assert.That(session.ZoneName, Is.EqualTo("Zone_Lungs"));
            got?.Invoke(session);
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

        private static ImmuneTarget Player() => GameObject.FindWithTag("Player").GetComponent<ImmuneTarget>();
    }
}
