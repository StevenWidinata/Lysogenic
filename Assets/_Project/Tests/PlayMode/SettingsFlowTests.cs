using System.Collections;
using System.Linq;
using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Immune;
using Lysogenic.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>Phase 22.1 in the real game: captions for what you can hear but not see, and the immune difficulty.</summary>
    public sealed class SettingsFlowTests
    {
        private string slotWas;
        private bool captionsWere;
        private ImmuneDifficulty difficultyWas;

        [SetUp]
        public void SetUp()
        {
            Experience.Restore(0);
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-settings-test";
            SaveStore.Delete();
            captionsWere = GameSettings.SoundCaptions;
            difficultyWas = GameSettings.Difficulty;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            GameSettings.SoundCaptions = captionsWere;
            GameSettings.Difficulty = difficultyWas;
            SettingsScreen.Close();
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            yield return SceneReset.ToEmpty();
        }

        private static IEnumerator StartGame()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            for (float t = 0f; session.State != GameSession.Mode.Playing && t < 15f; t += Time.unscaledDeltaTime) yield return null;
            Assert.That(session.State, Is.EqualTo(GameSession.Mode.Playing));
        }

        [UnityTest]
        public IEnumerator ACellHeardButNotSeenIsCaptionedWithItsSide()
        {
            GameSettings.SoundCaptions = true;
            yield return StartGame();
            Camera cam = Camera.main;
            ImmuneAgent[] all = Object.FindObjectsByType<ImmuneAgent>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            ImmuneAgent one = all.FirstOrDefault(a => a is Neutrophil) ?? all.FirstOrDefault();
            Assume.That(one, Is.Not.Null, "the lungs have an immune cell");
            foreach (ImmuneAgent a in all) a.gameObject.SetActive(a == one);
            string name = one is Neutrophil ? "neutrophil" : one is TCell ? "T cell" : "macrophage";

            // Off to the left, out of the view: heard, so captioned, from the left.
            for (float t = 0f; t < 1f; t += Time.deltaTime)
            {
                one.transform.position = cam.transform.position - cam.transform.right * 12f;
                yield return null;
            }
            string line = Captions.Shown.Select(c => c.Text).FirstOrDefault(s => s.Contains(name));
            Assert.That(line, Is.Not.Null, "a cell you can hear but not see gets a caption");
            Assert.That(line, Does.Contain("to your left"));

            // Brought into plain view, close: no caption once you can see it.
            for (float t = 0f; t < 2f; t += Time.deltaTime)
            {
                one.transform.position = cam.transform.position + cam.transform.forward * 6f;
                yield return null;
            }
            Assert.That(Captions.Shown.Any(c => c.Text.Contains(name)), Is.False, "seen, so no caption");

            // Captions off: nothing, even out of sight.
            GameSettings.SoundCaptions = false;
            for (float t = 0f; t < 1f; t += Time.deltaTime)
            {
                one.transform.position = cam.transform.position - cam.transform.forward * 12f;
                yield return null;
            }
            Assert.That(Captions.Shown.Any(c => c.Text.Contains(name)), Is.False, "captions are off");
        }

        [UnityTest]
        public IEnumerator GentleHitsCostAPlateLess()
        {
            yield return StartGame();
            var target = Object.FindFirstObjectByType<ImmuneTarget>();
            Assert.That(target, Is.Not.Null);
            foreach (ImmuneDifficulty d in new[] { ImmuneDifficulty.Gentle, ImmuneDifficulty.Fierce })
            {
                GameSettings.Difficulty = d;
                target.Plates.RefillAll();
                for (float t = 0f; !target.CanBeCaught && t < 5f; t += Time.deltaTime) yield return null;
                Assert.That(target.Strike(2, "Test", target.transform.position + Vector3.forward * 2f, 0f), Is.True, d.ToString());
                Assert.That(target.Plates.LastHitPlates, Is.EqualTo(d == ImmuneDifficulty.Gentle ? 1 : 3), d.ToString());
            }
        }
    }
}
