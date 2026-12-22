using System.Collections;
using Lysogenic.Body;
using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>Phase 21.2: in the real game the lungs hush and breathe, the heart beats, and the bloodstream rumbles.</summary>
    public sealed class BodySoundFlowTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            Experience.Restore(0);
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-body-sound-test";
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
        public IEnumerator TheLungsBreatheAndTheBloodstreamRumbles()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            for (float t = 0f; session.State != GameSession.Mode.Playing && t < 15f; t += Time.unscaledDeltaTime) yield return null;
            BreathedIn.Current?.Stop(); // about the breathing, not the opening breath (22.4)
            var sounds = Object.FindAnyObjectByType<HeartbeatSound>();
            Assert.That(sounds, Is.Not.Null);
            BodyRhythm.Current.BaseBreathRate = 30f;
            BodyRhythm.Current.BaseHeartRate = 120f;

            // A few breaths in the lungs: the hush, air both ways, and heartbeats.
            float mostIn = 0f, mostOut = 0f;
            int beats = sounds.Beats;
            for (float t = 0f; t < 5f; t += Time.deltaTime)
            {
                yield return null;
                mostIn = Mathf.Max(mostIn, sounds.AirIn.volume);
                mostOut = Mathf.Max(mostOut, sounds.AirOut.volume);
            }
            Assert.That(sounds.Where, Is.EqualTo(HeartbeatSound.Place.Lungs));
            Assert.That(sounds.Bed.clip.name, Is.EqualTo("lungs_bed_loop"));
            Assert.That(sounds.Bed.volume, Is.GreaterThan(0.1f));
            Assert.That(mostIn, Is.GreaterThan(0.1f), "air pours in");
            Assert.That(mostOut, Is.GreaterThan(0.05f), "and back out");
            Assert.That(sounds.Beats - beats, Is.GreaterThanOrEqualTo(6), "the heart beats");

            // Into the bloodstream: its own rumble, and no breathing.
            session.Travel("Zone_Bloodstream", "from-lungs");
            yield return null;
            for (float t = 0f; session.State != GameSession.Mode.Playing && t < 15f; t += Time.unscaledDeltaTime) yield return null;
            for (float t = 0f; t < 3f; t += Time.deltaTime) yield return null;
            Assert.That(sounds.Where, Is.EqualTo(HeartbeatSound.Place.Bloodstream));
            Assert.That(sounds.Bed.clip.name, Is.EqualTo("blood_bed_loop"));
            Assert.That(sounds.Bed.volume, Is.GreaterThan(0.1f));
            Assert.That(sounds.AirIn.volume, Is.LessThan(0.02f));
        }
    }
}
