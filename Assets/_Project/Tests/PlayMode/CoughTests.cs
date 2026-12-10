using System.Collections;
using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Infection;
using Lysogenic.Movement;
using Lysogenic.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>
    /// The lungs' set piece in the real lungs: 14 of 23 cells set it off (13 don't), the warning gives way to the cough,
    /// the blasts throw a swimmer back towards the throat and scatter copies, and afterwards the lungs are taken and
    /// the way out opens.
    /// </summary>
    public sealed class CoughTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-cough-test";
            SaveStore.Delete();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            Time.timeScale = 1f;
            yield return SceneReset.ToEmpty();
        }

        [UnityTest]
        public IEnumerator SixtyPercentOfTheLungsSetsOffTheWarning()
        {
            yield return NewGame();
            LungsCough cough = LungsCough.Current;
            Assert.That(cough, Is.Not.Null);
            Zone lungs = Zone.At(cough.transform.position);
            Assert.That(lungs.CellCount, Is.EqualTo(23), "17, plus the six in the dust keeper's air sac (17.1)");

            int taken = 0;
            foreach (HostCell c in HostCell.Cells)
            {
                if (taken == 13) break;
                if (c.Zone == lungs && c.InfectBySwarm()) taken++;
            }
            yield return null;
            yield return null;
            Assert.That(cough.State, Is.EqualTo(LungsCough.Phase.Spreading), "13 of 23 isn't enough");

            foreach (HostCell c in HostCell.Cells)
                if (c.Zone == lungs && c.InfectBySwarm()) break;
            yield return null;
            yield return null;
            Assert.That(cough.State, Is.EqualTo(LungsCough.Phase.Warning), "14 of 23 is");
            Assert.That(GameSession.Current.IsOrganFinished("Lungs"), Is.False, "not taken until the cough is over");
            yield return null;
            Assert.That(Object.FindAnyObjectByType<TutorialHints>().Showing, Is.EqualTo("cough"),
                "the warning hint takes over from the tutorial step that was showing");
        }

        [UnityTest]
        public IEnumerator TheCoughThrowsASwimmerBackScattersCopiesAndOpensTheWayOut()
        {
            yield return NewGame();
            LungsCough cough = LungsCough.Current;
            ZoneGate exit = GameObject.Find("Gate: Bloodstream").GetComponent<ZoneGate>();
            Assert.That(exit.IsOpen, Is.False);

            // Swimming in the middle of the right bronchus, with copies following. Not too near the air sacs: loose
            // copies are decoys, and the neutrophil patrolling there would come and eat them.
            ProceduralTube bronchus = GameObject.Find("Right Bronchus").GetComponent<ProceduralTube>();
            float startAt = bronchus.Path.Length * 0.45f;
            SwimController swim = GameObject.FindWithTag("Player").GetComponent<SwimController>();
            swim.Teleport(bronchus.Path.Evaluate(startAt).Position);
            SwarmController swarm = SwarmController.Current;
            swarm.Spawn(swim.transform.position, 4);

            cough.StartNow();
            Assert.That(cough.State, Is.EqualTo(LungsCough.Phase.Warning));
            Time.timeScale = 2f;
            // Keep the player where they were through the warning, as if swimming against the ragged breathing.
            while (cough.State == LungsCough.Phase.Warning)
            {
                swim.Teleport(bronchus.Path.Evaluate(startAt).Position);
                yield return null;
            }
            Assert.That(cough.State, Is.EqualTo(LungsCough.Phase.Coughing));
            yield return new WaitForSeconds(CoughMath.Inhale + CoughMath.Blast * 0.5f);
            Assert.That(swarm.WaitingCount, Is.EqualTo(4), "the first blast scattered the copies");

            while (cough.State == LungsCough.Phase.Coughing) yield return null;
            Time.timeScale = 1f;
            Assert.That(cough.State, Is.EqualTo(LungsCough.Phase.Done));

            TubePath.Sample now = bronchus.Path.Nearest(swim.transform.position);
            bool upTheBronchus = bronchus.Path.BeyondEnds(swim.transform.position) > 0.25f || now.Distance < startAt - 8f;
            Assert.That(upTheBronchus, Is.True, $"blown back towards the throat (was {startAt:0} m down, now {now.Distance:0})");
            Assert.That(swarm.Count, Is.EqualTo(4), "loose, not lost");

            Assert.That(GameSession.Current.IsOrganFinished("Lungs"), Is.True);
            yield return null;
            Assert.That(exit.IsOpen, Is.True, "the way out opens");
        }

        private static IEnumerator NewGame()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            float t = 0f;
            while (session.State != GameSession.Mode.Playing && t < 15f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.That(session.ZoneName, Is.EqualTo("Zone_Lungs"));
            yield return null;
            // The cough waits for the dust keeper (Phase 17.2): these tests are about the cough, so it's beaten.
            Assert.That(Lysogenic.Immune.DustKeeper.Current, Is.Not.Null);
            Lysogenic.Immune.DustKeeper.Current.Pop();
            yield return null;
        }
    }
}
