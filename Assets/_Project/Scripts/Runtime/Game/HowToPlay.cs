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

        private static GUIStyle heading, goal, keys, what, footer;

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
            const float pad = 32f;
            float rowH = 30f;
            float w = Mathf.Min(660f, Screen.width - 32f);
            float inner = w - pad * 2f;
            float goalH = goal.CalcHeight(new GUIContent(Goal), inner);
            float footH = footer.CalcHeight(new GUIContent(Lysogenic.Core.Prompts.Fill(Footer)), inner);
            bool fromTitle = Showing == From.Title;
            // A low window: the two buttons share a line, and the rows move up.
            float rest = pad + 44f + 10f + goalH + 18f + 14f + footH + 22f + 48f + pad;
            bool low = rest + 54f + Rows.Length * rowH > Screen.height - 24f;
            if (low) rowH = Mathf.Clamp((Screen.height - 24f - rest) / Rows.Length, 20f, rowH);
            float h = rest + (low ? 0f : 54f) + Rows.Length * rowH;
            var r = new Rect((Screen.width - w) * 0.5f, Mathf.Max(12f, (Screen.height - h) * 0.5f), w, h);

            UiStyle.DimScreen(0.6f);
            UiStyle.Sheet(r);
            float x = r.x + pad, y = r.y + pad;
            GUI.Label(new Rect(x, y, inner, 44f), Heading, heading);
            y += 54f;
            GUI.Label(new Rect(x, y, inner, goalH), Goal, goal);
            y += goalH + 18f;
            float keyW = Mathf.Min(230f, inner * 0.4f);
            foreach ((string k, string d) in Rows)
            {
                UiStyle.Print(new Rect(x, y, keyW, rowH), k, keys);
                UiStyle.Print(new Rect(x + keyW + 16f, y, inner - keyW - 16f, rowH), d, what);
                y += rowH;
            }
            y += 14f;
            UiStyle.Print(new Rect(x, y, inner, footH), Footer, footer);
            y += footH + 22f;

            Choice choice = Choice.None;
            float half = (inner - 12f) * 0.5f;
            Rect first = new(x, y, low ? half : inner, 48f), second = low ? new Rect(x + half + 12f, y, half, 48f) : new Rect(x, y + 60f, inner, 42f);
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
            if (heading != null) return;
            heading = UiStyle.Headline(UiStyle.Title, UiStyle.Ink, TextAnchor.MiddleCenter);
            goal = UiStyle.Label(UiStyle.Large, UiStyle.Ink, TextAnchor.UpperLeft, wrap: true);
            keys = UiStyle.Label(UiStyle.Body + 1, UiStyle.Ink, TextAnchor.MiddleRight);
            what = UiStyle.Label(UiStyle.Body + 1, UiStyle.Ink, TextAnchor.MiddleLeft);
            footer = UiStyle.Label(UiStyle.Body, UiStyle.InkSoft, TextAnchor.UpperLeft, wrap: true);
        }
    }
}
