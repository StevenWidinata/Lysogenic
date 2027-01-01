using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>
    /// The how-to-play sheet (Phase 22.6a): what you are and what you're after in two lines, then the main controls,
    /// named as they're bound now on the device you last touched. New game shows it before play starts, with Start
    /// and Start without the tutorial; the pause menu shows it again with Back. Drawn by <see cref="GameMenus"/>.
    /// </summary>
    public static class HowToPlay
    {
        public enum From { None, Title, Pause }

        /// <summary>What the sheet's buttons did this frame.</summary>
        public enum Choice { None, Start, StartWithoutTutorial, Back, Tutorial }

        public const string Heading = "How to play";
        public const string Goal =
            "You're a virus, just breathed into someone's lungs. Get inside their cells and take the lungs over, before the immune system catches you.";
        public const string Footer = "The goal at the top of the screen always says what to do next. Press {Pause} to see this page again.";

        /// <summary>The controls, as prompt tokens (filled when drawn) and what they do.</summary>
        public static readonly (string Keys, string What)[] Rows =
        {
            ("{Look}", "look around: you swim the way you're looking"),
            ("{Move}", "swim"),
            ("{Vertical+} / {Vertical-}", "rise / sink"),
            ("hold {Scan}", "scan a cell: each new kind, before you dock"),
            ("{Dock}", "dock, then turn your spike to fit: {Turn}"),
            ("{Burst}", "burst the cell you're in, into copies of you"),
            ("{Ram}", "attack: click for a combo, hold for a heavy hit"),
            ("{Dash}", "dodge"),
            ("hold {Notebook}", "read about what you're looking at"),
            ("{Pause}", "pause: notebook, map, settings and this page"),
        };

        /// <summary>Where it was opened from, or None when it's shut.</summary>
        public static From Showing { get; private set; }
        public static bool IsOpen => Showing != From.None;

        private static GUIStyle goal, what, footer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Showing = From.None;
        }

        public static void Open(From from)
        {
            Showing = from;
            UiNav.Reset();
        }

        public static void Close() => Showing = From.None;

        /// <summary>Draws the sheet in the middle of the screen and returns what was pressed.</summary>
        public static Choice Draw()
        {
            if (!IsOpen) return Choice.None;
            MakeStyles();
            float w = Mathf.Min(720f, Screen.width - 32f);
            float inner = w - 52f;
            float goalH = goal.CalcHeight(new GUIContent(Goal), inner);
            float footH = footer.CalcHeight(new GUIContent(Lysogenic.Core.Prompts.Fill(Footer)), inner);
            bool fromTitle = Showing == From.Title;
            float rest = UiStyle.TitleH + 24f + goalH + 14f + 12f + footH + 16f + 48f + 22f;
            // A low window: the note at the foot goes first.
            bool foot = rest + Rows.Length * 24f <= Screen.height - 24f;
            if (!foot) rest -= footH + 16f;
            float rowH = Mathf.Clamp((Screen.height - 24f - rest) / Rows.Length, 24f, 40f);
            float h = rest + Rows.Length * rowH;
            var r = new Rect((Screen.width - w) * 0.5f, Mathf.Max(12f, (Screen.height - h) * 0.5f), w, h);

            UiStyle.DimScreen(0.6f);
            Rect page = UiStyle.Window(r, Section.HowTo, Heading);
            float x = page.x, y = page.y;
            GUI.Label(new Rect(x, y, inner, goalH), Goal, goal);
            y += goalH + 14f;
            UiStyle.Box(new Rect(x, y - 4f, inner, Rows.Length * rowH + 8f), UiStyle.White, UiStyle.White, Section.HowTo.Light);
            float keyW = Mathf.Min(230f, inner * 0.38f);
            for (int i = 0; i < Rows.Length; i++)
            {
                (string k, string d) = Rows[i];
                if (i % 2 == 1) UiStyle.Fill(new Rect(x + UiStyle.U * 2, y, inner - UiStyle.U * 4, rowH), Section.HowTo.Tint);
                float keyH = Mathf.Min(32f, rowH - 4f);
                UiStyle.Keys(new Vector2(x + 14f, y + (rowH - keyH) * 0.5f), k, keyH);
                UiStyle.Print(new Rect(x + keyW + 16f, y, inner - keyW - 24f, rowH), d, what);
                y += rowH;
            }
            y += 12f;
            if (foot)
            {
                UiStyle.Print(new Rect(x, y, inner, footH), Footer, footer);
                y += footH + 16f;
            }

            Choice choice = Choice.None;
            float half = (inner - 12f) * 0.5f;
            Rect first = new(x, y, half, 48f), second = new(x + half + 12f, y, half, 48f);
            if (fromTitle)
            {
                if (UiStyle.Button(first, "Start", primary: true)) choice = Choice.Start;
                if (UiStyle.Button(second, "Start without the tutorial", size: UiStyle.Body + 1))
                    choice = Choice.StartWithoutTutorial;
            }
            else
            {
                if (UiStyle.Button(first, "Back", primary: true)) choice = Choice.Back;
                if (UiStyle.Button(second, "Play the tutorial", size: UiStyle.Body + 1)) choice = Choice.Tutorial;
            }

            if (choice != Choice.None) Close();
            return choice;
        }

        private static void MakeStyles()
        {
            if (goal != null) return;
            goal = UiStyle.Label(UiStyle.Large, UiStyle.Ink, TextAnchor.UpperLeft, wrap: true);
            what = UiStyle.Label(UiStyle.Body + 1, UiStyle.Ink, TextAnchor.MiddleLeft);
            footer = UiStyle.Label(UiStyle.Body, UiStyle.InkSoft, TextAnchor.UpperLeft, wrap: true);
        }
    }
}
