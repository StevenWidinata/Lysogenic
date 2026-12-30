using Lysogenic.Audio;
using Lysogenic.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lysogenic.Game
{
    /// <summary>
    /// The page an ending closes on (Phase 31.3): what became of you, how you played, and whether to stay or go back to
    /// the title. Time stands still under it. The game is saved before it opens, so either button is safe.
    /// </summary>
    public sealed class EndingScreen : MonoBehaviour
    {
        private InputActionMap playerMap;
        private InputAction pause;
        private string ending, how;
        private int closedFrame = -10;
        private GUIStyle head, body, note, last;

        public static EndingScreen Current { get; private set; }
        public bool IsOpen { get; private set; }
        public bool HoldsPause => IsOpen || closedFrame == Time.frameCount;
        public string Ending => ending;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        private void Awake()
        {
            pause = InputSystem.actions.FindAction("Player/Pause", true);
            playerMap = pause.actionMap;
        }

        private void OnEnable() => Current = this;

        private void OnDisable()
        {
            if (IsOpen) Close();
            if (Current == this) Current = null;
        }

        private void Update()
        {
            if (IsOpen && (pause.WasPressedThisFrame() || UiNav.BackPressed)) Close();
        }

        public void Open(string id)
        {
            if (IsOpen) return;
            IsOpen = true;
            ending = id;
            GameSession session = GameSession.Current;
            how = session == null ? "" : $"Day {session.Day}. {session.Style.Line}";
            UiNav.Reset();
            Sound.Play(Sfx.OrganTaken, 0.8f);
            Time.timeScale = 0f;
            foreach (InputAction a in playerMap.actions) if (a != pause) a.Disable();
            PointerGate.Hold();
        }

        /// <summary>Carry on playing in this host.</summary>
        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            closedFrame = Time.frameCount;
            Time.timeScale = 1f;
            foreach (InputAction a in playerMap.actions) a.Enable();
            PointerGate.Release();
        }

        public static string Title(string id) => id == SneezeRun.EndingId ? "Bless you" : "The end";

        public static string Story(string id) => id == SneezeRun.EndingId
            ? "Robin had come round with soup. They were leaning in to ask how the patient felt when the patient sneezed.\n\n"
              + "You were in it. So were a few thousand of your copies.\n\nRobin said \"bless you\", and breathed in."
            : "";

        private void OnGUI()
        {
            float veil = SneezeRun.Current != null ? SneezeRun.Current.Veil : 0f;
            if (!IsOpen && veil <= 0f) return;
            UiStyle.Begin();
            GUI.depth = -20;
            var dark = new Color(0.06f, 0.03f, 0.08f, IsOpen ? 1f : veil);
            UiStyle.Fill(new Rect(0f, 0f, Screen.width, Screen.height), dark);
            if (!IsOpen)
            {
                // The last thing you hear as you leave, on the black (the subtitles are under it).
                last ??= UiStyle.Label(UiStyle.Large, UiStyle.Paper, TextAnchor.MiddleCenter, wrap: true);
                if (HostVoice.Speaking && veil >= 1f) UiStyle.Print(new Rect(20f, 0f, Screen.width - 40f, Screen.height), HostVoice.Line, last);
                return;
            }

            head ??= UiStyle.Headline(UiStyle.Title, UiStyle.Ink);
            body ??= UiStyle.Label(UiStyle.Large, UiStyle.Ink, wrap: true);
            note ??= UiStyle.Label(UiStyle.Body, UiStyle.InkSoft, wrap: true);
            float w = Mathf.Min(580f, Screen.width - 30f), inner = w - 72f;
            string story = Story(ending);
            float storyH = body.CalcHeight(new GUIContent(story), inner), howH = note.CalcHeight(new GUIContent(how), inner);
            float h = 88f + storyH + 24f + howH + 28f + 104f + 24f;
            var r = new Rect((Screen.width - w) * 0.5f, Mathf.Max(10f, (Screen.height - h) * 0.5f), w, h);
            UiStyle.Sheet(r);
            float x = r.x + 36f, y = r.y + 28f;
            UiStyle.Print(new Rect(x, y, inner, 44f), Title(ending), head);
            y += 60f;
            UiStyle.Print(new Rect(x, y, inner, storyH), story, body);
            y += storyH + 24f;
            UiStyle.Print(new Rect(x, y, inner, howH), how, note);
            y += howH + 28f;
            if (UiStyle.Button(new Rect(x, y, inner, 42f), "Save and quit to title", primary: true))
            {
                Close();
                GameSession.Current?.QuitToTitle();
            }
            y += 52f;
            if (UiStyle.Button(new Rect(x, y, inner, 42f), "Keep playing in this host")) Close();
        }
    }
}
