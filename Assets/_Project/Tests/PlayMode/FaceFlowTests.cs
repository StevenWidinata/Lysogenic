using System.Collections;
using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Movement;
using Lysogenic.Progression;
using Lysogenic.Species;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>Phase 20.3b: the real player in the real lungs pulls the right face, blinks, and looks at what's near.</summary>
    public sealed class FaceFlowTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            Experience.Restore(0);
            PlayerSpecies.Restore(null, 0f);
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-face-test";
            SaveStore.Delete();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            PlayerSpecies.Restore(null, 0f);
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            yield return SceneReset.ToEmpty();
        }

        [UnityTest]
        public IEnumerator TheFaceFollowsWhatHappensToYou()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            for (float t = 0f; session.State != GameSession.Mode.Playing && t < 15f; t += Time.unscaledDeltaTime) yield return null;
            Assert.That(session.State, Is.EqualTo(GameSession.Mode.Playing));
            foreach (ImmuneAgent a in ImmuneAgent.All.ToArray()) a.gameObject.SetActive(false);

            GameObject player = GameObject.FindWithTag("Player");
            var face = player.GetComponentInChildren<FaceLook>();
            var target = player.GetComponent<ImmuneTarget>();
            Transform virus = face.transform.Find("Virus");
            yield return new WaitForSeconds(0.3f);
            Assert.That(face.Mood, Is.EqualTo(Mood.Calm));
            Assert.That(virus.Find("VR_Mouth").gameObject.activeSelf, Is.True);

            // It blinks within a few seconds (and waiting outlasts the arrival grace).
            float most = 0f;
            for (float until = Time.time + 6f; Time.time < until;) { yield return null; most = Mathf.Max(most, face.LidsShut); }
            Assert.That(most, Is.GreaterThan(0.5f), "it blinked");

            Assert.That(target.Strike(1, "Test", player.transform.position + Vector3.forward, 5f), Is.True);
            yield return null;
            yield return null;
            Assert.That(face.Mood, Is.EqualTo(Mood.Hurt));
            Assert.That(virus.Find("VR_ShutL").gameObject.activeSelf, Is.True, "eyes squeezed shut");
            Assert.That(virus.Find("VR_EyeL").gameObject.activeSelf, Is.False);
            Assert.That(virus.Find("VR_MouthWobble").gameObject.activeSelf, Is.True);
            yield return new WaitForSeconds(0.8f);
            Assert.That(face.Mood, Is.EqualTo(Mood.Calm), "and it gets over it");
            Assert.That(virus.Find("VR_EyeL").gameObject.activeSelf, Is.True);
            Assert.That(virus.Find("VR_ShutL").gameObject.activeSelf, Is.False);

            Assert.That(player.GetComponent<Lysogenic.Combat.SpikeRam>().TryRam(), Is.True);
            yield return null;
            yield return null;
            Assert.That(face.Mood, Is.EqualTo(Mood.Determined));
            yield return new WaitForSeconds(1.2f);

            // Something off to the right of its face: the pupils go there.
            player.GetComponent<SwimController>().EndBurst(Vector3.zero);
            var go = new GameObject("Passer-by");
            go.SetActive(false);
            go.AddComponent<Rigidbody>().isKinematic = true;
            var n = go.AddComponent<Neutrophil>();
            n.ConfigureBase("Passer-by", null, 0.7f);
            Vector3 right = face.transform.right;
            n.Place(player.transform.position + right * 6f + face.transform.forward * 2f, right);
            go.SetActive(true);
            yield return new WaitForSeconds(0.5f);
            Assert.That(face.Looking.x, Is.GreaterThan(0.4f), "eyes on the passer-by");
        }
    }
}
