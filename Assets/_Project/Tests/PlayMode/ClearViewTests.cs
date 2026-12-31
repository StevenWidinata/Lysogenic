using System.Collections;
using System.Linq;
using NUnit.Framework;
using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Immune;
using Lysogenic.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>A cell that swims through the camera isn't drawn while the camera is inside it, and comes back after.</summary>
    public sealed class ClearViewTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-clearview-test";
            SaveStore.Delete();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Explored.Restore(null);
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            Time.timeScale = 1f;
            yield return SceneReset.ToEmpty();
        }

        [UnityTest]
        public IEnumerator ACellRoundTheCameraIsNotDrawnUntilItHasPassed()
        {
            yield return NewGame();
            ImmuneAgent cell = ImmuneAgent.All.First();
            Renderer[] looks = cell.GetComponentsInChildren<Renderer>(true);
            Assert.That(looks, Is.Not.Empty);
            ImmuneAgent.KeepClearOf(cell.transform.position);
            Assert.That(looks.All(r => r.forceRenderingOff), Is.True, "the camera is inside it");
            ImmuneAgent.KeepClearOf(cell.transform.position + Vector3.up * (cell.BodyRadius * 1.15f + 0.3f));
            Assert.That(looks.All(r => r.forceRenderingOff), Is.True, "no flicker at the edge");
            ImmuneAgent.KeepClearOf(cell.transform.position + Vector3.up * (cell.BodyRadius + 5f));
            Assert.That(looks.Any(r => r.forceRenderingOff), Is.False, "drawn again");
        }

        [UnityTest]
        public IEnumerator MucusLetsYouBeWhenYouHaveJustArrived()
        {
            yield return NewGame();
            MucusPatch blob = Object.FindObjectsByType<MucusPatch>(FindObjectsSortMode.None).First();
            Assert.That(MucusPatch.ClearAt(blob.GetComponent<Collider>().bounds.center, 0.8f), Is.False);
            MucusPatch.LetBe(4f);
            ImmuneTarget.Current.GetComponent<Lysogenic.Movement.SwimController>().Teleport(blob.GetComponent<Collider>().bounds.center);
            yield return new WaitForSeconds(0.5f);
            Assert.That(MucusPatch.Holding, Is.Null);
        }

        private static IEnumerator NewGame()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession.Current.NewGame();
            for (float t = 0f; GameSession.Current.State != GameSession.Mode.Playing && t < 20f; t += Time.unscaledDeltaTime) yield return null;
            BreathedIn.Current?.Stop();
            yield return null;
        }
    }
}
