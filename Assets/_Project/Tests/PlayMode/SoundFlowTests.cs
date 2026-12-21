using System.Collections;
using System.Linq;
using Lysogenic.Audio;
using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Infection;
using Lysogenic.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>Phase 21.1: in the real lungs, things that happen are heard, from their side, and the pause menu rustles.</summary>
    public sealed class SoundFlowTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            Experience.Restore(0);
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-sound-test";
            SaveStore.Delete();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            Experience.Restore(0);
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            yield return SceneReset.ToEmpty();
        }

        // (Batch mode has no sound device, so the test checks what the sound player chose rather than listening.)
        private static void Heard(Sfx sfx, string file)
        {
            Assert.That(Sound.Last, Is.EqualTo(sfx));
            Assert.That(Sound.LastClip, Is.Not.Null);
            StringAssert.StartsWith(file, Sound.LastClip.name);
            Assert.That(Sound.LastVolume, Is.GreaterThan(0.05f), "loud enough to hear");
        }

        [UnityTest]
        public IEnumerator BurstsLevelsAndThePauseMenuAreHeard()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            for (float t = 0f; session.State != GameSession.Mode.Playing && t < 15f; t += Time.unscaledDeltaTime) yield return null;
            Assert.That(session.State, Is.EqualTo(GameSession.Mode.Playing));
            yield return new WaitForSeconds(0.5f);

            // A cell bursting nearby is heard, from its side.
            Camera cam = Camera.main;
            HostCell cell = HostCell.Cells.OrderBy(c => (c.transform.position - cam.transform.position).sqrMagnitude).First(c => !c.IsGone);
            Assert.That(cell.InfectBySwarm(), Is.True);
            Sfx heard = Sfx.Fit;
            AudioClip clip = null;
            float pan = 0f;
            void OnBurst(HostCell c, int copies)
            {
                // Read straight after the cell's own sound, before the alarm and the rest join in.
                heard = Sound.Last;
                clip = Sound.LastClip;
                pan = Sound.LastPan;
            }
            HostCell.BurstOpen += OnBurst;
            try { Assert.That(cell.Burst(), Is.True); }
            finally { HostCell.BurstOpen -= OnBurst; }
            Assert.That(heard, Is.EqualTo(Sfx.Burst));
            StringAssert.StartsWith("burst", clip.name);
            float side = Vector3.Dot(cam.transform.right, (cell.transform.position - cam.transform.position).normalized);
            if (Mathf.Abs(side) > 0.2f) Assert.That(Mathf.Sign(pan), Is.EqualTo(Mathf.Sign(side)), "from its side");

            // A level: a run up the scale.
            Experience.Gain(LevelMath.ExpToNext(1), "test");
            Heard(Sfx.LevelUp, "level_up");

            // The pause menu slides in like paper, and out again.
            var menus = Object.FindAnyObjectByType<GameMenus>();
            menus.SetPaused(true);
            Heard(Sfx.UiOpen, "ui_open");
            menus.SetPaused(false);
            Heard(Sfx.UiClose, "ui_close");
        }
    }
}
