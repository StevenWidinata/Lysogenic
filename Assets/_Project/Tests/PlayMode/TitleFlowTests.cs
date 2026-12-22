using System.Collections;
using Lysogenic.Cameras;
using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>Phase 22.3: the airway is alive behind the title, and gone once you play.</summary>
    public sealed class TitleFlowTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            Experience.Restore(0);
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-title-test";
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
        public IEnumerator TheAirwayIsBehindTheTitleAndGoneInPlay()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            GameSession session = GameSession.Current;
            for (float t = 0f; !session.TitleBackdropShowing && t < 10f; t += Time.unscaledDeltaTime) yield return null;
            Assert.That(session.TitleBackdropShowing, Is.True, "the backdrop loads behind the title");
            Assert.That(TitleBackdrop.Current, Is.Not.Null);
            for (float t = 0f; session.Fade > 0f && t < 3f; t += Time.unscaledDeltaTime) yield return null;
            Assert.That(session.Fade, Is.EqualTo(0f), "the fade lifts so it can be seen");
            var follow = Camera.main.GetComponent<ThirdPersonCamera>();
            Assert.That(follow.enabled, Is.False, "the backdrop has the camera");
            Vector3 was = Camera.main.transform.position;
            for (int i = 0; i < 30; i++) yield return null;
            Assert.That(Camera.main.transform.position, Is.Not.EqualTo(was), "and it drifts");

            session.NewGame();
            for (float t = 0f; session.State != GameSession.Mode.Playing && t < 15f; t += Time.unscaledDeltaTime) yield return null;
            Assert.That(session.State, Is.EqualTo(GameSession.Mode.Playing));
            Assert.That(SceneManager.GetSceneByName(GameSession.TitleScene).isLoaded, Is.False, "gone once you play");
            Assert.That(follow.enabled, Is.True, "the camera follows you again");

            session.QuitToTitle();
            for (float t = 0f; !session.TitleBackdropShowing && t < 10f; t += Time.unscaledDeltaTime) yield return null;
            Assert.That(session.TitleBackdropShowing, Is.True, "back behind the title after quitting");
        }
    }
}
