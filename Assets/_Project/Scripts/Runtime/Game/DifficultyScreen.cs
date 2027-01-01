using Lysogenic.Core;
using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>
    /// New game's first question (Phase 32.2): how hard the body fights. Three buttons, each with what it changes, and the
    /// one you played last ticked. It's the same setting as "Immune system" in the settings, so it can be changed at
    /// any time. Drawn by <see cref="GameMenus"/>, which shows how to play next.
    /// </summary>
    public static class DifficultyScreen
    {
        public const string Heading = "How hard should the body fight?";
        public const string Footer = "You can change this at any time, under Accessibility in the settings.";

        public static readonly string[] Names = { "Gentle", "Normal", "Fierce" };

        public static bool IsOpen { get; private set; }

        private static GUIStyle about, footer;
        private static bool focusPick;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => IsOpen = false;

        /// <summary>What a difficulty changes, in a line or two.</summary>
        public static string About(ImmuneDifficulty d) => d switch
        {
            ImmuneDifficulty.Gentle => "Immune cells are slower to notice you and hit softer. Chases are slower, a boss stays hurt when it beats you, and the fever and antibodies come an organ later.",
            ImmuneDifficulty.Fierce => "Immune cells notice you sooner and hit harder. Chases are faster, a boss gives you less time to strike, and every defence comes an organ sooner.",
            _ => "The immune system as it's meant to be played.",
        };

        public static void Open()
        {
            IsOpen = true;
            focusPick = true;
            UiNav.Reset(focusFirst: false);
        }

        public static void Close() => IsOpen = false;

        /// <summary>Draws the sheet in the middle of the screen. True once a difficulty has been picked.</summary>
        public static bool Draw()
        {
            if (!IsOpen) return false;
            MakeStyles();
            const float buttonH = 48f, gap = 14f;
            float w = Mathf.Min(640f, Screen.width - 32f), inner = w - 52f;
            float footH = footer.CalcHeight(new GUIContent(Footer), inner);
            float h = UiStyle.TitleH + 24f + footH + 14f + 44f + 22f;
            for (int i = 0; i < Names.Length; i++) h += buttonH + 6f + AboutHeight(i, inner) + gap;
            var r = new Rect((Screen.width - w) * 0.5f, Mathf.Max(12f, (Screen.height - h) * 0.5f), w, h);

            UiStyle.DimScreen(0.6f);
            Rect page = UiStyle.Window(r, Section.Combos, Heading);
            // On a gamepad the ring starts on the one you played last.
            if (focusPick && Prompts.UsingGamepad) UiNav.MoveTo((int)GameSettings.Difficulty);
            focusPick = false;
            float x = page.x, y = page.y;
            bool picked = false;
            for (int i = 0; i < Names.Length; i++)
            {
                var d = (ImmuneDifficulty)i;
                if (UiStyle.Button(new Rect(x, y, inner, buttonH), Names[i], tint: i == 0 ? UiStyle.Go : i == 1 ? UiStyle.Gold : UiStyle.Leave, icon: GameSettings.Difficulty == d ? "check" : null))
                {
                    GameSettings.Difficulty = d;
                    picked = true;
                }
                y += buttonH + 6f;
                float aboutH = AboutHeight(i, inner);
                GUI.Label(new Rect(x + 4f, y, inner - 8f, aboutH), About(d), about);
                y += aboutH + gap;
            }
            GUI.Label(new Rect(x, y, inner, footH), Footer, footer);
            y += footH + 14f;
            if (UiStyle.Button(new Rect(x, y, inner, 44f), "Back") || picked) Close();
            return picked;
        }

        private static float AboutHeight(int i, float inner) => about.CalcHeight(new GUIContent(About((ImmuneDifficulty)i)), inner - 8f);

        private static void MakeStyles()
        {
            if (about != null) return;
            about = UiStyle.Label(UiStyle.Body, UiStyle.Ink, TextAnchor.UpperLeft, wrap: true);
            footer = UiStyle.Label(UiStyle.Small, UiStyle.InkSoft, TextAnchor.UpperCenter, wrap: true);
        }
    }
}
