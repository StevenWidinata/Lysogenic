using System.Collections;
using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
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
            HowToPlay.Close();
            DifficultyScreen.Close();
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

        /// <summary>Phase 22.6a: B on the how-to-play sheet goes back to the pause menu, not on to play.</summary>
        [UnityTest]
        public IEnumerator BOnHowToPlayGoesBackToThePauseMenu()
        {
            yield return StartGame();
            var menus = Object.FindFirstObjectByType<GameMenus>();
            Prompts.Forced = Prompts.Device.Gamepad;
            menus.SetPaused(true);
            HowToPlay.Open(HowToPlay.From.Pause);
            yield return null;
            UiNav.Simulate(back: true);
            for (int i = 0; i < 3; i++) yield return null;
            Assert.That(HowToPlay.IsOpen, Is.False, "B closes how to play");
            Assert.That(menus.Paused, Is.True, "back on the pause menu");
            HowToPlay.Open(HowToPlay.From.Pause);
            menus.SetPaused(false);
            Assert.That(HowToPlay.IsOpen, Is.False, "resuming shuts the sheet too");
        }

        /// <summary>Phase 22.6a: New game on the title shows how to play first, and the game hasn't started under it.</summary>
        [UnityTest]
        public IEnumerator HowToPlayOnTheTitleWaitsForStart()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            HowToPlay.Open(HowToPlay.From.Title);
            for (int i = 0; i < 10; i++) yield return null;
            Assert.That(session.State, Is.EqualTo(GameSession.Mode.Title), "still on the title under the sheet");
            UiNav.Simulate(back: true);
            for (int i = 0; i < 3; i++) yield return null;
            Assert.That(HowToPlay.IsOpen, Is.False, "B goes back to the title");
            Assert.That(session.State, Is.EqualTo(GameSession.Mode.Title));
        }

        /// <summary>Phase 32.2: New game asks for a difficulty first; B goes back to the title and nothing has started.</summary>
        [UnityTest]
        public IEnumerator BOnTheDifficultySheetGoesBackToTheTitle()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            DifficultyScreen.Open();
            for (int i = 0; i < 10; i++) yield return null;
            Assert.That(DifficultyScreen.IsOpen, Is.True, "it waits for you to pick");
            UiNav.Simulate(back: true);
            for (int i = 0; i < 3; i++) yield return null;
            Assert.That(DifficultyScreen.IsOpen, Is.False, "B goes back to the title");
            Assert.That(HowToPlay.IsOpen, Is.False, "not on to how to play");
            Assert.That(GameSession.Current.State, Is.EqualTo(GameSession.Mode.Title));
        }

        /// <summary>Phase 22.5: the d-pad opens the mutation tree, then moves the ring in it without closing it; B closes it.</summary>
        [UnityTest]
        public IEnumerator TheDpadMovesInTheMutationTreeWithoutClosingIt()
        {
            yield return StartGame();
            Gamepad pad = InputSystem.AddDevice<Gamepad>();
            var focusWas = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            try
            {
                MutationScreen tree = MutationScreen.Current;
                tree.OpenPreview();
                yield return null;
                yield return Press(pad, GamepadButton.DpadDown);
                Assert.That(tree.IsOpen, Is.True, "the d-pad moves the ring, it doesn't close the tree");
                yield return Press(pad, GamepadButton.East);
                Assert.That(tree.IsOpen, Is.False, "B closes it");
            }
            finally
            {
                InputSystem.RemoveDevice(pad);
                InputSystem.settings.backgroundBehavior = focusWas;
            }
        }

        private static IEnumerator Press(Gamepad pad, GamepadButton button)
        {
            InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(button));
            for (int i = 0; i < 2; i++) yield return null;
            InputSystem.QueueStateEvent(pad, new GamepadState());
            for (int i = 0; i < 2; i++) yield return null;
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
            // To Settings (Resume, then the grid column by column: Map, Germs, Notebook, Mutations, Combos, How to play) and press A.
            for (int i = 0; i < 8; i++) UiNav.Simulate(move: 1);
            UiNav.Simulate(submit: true);
            for (int i = 0; i < 3; i++) yield return null;
            Assert.That(SettingsScreen.IsOpen, Is.True, "A on Settings opens the settings");
        }
    }
}
