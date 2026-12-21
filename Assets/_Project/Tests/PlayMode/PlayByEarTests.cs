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
    /// <summary>
    /// Phase 21's "done when": you can play by ear, hearing danger before you see it. In the real lungs, each kind of
    /// immune cell, put where the fog has hidden most of it, is still heard, from its side.
    /// </summary>
    public sealed class PlayByEarTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            Experience.Restore(0);
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-by-ear-test";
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
        public IEnumerator EveryImmuneCellIsHeardBeforeItIsSeen()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            for (float t = 0f; session.State != GameSession.Mode.Playing && t < 15f; t += Time.unscaledDeltaTime) yield return null;
            Assert.That(RenderSettings.fog, Is.True, "the lungs are foggy");
            float density = RenderSettings.fogDensity;
            Assert.That(density, Is.GreaterThan(0.005f));
            // Where the fog has hidden 60% of a thing (exponential fog: what's left is e^(-density * distance)).
            float hidden = Mathf.Log(1f / 0.4f) / density;
            Camera cam = Camera.main;

            var kinds = new System.Type[] { typeof(Macrophage), typeof(Neutrophil), typeof(TCell) };
            ImmuneAgent[] all = Object.FindObjectsByType<ImmuneAgent>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            int tried = 0;
            foreach (System.Type kind in kinds)
            {
                ImmuneAgent one = all.FirstOrDefault(a => a.GetType() == kind);
                if (one == null) continue;
                tried++;
                foreach (ImmuneAgent a in all) a.gameObject.SetActive(a == one);
                float d = Mathf.Min(hidden, AgentVoiceMath.Range(AgentVoices.KindOf(one)) * 0.8f);
                for (float t = 0f; t < 2.5f; t += Time.deltaTime)
                {
                    one.transform.position = cam.transform.position + cam.transform.right * d;
                    yield return null;
                }
                AudioSource v = AgentVoices.Current.VoiceOf(one);
                Assert.That(v, Is.Not.Null, $"a {kind.Name} {d:0} m off is heard");
                Assert.That(v.volume, Is.GreaterThan(0.03f), $"a {kind.Name} {d:0} m off is loud enough");
                Assert.That(v.panStereo, Is.GreaterThan(0.3f), "from its side");
                Assert.That(Mathf.Exp(-density * d), Is.LessThan(0.45f), "where the fog hides most of it");
            }
            Assert.That(tried, Is.GreaterThanOrEqualTo(2), "the lungs have immune cells to try");

            // The bloodstream's fog is thinner: things show from further off, so they're heard from further off too.
            session.Travel("Zone_Bloodstream", "from-lungs");
            yield return null;
            for (float t = 0f; session.State != GameSession.Mode.Playing && t < 15f; t += Time.unscaledDeltaTime) yield return null;
            yield return null;
            float thin = RenderSettings.fogDensity;
            Assert.That(thin, Is.LessThan(density), "the bloodstream is clearer");
            float far = Mathf.Log(1f / 0.4f) / thin;
            // (The bloodstream has no immune cells of its own yet, so its real fog is checked against the hearing range.)
            foreach (AgentVoices.Kind k in System.Enum.GetValues(typeof(AgentVoices.Kind)))
            {
                float range = AgentVoiceMath.Range(k, AgentVoiceMath.Fog);
                Assert.That(range, Is.GreaterThan(far * 1.3f), $"a {k} is heard past where the bloodstream's fog hides it");
                Assert.That(AgentVoiceMath.Base(k) * 0.5f * SoundMath.Falloff(far, range), Is.GreaterThan(0.03f), $"a patrolling {k} {far:0} m off is loud enough");
            }
        }
    }
}
