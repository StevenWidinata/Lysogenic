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

            // They talk to themselves, and asleep they only mumble (31.2).
            host.Forget();
            for (int i = 0; i < 2; i++) host.Next();
            Assert.That(HostVoice.Line, Is.Not.Empty);
            Lysogenic.Immune.BodyClock.Current.SetDay(1.8f);
            host.Next();
            StringAssert.StartsWith("(mumbling)", HostVoice.Line);
            host.Next();
            StringAssert.StartsWith("(mumbling)", HostVoice.Line);
            Lysogenic.Immune.BodyClock.Current.SetDay(1.1f);
            yield return new WaitForSeconds(5f);

            // Coffee: the heart quickens.
            float before = BodyRhythm.Current.HeartRate;
            host.Happen(HostSounds.Happening.Coffee);
            for (float t = 0f; t < 10f; t += Time.deltaTime) yield return null;
            Assert.That(host.Caffeinated, Is.True);
            Assert.That(BodyRhythm.Current.HeartRate, Is.GreaterThan(before * 1.1f));
        }

        /// <summary>Phase 31.1: night falls. They go to bed, the heart slows and you're noticed sooner; then an alarm.</summary>
        [UnityTest, Timeout(60000)]
        public IEnumerator TheHostGoesToBedAndTheirHeartSlows()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            for (float t = 0f; session.State != GameSession.Mode.Playing && t < 15f; t += Time.unscaledDeltaTime) yield return null;
            BreathedIn.Current?.Stop();
            Lysogenic.Immune.BodyClock clock = Lysogenic.Immune.BodyClock.Current;
            Assert.That(clock.SecondsPerDay, Is.EqualTo(600f), "the scenes have the long day");
            Assert.That(clock.Part, Is.EqualTo(Lysogenic.Immune.DayPart.Morning));
            yield return new WaitForSeconds(1f);
            float awake = BodyRhythm.Current.HeartRate;

            clock.SetDay(1.75f);
            yield return null;
            yield return null;
            StringAssert.Contains("Bed", HostVoice.Line);
            Assert.That(clock.NoticeBoost, Is.EqualTo(Lysogenic.Immune.HostDay.SleepNotice).Within(1e-3f));
            Assert.That(clock.AgentBoost, Is.EqualTo(1f), "sharper, not faster");
            yield return new WaitForSeconds(5f);
            Assert.That(BodyRhythm.Current.HeartRate, Is.LessThan(awake * 0.85f));

            clock.SetDay(2f);
            yield return null;
            yield return null;
            Assert.That(HostVoice.Line, Is.EqualTo("[an alarm]"));
            yield return new WaitForSeconds(6f);
            Assert.That(BodyRhythm.Current.HeartRate, Is.GreaterThan(awake * 0.95f));
        }
    }
}
