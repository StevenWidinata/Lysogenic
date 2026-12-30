using System.Collections;
using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Movement;
using Lysogenic.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>Phase 31.3: the loud ending, in the real lungs.</summary>
    public sealed class SneezeRunTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-sneeze-test";
            SaveStore.Delete();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            Time.timeScale = 1f;
            yield return SceneReset.ToEmpty();
            Zone.AlertGain = 1f;
            Zone.Calming = 1f;
            FoodChest.Worth = 1;
            ImmuneTarget.Quiet = 1f;
            Lysogenic.Species.SpeciesAbilities.SkillWait = 1f;
            BodySize.Everywhere = false;
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ItOnlyOpensWithEveryOrganTakenAndALoudGame()
        {
            yield return NewGame();
            SneezeRun run = SneezeRun.Current;
            Assert.That(run, Is.Not.Null);
            yield return new WaitForSeconds(1.2f);
            Assert.That(run.State, Is.EqualTo(SneezeRun.Phase.Waiting));
            foreach (BodyPart p in BodyAtlas.All)
                if (p.Kind == BodyPartKind.Organ && p.Id != BodyAtlas.Brain) GameSession.Current.SetOrganFinished(p.Id, true);
            yield return new WaitForSeconds(1.2f);
            Assert.That(run.State, Is.EqualTo(SneezeRun.Phase.Waiting), "not without the brain");
            GameSession.Current.SkipToSneeze();
            yield return Until(() => run.State == SneezeRun.Phase.Tickling, "it itches", 3f);
            Assert.That(run.NextSpot, Is.Not.Null);
            yield return null;
            Assert.That(GoalLine.Current.Id, Is.EqualTo("tickle"));
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator TheBreathInTakesYouToTheCarinaAndTheSneezeTakesYouOut()
        {
            yield return ToTheInhale();
            SneezeRun run = SneezeRun.Current;
            // From halfway up the trachea, to feel the breath in.
            Swimmer().Teleport(run.Trachea.Path.Evaluate(run.Trachea.Path.Length * 0.5f).Position);
            yield return Until(() => run.State == SneezeRun.Phase.Blast, "they sneeze", 6f);
            Assert.That(Vector3.Distance(Swimmer().transform.position, run.Carina), Is.LessThan(11f), "drawn down to the carina");

            // The folds you can see open too, not only the collider behind them.
            yield return Until(() => run.ThroatOpen >= 1f, "the throat opens", 1f);
            Assert.That(GameObject.Find("Larynx").transform.Find("LK_Larynx").gameObject.activeSelf, Is.False, "nothing drawn across it");

            // The wind alone carries you up, with a hand past each row (a player steers).
            float took = 0f;
            for (; run.State == SneezeRun.Phase.Blast && took < 10f; took += Time.deltaTime)
            {
                SteerRound(run);
                yield return null;
            }
            Assert.That(run.State, Is.EqualTo(SneezeRun.Phase.Out), $"after {took:0.0} s, {run.Hits} hits, at {Swimmer().transform.position}");
            yield return Until(() => EndingScreen.Current.IsOpen, "the page", 4f);
            Assert.That(Time.timeScale, Is.EqualTo(0f));
            Assert.That(GameSession.Current.HasEnding(SneezeRun.EndingId), Is.True);
            StringAssert.Contains("sneeze", SaveStore.Read());

            EndingScreen.Current.Close();
            yield return null;
            Assert.That(Time.timeScale, Is.EqualTo(1f), "and you can play on");
            Assert.That(Vector3.Distance(Swimmer().transform.position, run.Carina), Is.LessThan(11f), "back inside");
            Assert.That(run.State, Is.EqualTo(SneezeRun.Phase.Done));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator AGobStopsYouAndMissingItStartsOver()
        {
            yield return ToTheInhale();
            SneezeRun run = SneezeRun.Current;
            yield return Until(() => run.State == SneezeRun.Phase.Blast, "they sneeze", 6f);
            yield return Until(() => run.Hits > 0, "a gob gets you", 3f, () => Swimmer().Teleport(run.GobAt(2, 0)));
            Assert.That(run.IsStuck, Is.True);
            // Down in the right air sacs until it's over.
            ProceduralTube right = GameObject.Find("Right Bronchus").GetComponent<ProceduralTube>();
            yield return Until(() => run.State != SneezeRun.Phase.Blast, "it dies away", 9f, () => Swimmer().Teleport(right.Path.Evaluate(right.Path.Length * 0.6f).Position));
            Assert.That(run.State, Is.EqualTo(SneezeRun.Phase.Tickling));
            Assert.That(run.Misses, Is.EqualTo(1));
            Assert.That(run.Touched, Is.EqualTo(0));
            Assert.That(LungsCough.Current.Blast.Strength, Is.EqualTo(0f), "the air is still");
            Assert.That(GameObject.Find("Throat (closed)"), Is.Not.Null, "the throat is shut again");
            Assert.That(run.ThroatOpen, Is.EqualTo(0f));
            Assert.That(GameObject.Find("Larynx").transform.Find("LK_Larynx").gameObject.activeSelf, Is.True);
        }

        /// <summary>Keep to the clear side of the next row, the way a player would.</summary>
        private static void SteerRound(SneezeRun run)
        {
            SwimController swim = Swimmer();
            TubePath.Sample s = run.Trachea.Path.Nearest(swim.transform.position);
            if (run.Trachea.Path.BeyondEnds(swim.transform.position) > 0.1f) return;
            int row = -1;
            for (int i = 0; i < SneezeMath.Rows; i++) if (SneezeMath.RowAt(i) < s.Distance + 1.5f) row = i;
            if (row < 0) return;
            Vector3 best = s.Position;
            float room = -1f;
            float ahead = Mathf.Max(0f, (s.Distance - SneezeMath.RowAt(row)) / SneezeMath.BlastSpeed);
            TubePath.Sample there = run.Trachea.Path.Evaluate(SneezeMath.RowAt(row));
            for (float a = 0f; a < 6.28f; a += 0.3f)
            {
                Vector3 off = (s.Normal * Mathf.Cos(a) + s.Binormal * Mathf.Sin(a)) * 2.8f;
                float gap = 99f;
                for (int i = 0; i < SneezeMath.PerRow; i++) gap = Mathf.Min(gap, Vector3.Distance(there.Position + off, run.GobAt(row, i, ahead)));
                if (gap > room) { room = gap; best = s.Position + off; }
            }
            var body = swim.GetComponent<Rigidbody>();
            Vector3 side = Vector3.ProjectOnPlane(best - body.position, s.Tangent);
            // Sideways at swimming speed; the wind does the rest.
            Vector3 along = Vector3.Project(body.linearVelocity, s.Tangent);
            body.linearVelocity = along + Vector3.ClampMagnitude(side * 4f, swim.TopSpeed);
        }

        private static IEnumerator ToTheInhale()
        {
            yield return NewGame();
            foreach (ImmuneAgent a in Object.FindObjectsByType<ImmuneAgent>(FindObjectsSortMode.None)) a.gameObject.SetActive(false);
            GameSession.Current.SkipToSneeze();
            SneezeRun run = SneezeRun.Current;
            yield return Until(() => run.State == SneezeRun.Phase.Tickling, "it itches", 3f);
            for (int i = 0; i < SneezeMath.Spots; i++)
            {
                int before = run.Touched;
                Swimmer().Teleport(run.NextSpot.Value);
                yield return Until(() => run.Touched > before, $"spot {i + 1}", 3f);
            }
            Assert.That(run.State, Is.EqualTo(SneezeRun.Phase.Inhale));
        }

        private static SwimController Swimmer() => GameObject.FindWithTag("Player").GetComponent<SwimController>();

        private static IEnumerator Until(System.Func<bool> done, string what, float seconds, System.Action each = null)
        {
            float t = 0f;
            while (!done() && t < seconds)
            {
                each?.Invoke();
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.That(done(), Is.True, $"{what} within {seconds} s");
        }

        private static IEnumerator NewGame()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            for (float t = 0f; session.State != GameSession.Mode.Playing && t < 15f; t += Time.unscaledDeltaTime) yield return null;
            Assert.That(session.ZoneName, Is.EqualTo("Zone_Lungs"));
            BreathedIn.Current?.Stop();
            yield return null;
        }
    }
}
