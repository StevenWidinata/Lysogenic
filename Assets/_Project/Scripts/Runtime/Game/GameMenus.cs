using Lysogenic.Core;
using Lysogenic.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lysogenic.Game
{
    /// <summary>
    /// The title screen (continue / new game), the pause menu, the fade between zones, the gate prompt and a small
    /// "saved" note. Plain placeholder look: the real menus come with the UI pass.
    /// </summary>
    public sealed class GameMenus : MonoBehaviour
    {
        private static readonly Color Paper = new(0.96f, 0.94f, 0.88f);
        private static readonly Color Ink = new(0.16f, 0.13f, 0.18f);
        private static readonly Color Mint = new(0.55f, 0.95f, 0.78f);
        private static readonly Color Coral = new(0.93f, 0.38f, 0.34f);

        [SerializeField] private GameSession session;
        [SerializeField] private Transform playerTransform;

        private InputAction pause;
        private InputActionMap playerMap;
        private bool confirmNew;
        private GUIStyle title, button, small, prompt;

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
            }
            // Esc closes the mutation screen, the notebook or the body map rather than pausing.
            bool screenHasIt = (MutationScreen.Current != null && MutationScreen.Current.HoldsPause)
                || (NotebookScreen.Current != null && NotebookScreen.Current.HoldsPause)
                || (BodyMapScreen.Current != null && BodyMapScreen.Current.HoldsPause);
            if (session.State == GameSession.Mode.Playing && pause.WasPressedThisFrame() && !screenHasIt) SetPaused(!Paused);
            if (session.State != GameSession.Mode.Playing && Paused) SetPaused(false);
        }

        private bool wasTitle = true;

        public void SetPaused(bool on)
        {
            if (on == Paused) return;
            Paused = on;
            Time.timeScale = on ? 0f : 1f;
            // Everything but Pause stops listening, so a click on the menu doesn't dock or scan.
            foreach (InputAction a in playerMap.actions)
            {
                if (a == pause) continue;
                if (on) a.Disable(); else a.Enable();
            }
            if (on) PointerGate.Hold(); else PointerGate.Release();
            confirmNew = false;
        }

        private void OnGUI()
        {
            if (session == null) return;
            MakeStyles();
            GUI.depth = -10;

            if (session.Fade > 0f) Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.06f, 0.04f, 0.05f, session.Fade));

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
                            GUI.Label(new Rect(Screen.width - 120f, 120f, 104f, 20f), "Saved", small);
                    }
                    break;
            }
        }

        private void Title()
        {
            float w = 320f, x = (Screen.width - w) * 0.5f, y = Screen.height * 0.3f;
            GUI.Label(new Rect(x - 100f, y, w + 200f, 60f), "Lysogenic", title);
            y += 90f;
            if (session.HasSave)
            {
                if (GUI.Button(new Rect(x, y, w, 44f), "Continue", button)) session.Continue();
                y += 56f;
            }
            if (!confirmNew)
            {
                if (GUI.Button(new Rect(x, y, w, 44f), "New game", button))
                {
                    if (session.HasSave) confirmNew = true;
                    else session.NewGame();
                }
            }
            else
            {
                GUI.Label(new Rect(x - 40f, y - 2f, w + 80f, 22f), "This replaces your saved game.", small);
                if (GUI.Button(new Rect(x, y + 22f, w * 0.48f, 40f), "Start over", button)) { confirmNew = false; session.NewGame(); }
                if (GUI.Button(new Rect(x + w * 0.52f, y + 22f, w * 0.48f, 40f), "Keep it", button)) confirmNew = false;
            }
            if (!Application.isEditor && Application.platform != RuntimePlatform.WebGLPlayer)
            {
                y += 68f;
                if (GUI.Button(new Rect(x, y, w, 36f), "Quit", button)) Application.Quit();
            }
        }

        private void PauseMenu()
        {
            Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.5f));
            float w = 340f, h = session.CanRestartOrgan ? 370f : 318f;
            var r = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
            Fill(r, Paper);
            var t = new GUIStyle(title) { fontSize = 22 };
            t.normal.textColor = Ink;
            GUI.Label(new Rect(r.x, r.y + 14f, r.width, 30f), "Paused", t);
            float y = r.y + 60f, bx = r.x + 24f, bw = r.width - 48f;
            if (GUI.Button(new Rect(bx, y, bw, 40f), "Resume", button)) SetPaused(false);
            y += 52f;
            if (GUI.Button(new Rect(bx, y, bw, 40f), "Save", button)) session.SaveNow();
            y += 52f;
            if (session.CanRestartOrgan)
            {
                if (GUI.Button(new Rect(bx, y, bw, 40f), "Restart this organ", button)) { SetPaused(false); session.RestartOrgan(); }
                y += 52f;
            }
            if (GUI.Button(new Rect(bx, y, bw, 40f), "Save and quit to title", button)) { SetPaused(false); session.QuitToTitle(); }
            y += 52f;
            // Accessibility: breaking out of a macrophage by holding the ram key instead of mashing it.
            string breakFree = GameSettings.HoldToBreakFree ? "Break free: hold the key" : "Break free: mash the key";
            if (GUI.Button(new Rect(bx, y, bw, 40f), breakFree, button)) GameSettings.HoldToBreakFree = !GameSettings.HoldToBreakFree;
            y += 52f;
            var note = new GUIStyle(small) { alignment = TextAnchor.UpperCenter, wordWrap = true, fontSize = 12 };
            note.normal.textColor = Ink;
            GUI.Label(new Rect(r.x + 16f, y - 4f, r.width - 32f, 36f), "The game also saves when you leave a zone or enter a cell.", note);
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
            float h = Mathf.Max(30f, prompt.CalcHeight(new GUIContent(text), w) + 10f);
            var r = new Rect((Screen.width - w) * 0.5f, Screen.height * 0.18f, w, h);
            Fill(r, new Color(0f, 0f, 0f, 0.6f));
            Fill(new Rect(r.x, r.y, 3f, r.height), g.IsOpen ? Mint : Coral);
            GUI.Label(r, text, prompt);
        }

        private void MakeStyles()
        {
            if (title != null) return;
            title = new GUIStyle(GUI.skin.label) { fontSize = 46, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            title.normal.textColor = Paper;
            // Solid ink buttons with paper text, mint when pressed: readable on the paper panel and the dark title.
            button = new GUIStyle(GUI.skin.button) { fontSize = 17, border = new RectOffset(0, 0, 0, 0) };
            button.normal.background = Solid(Ink);
            button.hover.background = Solid(new Color(0.27f, 0.22f, 0.3f));
            button.focused.background = button.hover.background;
            button.active.background = Solid(Mint);
            button.normal.textColor = button.hover.textColor = button.focused.textColor = Paper;
            button.active.textColor = Ink;
            small = new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.MiddleCenter };
            small.normal.textColor = Paper;
            prompt = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleCenter, richText = true, wordWrap = true, padding = new RectOffset(12, 12, 0, 0) };
            prompt.normal.textColor = Color.white;
        }

        private static Texture2D Solid(Color c)
        {
            var t = new Texture2D(1, 1) { hideFlags = HideFlags.DontSave };
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        private static void Fill(Rect r, Color c)
        {
            Color was = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = was;
        }
    }
}
