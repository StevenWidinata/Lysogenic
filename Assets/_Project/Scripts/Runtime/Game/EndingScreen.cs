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
            how = session == null ? "" : $"Day {session.Day}. {session.Style.Line} You keep your level, mutations and notebook in a new game+, but the next body already knows your shape.";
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

        private static string Friend => HostLines.Friend;

        /// <summary>What New Game+ is called after each ending (31.5).</summary>
        public static string Next(string id) => id == SneezeRun.EndingId ? $"New game+: start again in {Friend}" : "New game+: wake up, years later";

        public static string Title(string id) => id == SneezeRun.EndingId ? "Bless you" : id == HideRun.EndingId ? "Sleep well" : "The end";

        public static string Story(string id) => id == SneezeRun.EndingId
            ? $"{Friend} had come round with soup. They were leaning in to ask how the patient felt when the patient sneezed.\n\n"
              + $"You were in it. So were a few thousand of your copies.\n\n{Friend} said \"bless you\", and breathed in."
            : id == HideRun.EndingId
            ? $"The host got better. {Friend} came round with soup, they finished the pot, and by the next week nobody remembered the cold.\n\n"
              + "You're asleep in one nerve cell among billions. It will last as long as they do, and nothing is looking for you.\n\n"
              + "One day they'll be tired and run down. You might wake up then."
            : "";

        private void OnGUI()
        {
            float veil = SneezeRun.Current != null ? SneezeRun.Current.Veil : HideRun.Current != null ? HideRun.Current.Veil : 0f;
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
            float h = 88f + storyH + 24f + howH + 28f + 156f + 24f;
            var r = new Rect((Screen.width - w) * 0.5f, Mathf.Max(10f, (Screen.height - h) * 0.5f), w, h);
            UiStyle.Sheet(r);
            float x = r.x + 36f, y = r.y + 28f;
            UiStyle.Print(new Rect(x, y, inner, 44f), Title(ending), head);
            y += 60f;
            UiStyle.Print(new Rect(x, y, inner, storyH), story, body);
            y += storyH + 24f;
            UiStyle.Print(new Rect(x, y, inner, howH), how, note);
            y += howH + 28f;
            if (UiStyle.Button(new Rect(x, y, inner, 42f), Next(ending), primary: true))
            {
                Close();
                GameSession.Current?.NextGame();
            }
            y += 52f;
            if (UiStyle.Button(new Rect(x, y, inner, 42f), "Save and quit to title"))
            {
                Close();
                GameSession.Current?.QuitToTitle();
            }
            y += 52f;
            if (UiStyle.Button(new Rect(x, y, inner, 42f), "Keep playing in this host")) Close();
        }
    }
}
