using System.Collections;
using Lysogenic.Core;
using Lysogenic.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>
    /// The real air sacs breathe: the right membrane's doors open and shut with the lungs, its alveolus plugs the third
    /// way through on the inhale, and at every moment at least one way is clear. The left alveoli swell over their cells.
    /// </summary>
    public sealed class AirSacsTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-airsacs-test";
            SaveStore.Delete();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            Time.timeScale = 1f;
            yield return SceneReset.ToEmpty();
        }

        [UnityTest]
        public IEnumerator TheWayThroughTheMembraneChangesWithTheBreathButIsNeverShut()
        {
            yield return NewGame();
            Transform door = GameObject.Find("Breath Door 1,3 A").transform;
            Transform plug = GameObject.Find("Swelling Alveolus").transform;
            const float shutX = -8.75f, travel = 2.5f;

            float minOpen = 1f, maxOpen = 0f, minPlug = 99f, maxPlug = 0f;
            int blocked = 0;
            for (float t = 0f; t < 12f; t += 0.1f)
            {
                float open = Mathf.Clamp01((shutX - door.localPosition.x) / travel);
                float plugSize = plug.localScale.x;
                minOpen = Mathf.Min(minOpen, open);
                maxOpen = Mathf.Max(maxOpen, open);
                minPlug = Mathf.Min(minPlug, plugSize);
                maxPlug = Mathf.Max(maxPlug, plugSize);
                // The plug, 3 m behind its hole, reaches the hole once it's over 6 m across.
                if (open < 0.5f && plugSize >= 6f) blocked++;
                yield return new WaitForSeconds(0.1f);
            }
            Assert.That(maxOpen, Is.GreaterThan(0.8f), "the doors open on the inhale");
            Assert.That(minOpen, Is.LessThan(0.2f), "and shut on the exhale");
            Assert.That(maxPlug, Is.GreaterThan(6.5f), "the alveolus plugs its hole on the inhale");
            Assert.That(minPlug, Is.LessThan(5f), "and clears it on the exhale");
            Assert.That(blocked, Is.EqualTo(0), "there was always a way through");
        }

        [UnityTest]
        public IEnumerator TheLeftAlveoliSwellOverTheirCells()
        {
            yield return NewGame();
            Transform alv = GameObject.Find("Alveolus 1").transform;
            float min = 99f, max = 0f;
            for (float t = 0f; t < 10f; t += 0.1f)
            {
                min = Mathf.Min(min, alv.localScale.x);
                max = Mathf.Max(max, alv.localScale.x);
                yield return new WaitForSeconds(0.1f);
            }
            Assert.That(min, Is.LessThan(5f));
            Assert.That(max, Is.GreaterThan(7.5f));
        }

        private static IEnumerator NewGame()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            float t = 0f;
            while (session.State != GameSession.Mode.Playing && t < 15f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.That(session.ZoneName, Is.EqualTo("Zone_Lungs"));
        }
    }
}
