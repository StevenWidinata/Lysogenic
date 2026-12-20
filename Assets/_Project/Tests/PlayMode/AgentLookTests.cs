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
    /// <summary>Phase 20.4: a real neutrophil in the real lungs goes swirl-eyed when rammed, gets over it, and pops cleanly.</summary>
    public sealed class AgentLookTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            Experience.Restore(0);
            PlayerSpecies.Restore(null, 0f);
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-agent-look-test";
            SaveStore.Delete();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            yield return SceneReset.ToEmpty();
        }

        [UnityTest]
        public IEnumerator RammedItGoesSwirlEyedThenGetsOverItAndPopsWithNothingLeftBehind()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            for (float t = 0f; session.State != GameSession.Mode.Playing && t < 15f; t += Time.unscaledDeltaTime) yield return null;
            Assert.That(session.State, Is.EqualTo(GameSession.Mode.Playing));

            Neutrophil n = ImmuneAgent.All.OfType<Neutrophil>().First();
            var look = n.GetComponent<AgentLook>();
            Transform[] parts = n.GetComponentsInChildren<Transform>(true);
            Transform swirl = parts.First(p => p.name == "Swirl"), pupil = parts.First(p => p.name == "NE_PupilL");
            yield return null;
            Assert.That(look.Pose.Dizzy, Is.False);
            Assert.That(swirl.gameObject.activeSelf, Is.False);

            float radius = n.GetComponent<SphereCollider>().radius;
            n.TakeRam(0, n.transform.position - n.transform.forward, 0f, 0.4f);
            yield return null;
            yield return null;
            Assert.That(look.Pose.Dizzy, Is.True);
            Assert.That(swirl.gameObject.activeSelf, Is.True, "swirls for eyes");
            Assert.That(pupil.gameObject.activeSelf, Is.False);
            yield return new WaitForSeconds(0.6f);
            Assert.That(swirl.gameObject.activeSelf, Is.False, "over it");
            Assert.That(pupil.gameObject.activeSelf, Is.True);

            n.Pop();
            yield return null;
            yield return null;
            Assert.That(n.GetComponentsInChildren<Renderer>().Any(r => r.enabled && r.gameObject.activeInHierarchy), Is.False, "nothing of it still drawn");
            Assert.That(n.GetComponent<SphereCollider>().radius, Is.EqualTo(radius), "its body is its body: only the look moves");
        }
    }
}
