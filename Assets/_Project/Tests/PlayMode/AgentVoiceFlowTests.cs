using System.Collections;
using System.Linq;
using Lysogenic.Audio;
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
    /// <summary>Phase 21.4: in the real lungs a neutrophil off to one side is heard from that side, and gone when it's far.</summary>
    public sealed class AgentVoiceFlowTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            Experience.Restore(0);
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-agent-voice-test";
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
        public IEnumerator ANeutrophilIsHeardFromItsSide()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            for (float t = 0f; session.State != GameSession.Mode.Playing && t < 15f; t += Time.unscaledDeltaTime) yield return null;
            // Only one cell about, held 12 m to the camera's right.
            foreach (ImmuneAgent a in ImmuneAgent.All.ToArray()) a.gameObject.SetActive(false);
            Neutrophil n = Object.FindObjectsByType<Neutrophil>(FindObjectsInactive.Include, FindObjectsSortMode.None).First();
            n.gameObject.SetActive(true);
            Camera cam = Camera.main;
            yield return null;
            n.transform.position = cam.transform.position + cam.transform.right * 12f;
            for (float t = 0f; t < 2f; t += Time.deltaTime)
            {
                n.transform.position = cam.transform.position + cam.transform.right * 12f;
                yield return null;
            }
            AudioSource v = AgentVoices.Current.VoiceOf(n);
            Assert.That(v, Is.Not.Null, "it has a voice");
            Assert.That(v.clip.name, Is.EqualTo("neutrophil_loop"));
            Assert.That(v.volume, Is.GreaterThan(0.1f));
            Assert.That(v.panStereo, Is.GreaterThan(0.4f), "from the right");

            // Far away: it fades out and lets the voice go.
            for (float t = 0f; t < 2.5f; t += Time.deltaTime)
            {
                n.transform.position = cam.transform.position + cam.transform.forward * 200f;
                yield return null;
            }
            AudioSource still = AgentVoices.Current.VoiceOf(n);
            Assert.That(still == null || still.volume < 0.01f, Is.True, "gone when far");
        }
    }
}
