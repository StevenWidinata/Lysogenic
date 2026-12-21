using System.Collections;
using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>Phase 22.2: the pause menu and the settings worked with a gamepad only (the d-pad, A and B).</summary>
    public sealed class GamepadMenuTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            Experience.Restore(0);
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-gamepad-menu-test";
            SaveStore.Delete();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Prompts.Forced = null;
            Time.timeScale = 1f;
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
        }

        /// <summary>B (Circle) goes back one screen at a time: the settings to the pause menu, the pause menu to play.</summary>
        [UnityTest]
        public IEnumerator BGoesBackAScreenAtATime()
        {
            yield return StartGame();
            var menus = Object.FindFirstObjectByType<GameMenus>();
            Assert.That(menus, Is.Not.Null);
            Prompts.Forced = Prompts.Device.Gamepad;
            menus.SetPaused(true);
            SettingsScreen.Open();
            yield return null;
            UiNav.Simulate(back: true);
            for (int i = 0; i < 3; i++) yield return null;
            Assert.That(SettingsScreen.IsOpen, Is.False, "B closes the settings");
            Assert.That(menus.Paused, Is.True, "back on the pause menu");
            UiNav.Simulate(back: true);
            for (int i = 0; i < 3; i++) yield return null;
            Assert.That(menus.Paused, Is.False, "B on the pause menu resumes");
        }

        /// <summary>The ring starts on Resume, the d-pad moves it, A presses what it's on. Needs IMGUI drawing (not headless).</summary>
        [UnityTest]
        public IEnumerator APressesWhatTheRingIsOn()
        {
            yield return StartGame();
            var menus = Object.FindFirstObjectByType<GameMenus>();
            Prompts.Forced = Prompts.Device.Gamepad;
            menus.SetPaused(true);
            for (int i = 0; i < 3; i++) yield return null;
            if (!UiNav.EverDrawn) Assert.Inconclusive("No IMGUI drawing in a headless run, so nothing can be pressed here; the browser check walks the menus.");
            Assert.That(UiNav.Focus, Is.EqualTo(0), "the pause menu opens with the ring on Resume");
            // Down to Settings (Resume, Body map, Settings) and press A.
            UiNav.Simulate(move: 1);
            UiNav.Simulate(move: 1);
            UiNav.Simulate(submit: true);
            for (int i = 0; i < 3; i++) yield return null;
            Assert.That(SettingsScreen.IsOpen, Is.True, "A on Settings opens the settings");
        }
    }
}
