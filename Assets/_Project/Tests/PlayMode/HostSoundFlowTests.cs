using System.Collections;
using Lysogenic.Audio;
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
    /// <summary>Phase 21.5: in the real game the host talks, answers the phone and drinks a coffee that quickens the heart.</summary>
    public sealed class HostSoundFlowTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            Experience.Restore(0);
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-host-sound-test";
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
        public IEnumerator TheHostTalksAndTheirCoffeeQuickensTheHeart()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            for (float t = 0f; session.State != GameSession.Mode.Playing && t < 15f; t += Time.unscaledDeltaTime) yield return null;
            BreathedIn.Current?.Stop(); // about the breathing, not the opening breath (22.4)
            HostSounds host = HostSounds.Current;
            Assert.That(host, Is.Not.Null);

            // A line is babbled.
            int spoken = host.Spoken;
            HostVoice.Say("Hello? Oh, hi!", 2f);
            for (float t = 0f; t < 2f; t += Time.deltaTime) yield return null;
            Assert.That(host.Spoken - spoken, Is.EqualTo(4), "hel-lo oh hi");

            // The phone: a bracketed subtitle, then they answer.
            host.Happen(HostSounds.Happening.Phone);
            StringAssert.StartsWith("[", HostVoice.Line);
            for (float t = 0f; t < 2.2f; t += Time.deltaTime) yield return null;
            StringAssert.StartsWith("Hello", HostVoice.Line);

            // Coffee: the heart quickens.
            float before = BodyRhythm.Current.HeartRate;
            host.Happen(HostSounds.Happening.Coffee);
            for (float t = 0f; t < 10f; t += Time.deltaTime) yield return null;
            Assert.That(host.Caffeinated, Is.True);
            Assert.That(BodyRhythm.Current.HeartRate, Is.GreaterThan(before * 1.1f));
        }
    }
}
