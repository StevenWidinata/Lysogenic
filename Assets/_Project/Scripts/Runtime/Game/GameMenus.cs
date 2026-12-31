using Lysogenic.Core;
using Lysogenic.World;
using Lysogenic.Audio;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lysogenic.Game
{
    /// <summary>
    /// The title screen (continue / new game), the pause menu, the fade between zones, the gate prompt and a small
    /// "saved" note, in the game's UI style (<see cref="UiStyle"/>).
    /// </summary>
    public sealed class GameMenus : MonoBehaviour
    {
        [SerializeField] private GameSession session;
        [SerializeField] private Transform playerTransform;

        private InputAction pause;
        private InputActionMap playerMap;
        private bool confirmNew;
        private GUIStyle heading, small, note, prompt;

        public bool Paused { get; private set; }

        public void Configure(GameSession gameSession, Transform player)
        {
            session = gameSession;
            playerTransform = player;
        }

        private void Awake()
        {
            pause = InputSystem.actions.FindAction("Player/Pause", true);
            playerMap = InputSystem.actions.FindActionMap("Player", true);
        }

        private void OnEnable() => PointerGate.Hold();

        private void OnDisable()
        {
            if (Paused) SetPaused(false);
            PointerGate.Release();
        }

        private void Update()
        {
            if (session == null) return;
            bool onTitle = session.State == GameSession.Mode.Title;
            if (onTitle != wasTitle)
            {
                // The title needs the mouse; play gives it back.
                if (onTitle) PointerGate.Hold(); else PointerGate.Release();
                wasTitle = onTitle;
                savedEnding = null;
                confirmNext = false;
            }
            // Esc closes the mutation screen, the notebook or the body map rather than pausing.
            bool screenHasIt = (MutationScreen.Current != null && MutationScreen.Current.HoldsPause)
                || (NotebookScreen.Current != null && NotebookScreen.Current.HoldsPause)
                || (BodyMapScreen.Current != null && BodyMapScreen.Current.HoldsPause)
                || (EndingScreen.Current != null && EndingScreen.Current.HoldsPause);
            // Esc in the settings goes back to the menu under them (but not the Esc that cancelled a key change).
            bool back = pause.WasPressedThisFrame() || UiNav.BackPressed
                        || (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && !pause.enabled);
            if (SettingsScreen.IsOpen)
            {
                if (back && !Bindings.IsListening && Time.unscaledTime - Bindings.ListenEndedAt > 0.2f) SettingsScreen.Close();
                if (session.State == GameSession.Mode.Playing && !Paused) SettingsScreen.Close();
                return;
            }
            // Esc on the difficulty sheet goes back to the title.
            if (DifficultyScreen.IsOpen)
            {
                if (back || !onTitle) DifficultyScreen.Close();
                return;
            }
            // Esc on the how-to-play sheet goes back to the title or the pause menu under it.
            if (HowToPlay.IsOpen)
            {
                if (back) HowToPlay.Close();
                if (session.State == GameSession.Mode.Playing && !Paused) HowToPlay.Close();
                return;
            }
            if (session.State == GameSession.Mode.Playing && pause.WasPressedThisFrame() && !screenHasIt) SetPaused(!Paused);
            else if (Paused && UiNav.BackPressed) SetPaused(false);
            if (session.State != GameSession.Mode.Playing && Paused) SetPaused(false);
        }

        private bool wasTitle = true;
        private string savedEnding;
        private bool confirmNext;

        public void SetPaused(bool on)
        {
            if (on == Paused) return;
            Paused = on;
            if (session != null && session.State == GameSession.Mode.Playing) Sound.Play(on ? Sfx.UiOpen : Sfx.UiClose, 0.5f);
            if (!on) AudioMix.Save();
            Time.timeScale = on ? 0f : 1f;
            // Everything but Pause stops listening, so a click on the menu doesn't dock or scan.
            foreach (InputAction a in playerMap.actions)
            {
                if (a == pause) continue;
                if (on) a.Disable(); else a.Enable();
            }
            if (on) PointerGate.Hold(); else PointerGate.Release();
            if (on) UiNav.Reset();
            if (!on && HowToPlay.Showing == HowToPlay.From.Pause) HowToPlay.Close();
            confirmNew = false;
        }

        private void OnGUI()
        {
            if (session == null) return;
            UiStyle.Begin();
            MakeStyles();
            GUI.depth = -10;

            if (session.Fade > 0f) UiStyle.Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.06f, 0.03f, 0.08f, session.Fade));

            switch (session.State)
            {
                case GameSession.Mode.Title:
                    Title();
                    break;
                case GameSession.Mode.Playing:
                    if (Paused) PauseMenu();
                    else
                    {
                        GatePrompt();
                        if (Time.unscaledTime - session.LastSavedAt < 2f)
                        {
                            var r = new Rect(Screen.width - 112f, 120f, 96f, 28f);
                            UiStyle.PlateAt(r);
                            GUI.Label(r, "Saved", small);
                        }
                    }
                    break;
            }
            SettingsScreen.Draw();
        }

        private void Title()
        {
            float w = 320f, x = (Screen.width - w) * 0.5f, y = Screen.height * 0.26f;
            UiStyle.InkedHeadline(new Rect(x - 200f, y, w + 400f, 90f), "Lysogenic", UiStyle.Hero, UiStyle.Mint);
            y += 130f;
            if (SettingsScreen.IsOpen) return;
            // New game asks how hard the body should fight, then shows how to play.
            if (DifficultyScreen.IsOpen)
            {
                if (DifficultyScreen.Draw()) HowToPlay.Open(HowToPlay.From.Title);
                return;
            }
            // Its buttons start the game, with or without the guided first minute.
            if (HowToPlay.IsOpen)
            {
                HowToPlay.Choice c = HowToPlay.Draw();
                if (c == HowToPlay.Choice.Start || c == HowToPlay.Choice.StartWithoutTutorial)
                {
                    GuidedStart.Arm(c == HowToPlay.Choice.Start);
                    session.NewGame();
                }
                return;
            }
            // The anatomy chart's callout, pointing out the virus swimming behind the title.
            if (session.Fade < 0.3f && TitleBackdrop.Current != null && TitleBackdrop.Current.HeroOnScreen(out Vector2 head))
            {
                // Up and away from the title, on whichever side the virus is.
                bool left = head.x < Screen.width * 0.5f;
                var at = new Vector2(left ? Mathf.Max(150f, head.x - 50f) : Mathf.Min(head.x + 50f, Screen.width - 150f), Mathf.Max(40f, head.y - 110f));
                UiStyle.Callout(head, at, "that's you", UiStyle.Ink, UiStyle.Heading);
            }
            if (session.HasSave)
            {
                if (UiStyle.Button(new Rect(x, y, w, 48f), "Continue", primary: true)) session.Continue();
                y += 60f;
            }
            // On from the ending the saved game reached (31.5). Read once each time the title comes up.
            savedEnding ??= GameSession.SavedEnding() ?? "";
            if (savedEnding != "" && !confirmNew)
            {
                if (!confirmNext)
                {
                    if (UiStyle.Button(new Rect(x, y, w, 48f), "New game+")) confirmNext = true;
                    y += 60f;
                }
                else
                {
                    UiStyle.PlateAt(new Rect(x - 40f, y - 4f, w + 80f, 24f));
                    GUI.Label(new Rect(x - 40f, y - 6f, w + 80f, 26f), "You keep your level and mutations. This body ends.", small);
                    if (UiStyle.Button(new Rect(x, y + 26f, w * 0.48f, 44f), "Move on")) { confirmNext = false; session.NextGame(); }
                    if (UiStyle.Button(new Rect(x + w * 0.52f, y + 26f, w * 0.48f, 44f), "Stay", primary: true)) confirmNext = false;
                    y += 84f;
                }
            }
            if (!confirmNew)
            {
                if (UiStyle.Button(new Rect(x, y, w, 48f), "New game", primary: !session.HasSave))
                {
                    if (session.HasSave) confirmNew = true;
                    else DifficultyScreen.Open();
                }
            }
            else
            {
                var note = new Rect(x - 40f, y - 6f, w + 80f, 26f);
                UiStyle.PlateAt(new Rect(x, y - 4f, w, 24f));
                GUI.Label(note, "This replaces your saved game", small);
                if (UiStyle.Button(new Rect(x, y + 26f, w * 0.48f, 44f), "Start over")) { confirmNew = false; DifficultyScreen.Open(); }
                if (UiStyle.Button(new Rect(x + w * 0.52f, y + 26f, w * 0.48f, 44f), "Keep it", primary: true)) confirmNew = false;
            }
            y += confirmNew ? 84f : 60f;
            if (UiStyle.Button(new Rect(x, y, w, 44f), "Settings", size: UiStyle.Large)) SettingsScreen.Open();
            if (Feedback.Available)
            {
                y += 56f;
                if (UiStyle.Button(new Rect(x, y, w, 44f), FeedbackLabel, size: Feedback.WasBlocked ? UiStyle.Body : UiStyle.Large)) Feedback.Open();
            }
            if (!Application.isEditor && Application.platform != RuntimePlatform.WebGLPlayer)
            {
                y += 56f;
                if (UiStyle.Button(new Rect(x, y, w, 40f), "Quit", size: UiStyle.Body + 1)) Application.Quit();
            }
        }

        /// <summary>A gamepad press can't open a tab in the browser, so then it asks for the mouse.</summary>
        private static string FeedbackLabel => Feedback.WasBlocked ? "Click here with the mouse to open it" : "Give feedback";

        private void PauseMenu()
        {
            UiStyle.DimScreen();
            if (SettingsScreen.IsOpen) return;
            if (HowToPlay.IsOpen)
            {
                if (HowToPlay.Draw() == HowToPlay.Choice.Tutorial)
                {
                    SetPaused(false);
                    if (GuidedStart.Current != null) GuidedStart.Current.Begin();
                }
                return;
            }
            int buttons = 5 + (GuidedStart.Active ? 1 : 0) + (session.CanRestartOrgan ? 1 : 0) + (BodyMapScreen.Current != null ? 1 : 0) + (NotebookScreen.Current != null ? 1 : 0) + (Feedback.Available ? 1 : 0);
            float w = 400f, h = 72f + buttons * 52f + 64f;
            var r = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
            UiStyle.Sheet(r);
            GUI.Label(new Rect(r.x, r.y + 18f, r.width, 40f), "Paused", heading);
            float y = r.y + 72f, bx = r.x + 28f, bw = r.width - 56f;
            if (UiStyle.Button(new Rect(bx, y, bw, 42f), "Resume", primary: true)) SetPaused(false);
            y += 52f;
            if (BodyMapScreen.Current != null)
            {
                if (UiStyle.Button(new Rect(bx, y, bw, 42f), "Body map")) { SetPaused(false); BodyMapScreen.Current.Open(); }
                y += 52f;
            }
            if (NotebookScreen.Current != null)
            {
                if (UiStyle.Button(new Rect(bx, y, bw, 42f), "Notebook")) { SetPaused(false); NotebookScreen.Current.Open(); }
                y += 52f;
            }
            if (UiStyle.Button(new Rect(bx, y, bw, 42f), "How to play")) HowToPlay.Open(HowToPlay.From.Pause);
            y += 52f;
            if (GuidedStart.Active)
            {
                if (UiStyle.Button(new Rect(bx, y, bw, 42f), "Skip tutorial")) { GuidedStart.Current.Skip(); SetPaused(false); }
                y += 52f;
            }
            if (UiStyle.Button(new Rect(bx, y, bw, 42f), "Settings")) SettingsScreen.Open();
            y += 52f;
            if (UiStyle.Button(new Rect(bx, y, bw, 42f), "Save")) session.SaveNow();
            y += 52f;
            if (Feedback.Available)
            {
                if (UiStyle.Button(new Rect(bx, y, bw, 42f), FeedbackLabel, size: Feedback.WasBlocked ? UiStyle.Body : UiStyle.Large)) Feedback.Open();
                y += 52f;
            }
            if (session.CanRestartOrgan)
            {
                if (UiStyle.Button(new Rect(bx, y, bw, 42f), "Restart this organ")) { SetPaused(false); session.RestartOrgan(); }
                y += 52f;
            }
            if (UiStyle.Button(new Rect(bx, y, bw, 42f), "Save and quit to title")) { SetPaused(false); session.QuitToTitle(); }
            y += 60f;
            GUI.Label(new Rect(r.x + 24f, y, r.width - 48f, 40f), "The game also saves when you leave a zone or enter a cell.", note);
        }

        private void GatePrompt()
        {
            if (playerTransform == null) return;
            ZoneGate g = ZoneGate.Nearest(playerTransform.position, 9f);
            if (g == null) return;
            string text = !g.IsOpen ? g.LockedReason
                : !g.LeadsSomewhere ? $"Open, but {g.Label} isn't built yet."
                : $"Swim through to go to {g.Label}";
            // Wide enough for a locked gate's full reason; wraps on narrow screens.
            float w = Mathf.Min(760f, Screen.width - 40f);
            float h = Mathf.Max(36f, prompt.CalcHeight(new GUIContent(text), w) + 14f);
            var r = new Rect((Screen.width - w) * 0.5f, Screen.height * 0.18f, w, h);
            UiStyle.Toast(r, g.IsOpen ? UiStyle.Mint : UiStyle.Coral);
            GUI.Label(r, text, prompt);
        }

        private void MakeStyles()
        {
            if (heading != null) return;
            heading = UiStyle.Headline(UiStyle.Title, UiStyle.Ink, TextAnchor.MiddleCenter);
            small = UiStyle.Label(UiStyle.Small, UiStyle.PlateText, TextAnchor.MiddleCenter);
            note = UiStyle.Label(UiStyle.Small, UiStyle.InkSoft, TextAnchor.UpperCenter, wrap: true);
            prompt = UiStyle.Label(UiStyle.Body, UiStyle.PlateText, TextAnchor.MiddleCenter, wrap: true);
            prompt.padding = new RectOffset(20, 14, 0, 0);
        }
    }
}
