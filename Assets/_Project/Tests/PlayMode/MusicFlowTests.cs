using System.Collections;
using System.Linq;
using Lysogenic.Audio;
using Lysogenic.Body;
using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>Phase 21.3: in the real lungs the music keeps time with the heart and gets busier when you're hunted.</summary>
    public sealed class MusicFlowTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            Experience.Restore(0);
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-music-test";
            SaveStore.Delete();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            yield return SceneReset.ToEmpty();
        }

        [UnityTest]
        public IEnumerator TheMusicKeepsTimeWithTheHeartAndRisesWithTheDanger()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            Assert.That(HeartMusic.Current, Is.Not.Null, "the music is there from the start");
            Assert.That(HeartMusic.Current.Theme, Is.EqualTo(MusicScore.Theme.None), "and quiet on the title");
            session.NewGame();
            for (float t = 0f; session.State != GameSession.Mode.Playing && t < 15f; t += Time.unscaledDeltaTime) yield return null;
            foreach (ImmuneAgent a in ImmuneAgent.All.ToArray()) a.enabled = false;
            // One of them may have seen you on the way in, and the zone stays on its guard for a while after.
            Zone lungs = Zone.At(ImmuneTarget.Current.transform.position);
            lungs.CalmBy(0f);
            HeartMusic music = HeartMusic.Current;
            BodyRhythm.Current.BaseHeartRate = 90f;
            for (float t = 0f; t < 2f; t += Time.deltaTime) yield return null;

            // Calm: the lungs' theme, four steps to a heartbeat, only the base layer.
            Assert.That(music.Theme, Is.EqualTo(MusicScore.Theme.Lungs));
            int step0 = music.Step, base0 = music.Scheduled(MusicScore.Layer.Base);
            for (float t = 0f; t < 4f; t += Time.deltaTime) yield return null;
            int steps = music.Step - step0;
            Assert.That(steps, Is.InRange(20, 28), "90 beats a minute is 6 beats, 24 steps, in 4 s");
            Assert.That(music.Scheduled(MusicScore.Layer.Base) - base0, Is.GreaterThan(8), "notes are played");
            Assert.That(music.Gain(MusicScore.Layer.Alarmed), Is.EqualTo(0f), $"calm: the zone is {lungs.AlertLevel}, last hit {Time.time - ImmuneTarget.Current.LastStruckAt:0.0} s ago, {ImmuneAgent.All.Count(a => a.IsHunting)} hunting");

            // A faster heart, faster music.
            BodyRhythm.Current.BaseHeartRate = 150f;
            for (float t = 0f; t < 3f; t += Time.deltaTime) yield return null;
            step0 = music.Step;
            for (float t = 0f; t < 4f; t += Time.deltaTime) yield return null;
            Assert.That(music.Step - step0, Is.GreaterThan(steps + 8), "the music follows the heart");

            // Hurt: the alarmed and fight layers come in.
            int alarmed0 = music.Scheduled(MusicScore.Layer.Alarmed);
            ImmuneTarget you = ImmuneTarget.Current;
            Assert.That(you.Strike(1, "Test", you.transform.position + Vector3.forward, 2f), Is.True);
            for (float t = 0f; t < 2.5f; t += Time.deltaTime) yield return null;
            Assert.That(music.Gain(MusicScore.Layer.Fight), Is.GreaterThan(0.8f));
            Assert.That(music.Scheduled(MusicScore.Layer.Alarmed), Is.GreaterThan(alarmed0), "the kick comes in");

            // Paused: no new notes.
            Object.FindAnyObjectByType<GameMenus>().SetPaused(true);
            yield return null;
            int held = music.Step;
            for (int i = 0; i < 30; i++) yield return null;
            Assert.That(music.Step, Is.EqualTo(held));
            Object.FindAnyObjectByType<GameMenus>().SetPaused(false);
        }
    }
}
