using Lysogenic.Audio;
using Lysogenic.Core;
using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>
    /// The settings sheet (Phase 22.1), opened from the title or the pause menu: four pages, Sound, Graphics, Controls
    /// and Accessibility, on one sheet. Every change takes effect at once and is kept between games
    /// (<see cref="GameSettings"/>, <see cref="AudioMix"/>, <see cref="Bindings"/>). Drawn by <see cref="GameMenus"/>.
    /// </summary>
    public static class SettingsScreen
    {
        public enum Page { Sound, Graphics, Controls, Accessibility }

        private static readonly string[] PageNames = { "Sound", "Graphics", "Controls", "Accessibility" };
        private static readonly string[] Qualities = { "Fast", "Balanced", "Sharp" };

        public static bool IsOpen { get; private set; }
        public static Page Current { get; set; }

        private static Vector2 scroll;
        private static GUIStyle note;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            IsOpen = false;
            Current = Page.Sound;
        }

        public static void Open(Page page = Page.Sound)
        {
            IsOpen = true;
            Current = page;
            UiNav.Reset();
            scroll = Vector2.zero;
            Sound.Play(Sfx.UiOpen, 0.5f);
        }

        public static void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            // The menu underneath starts on its main button again, not on whichever one shared this screen's last place.
            UiNav.Reset();
            Bindings.CancelListening();
            AudioMix.Save();
            GameSettings.Save();
            Bindings.Save();
            Sound.Play(Sfx.UiClose, 0.5f);
        }

        /// <summary>Draw the sheet over everything. Call from an OnGUI after <see cref="UiStyle.Begin"/>.</summary>
        public static void Draw()
        {
            if (!IsOpen) return;
            note ??= UiStyle.Label(UiStyle.Small, UiStyle.InkSoft, TextAnchor.UpperLeft, wrap: true);

            UiStyle.DimScreen();
            float w = Mathf.Min(660f, Screen.width - 32f), h = Mathf.Min(620f, Screen.height - 32f);
            var r = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
            UiStyle.Window(r, Section.Settings, "Settings");

            // The pages, as tabs along the top; on a gamepad the shoulder buttons flip them.
            if (UiNav.PageFlip != 0 && Event.current.type == EventType.Repaint && !Bindings.IsListening)
            {
                Bindings.CancelListening();
                Current = (Page)(((int)Current + UiNav.PageFlip + PageNames.Length) % PageNames.Length);
                // Straight to the page's first control: the tabs come before it.
                UiNav.MoveTo(PageNames.Length);
                scroll = Vector2.zero;
                Sound.Play(Sfx.UiMove, 0.5f);
            }
            float tx = r.x + 24f, tw = (r.width - 48f) / PageNames.Length;
            for (int i = 0; i < PageNames.Length; i++)
            {
                var b = new Rect(tx + i * tw + 2f, r.y + 76f, tw - 4f, 40f);
                if (UiStyle.Button(b, PageNames[i], tint: (int)Current == i ? Section.Settings.Light : null) && (int)Current != i)
                {
                    Bindings.CancelListening();
                    Current = (Page)i;
                    scroll = Vector2.zero;
                }
            }

            var body = new Rect(r.x + 24f, r.y + 130f, r.width - 48f, r.height - 130f - 80f);
            float contentH = Current switch { Page.Controls => ControlsHeight(), Page.Accessibility => 520f, _ => 260f };
            scroll = GUI.BeginScrollView(body, scroll, new Rect(0f, 0f, body.width - 16f, contentH));
            float cw = body.width - (contentH > body.height ? 16f : 0f);
            switch (Current)
            {
                case Page.Sound: SoundPage(cw); break;
                case Page.Graphics: GraphicsPage(cw); break;
                case Page.Controls: ControlsPage(cw); break;
                default: AccessibilityPage(cw); break;
            }
            GUI.EndScrollView();
            UiNav.KeepInView(ref scroll, body);

            float by = r.yMax - 66f, bw = (r.width - 60f) * 0.5f;
            if (UiStyle.Button(new Rect(r.x + 24f, by, bw, 44f), "Reset this page", tint: UiStyle.Careful)) ResetPage();
            if (UiStyle.Button(new Rect(r.xMax - 24f - bw, by, bw, 44f), "Done", primary: true, size: UiStyle.Body + 2)) Close();
        }

        private static void ResetPage()
        {
            switch (Current)
            {
                case Page.Sound: AudioMix.ResetToDefaults(); break;
                case Page.Graphics: GameSettings.Graphics = GraphicsQuality.Balanced; break;
                case Page.Controls:
                    GameSettings.LookSensitivity = 0.5f;
                    GameSettings.InvertLook = false;
                    Bindings.ResetAll();
                    break;
                default:
                    bool invert = GameSettings.InvertLook;
                    float look = GameSettings.LookSensitivity;
                    GraphicsQuality graphics = GameSettings.Graphics;
                    GameSettings.ResetAll();
                    GameSettings.InvertLook = invert;
                    GameSettings.LookSensitivity = look;
                    GameSettings.Graphics = graphics;
                    break;
            }
        }

        private static void SoundPage(float w)
        {
            float y = 4f;
            AudioMix.Master = UiStyle.Slider(new Rect(0f, y, w, 34f), "Volume", AudioMix.Master);
            y += 42f;
            AudioMix.Set(Bus.Music, UiStyle.Slider(new Rect(0f, y, w, 34f), "Music", AudioMix.Music));
            y += 42f;
            AudioMix.Set(Bus.Effects, UiStyle.Slider(new Rect(0f, y, w, 34f), "Effects", AudioMix.Effects));
            y += 42f;
            AudioMix.Set(Bus.Body, UiStyle.Slider(new Rect(0f, y, w, 34f), "The body", AudioMix.Body));
            y += 42f;
            AudioMix.Set(Bus.Voice, UiStyle.Slider(new Rect(0f, y, w, 34f), "The host", AudioMix.Voice));
            y += 46f;
            GUI.Label(new Rect(4f, y, w - 8f, 40f), "The body is the heartbeat, the breath and the blood. The host is the person you're inside, heard through their flesh.", note);
        }

        private static void GraphicsPage(float w)
        {
            float y = 4f;
            GameSettings.Graphics = (GraphicsQuality)UiStyle.Choice(new Rect(0f, y, w, 40f), "Picture", Qualities, (int)GameSettings.Graphics);
            y += 46f;
            string about = GameSettings.Graphics switch
            {
                GraphicsQuality.Fast => "Softer edges and no glow. Pick this if the game stutters.",
                GraphicsQuality.Sharp => "Full detail, with the distance gently out of focus. For a computer with its own graphics card.",
                _ => "Runs smoothly on most laptops.",
            };
            GUI.Label(new Rect(4f, y, w - 8f, 44f), about, note);
            y += 52f;
            GUI.Label(new Rect(4f, y, w - 8f, 60f), "Still slow? Check that graphics (hardware) acceleration is on in your browser's settings.", note);
        }

        private static float ControlsHeight() => 150f + Bindings.Rows.Count * 44f + 60f;

        private static void ControlsPage(float w)
        {
            float y = 4f;
            float s = GameSettings.LookSensitivity;
            float ns = UiStyle.Slider(new Rect(0f, y, w, 34f), "Look speed", s, $"{GameSettings.SensitivityScale(s):0.0#}x");
            if (!Mathf.Approximately(ns, s)) GameSettings.LookSensitivity = ns;
            y += 42f;
            GameSettings.InvertLook = UiStyle.Toggle(new Rect(0f, y, w, 38f), "Invert looking up and down", GameSettings.InvertLook);
            y += 50f;
            y = BindingRows.Draw(new Rect(0f, y, w, 0f));
        }

        private static void AccessibilityPage(float w)
        {
            float y = 4f;
            GameSettings.Subtitles = UiStyle.Toggle(new Rect(0f, y, w, 38f), "Subtitles for the host's voice", GameSettings.Subtitles);
            y += 44f;
            GameSettings.SoundCaptions = UiStyle.Toggle(new Rect(0f, y, w, 38f), "Sound captions (the host's room, immune cells you can hear)", GameSettings.SoundCaptions);
            y += 44f;
            GameSettings.LargeSubtitles = UiStyle.Toggle(new Rect(0f, y, w, 38f), "Large subtitles and captions", GameSettings.LargeSubtitles);
            y += 44f;
            GameSettings.ReduceMotion = UiStyle.Toggle(new Rect(0f, y, w, 38f), "Reduce motion (no camera shake, a steadier glow)", GameSettings.ReduceMotion);
            y += 44f;
            GameSettings.HoldToBreakFree = UiStyle.Toggle(new Rect(0f, y, w, 38f), "Hold the attack key to break free, instead of mashing it", GameSettings.HoldToBreakFree);
            y += 52f;
            GameSettings.Difficulty = (ImmuneDifficulty)UiStyle.Choice(new Rect(0f, y, w, 40f), "Immune system", DifficultyScreen.Names, (int)GameSettings.Difficulty);
            y += 46f;
            string about = DifficultyScreen.About(GameSettings.Difficulty);
            float aboutH = note.CalcHeight(new GUIContent(about), w - 8f);
            GUI.Label(new Rect(4f, y, w - 8f, aboutH), about, note);
            y += aboutH + 14f;
            GUI.Label(new Rect(4f, y, w - 8f, 60f), "Receptor shapes never rely on colour: each spike and socket has its own shape. Any setting can be changed at any time.", note);
        }
    }
}
