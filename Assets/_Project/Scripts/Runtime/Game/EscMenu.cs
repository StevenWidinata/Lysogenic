using System.Collections.Generic;
using Lysogenic.Audio;
using Lysogenic.Combat;
using Lysogenic.Core;
using Lysogenic.Infection;
using Lysogenic.Progression;
using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>
    /// What Esc opens (Phase 40, asked for by the owner): your germ turning in 3D on the left with its level and health, a
    /// grid of everything you can look up on the right, and what to do now underneath. Two pages of its own, the germs with
    /// their attack, skill and ultimate, and every combo with the keys for it; the rest open their own screens. Drawn by
    /// <see cref="GameMenus"/>, which does what the buttons ask.
    /// </summary>
    public static class EscMenu
    {
        public enum Page { Menu, Germs, Combos }

        public enum Choice { None, Resume, Map, Notebook, Mutations, HowToPlay, Settings, Feedback, Save, SkipTutorial, Restart, Quit }

        private enum Icon { Map, Notebook, Germs, Combos, Mutations, HowTo, Settings, Feedback }

        /// <summary>Every named move: how to do it and what it's good for.</summary>
        public static readonly (ComboMove Move, string Keys, string What)[] Combos =
        {
            (ComboMove.Flurry, "{Ram} four times", "The fourth hit is the hardest and throws it off you."),
            (ComboMove.Heavy, "hold {Ram}", "Slow, but hits hard and leaves it dizzy."),
            (ComboMove.Uppercut, "{Ram}, then hold", "Knocks it up and leaves it dizzy for longest."),
            (ComboMove.Skewer, "{Ram} twice, then hold", "Runs through everything in a line. The most damage."),
            (ComboMove.Slam, "{Ram} three times, then hold", "Hits everything round you."),
            (ComboMove.DashStrike, "{Dash}, then {Ram}", "A long, fast lunge. Your chain carries on."),
            (ComboMove.Dive, "{Vertical+}, then {Ram}", "Comes down from above and hits what's beside it too."),
            (ComboMove.CellBurst, "three hits, then {Burst}", "Bursts an infected cell near you into everything round it."),
        };

        public const string ComboNotes =
            "Hits in a row add damage: 1 more from 5 hits, 2 from 10, 3 from 20. Every hit fills your ultimate.\n" +
            "An immune cell turns yellow before it strikes. Dodge right then to break its chain, and hit back while it's open.";

        public static Page Showing { get; private set; }

        private static MutationPreview model;
        private static GUIStyle name, body, soft, tile, tileNote, pageTitle, right, question;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Showing = Page.Menu;
            model = null;
        }

        /// <summary>The game paused: start on the grid, with your germ as it looks now.</summary>
        public static void Open()
        {
            Showing = Page.Menu;
            if (model != null) Object.Destroy(model.gameObject);
            DockingController you = Immune.ImmuneTarget.Current != null ? Immune.ImmuneTarget.Current.Docker : null;
            model = you != null ? MutationPreview.Create(you.GetComponentInChildren<MutationLook>(true), UiStyle.PaperHover) : null;
            if (model == null) return;
            model.StepBack(1.5f);
            model.Show(true);
        }

        /// <summary>Playing again.</summary>
        public static void Close()
        {
            Showing = Page.Menu;
            if (model != null) Object.Destroy(model.gameObject);
            model = null;
        }

        public static void Go(Page page)
        {
            Showing = page;
            UiNav.Reset();
            Sound.Play(page == Page.Menu ? Sfx.UiClose : Sfx.UiOpen, 0.45f);
        }

        /// <summary>Esc or B: from a page back to the grid. False on the grid itself.</summary>
        public static bool Back()
        {
            if (Showing == Page.Menu) return false;
            Go(Page.Menu);
            return true;
        }

        public static Choice Draw(bool canRestart)
        {
            MakeStyles();
            UiStyle.DimScreen();
            // About seven tenths of a big screen, and nearly all of a small one.
            float w = Mathf.Min(Mathf.Clamp(Screen.width * 0.7f, 1060f, 1400f), Screen.width - 24f);
            float h = Mathf.Min(Mathf.Clamp(Screen.height * 0.7f, 610f, 800f), Screen.height - 24f);
            var r = new Rect(Mathf.Round((Screen.width - w) * 0.5f), Mathf.Round((Screen.height - h) * 0.5f), w, h);
            UiStyle.Sheet(r);
            var inside = new Rect(r.x + 28f, r.y + 24f, r.width - 56f, r.height - 48f);
            switch (Showing)
            {
                case Page.Germs: Germs(inside); return Choice.None;
                case Page.Combos: ComboList(inside); return Choice.None;
                default: return Menu(inside, canRestart);
            }
        }

        // ---- The grid ----

        private static Choice Menu(Rect r, bool canRestart)
        {
            Choice choice = Choice.None;
            bool showGerm = r.width >= 760f;
            float side = showGerm ? Mathf.Round(Mathf.Clamp(r.width * 0.275f, 276f, 380f)) : 0f;
            // Resume first: it's where the ring starts, and what Enter does.
            const float rowH = 44f;
            float bottom = r.yMax - rowH;
            float gx = r.x + side + (showGerm ? 28f : 0f), gw = r.xMax - gx;
            if (UiStyle.Button(new Rect(showGerm ? r.x : gx, bottom, showGerm ? side : 150f, rowH), "Resume", primary: true)) choice = Choice.Resume;
            if (showGerm) You(new Rect(r.x, r.y, side, bottom - r.y - 16f));

            // Eight things to look at, column by column, so up and down stay in a column and left and right cross them.
            int cols = gw >= 560f ? 4 : gw >= 400f ? 3 : 2, count = 8;
            int rows = Mathf.CeilToInt(count / (float)cols);
            const float gap = 12f, goalH = 92f;
            float tw = (gw - gap * (cols - 1)) / cols;
            float th = Mathf.Clamp((bottom - r.y - 16f - goalH - gap * rows) / rows, 74f, 240f);
            for (int i = 0; i < count; i++)
            {
                var at = new Rect(gx + (i / rows) * (tw + gap), r.y + (i % rows) * (th + gap), tw, th);
                Choice c = Tile(at, i, rows, count);
                if (c != Choice.None) choice = c;
            }

            // What to do now, in the goal's own words.
            float goalY = r.y + rows * (th + gap) + 4f;
            string goal = GoalLine.Current != null ? GoalLine.Current.Text : null;
            if (!string.IsNullOrEmpty(goal) && goalY + 60f < bottom)
            {
                UiStyle.Print(new Rect(gx, goalY, gw, 22f), "What to do now", soft);
                UiStyle.Print(new Rect(gx, goalY + 22f, gw, bottom - goalY - 34f), goal, body);
            }

            // Saving and leaving, quieter, along the bottom.
            var small = new List<(string, Choice)> { ("Save", Choice.Save) };
            if (GuidedStart.Active) small.Add(("Skip tutorial", Choice.SkipTutorial));
            if (canRestart) small.Add(("Restart this organ", Choice.Restart));
            small.Add(("Save and quit", Choice.Quit));
            float sx = showGerm ? gx : gx + 162f, sw = (r.xMax - sx - gap * (small.Count - 1)) / small.Count;
            for (int i = 0; i < small.Count; i++)
                if (UiStyle.Button(new Rect(sx + i * (sw + gap), bottom, sw, rowH), small[i].Item1, size: UiStyle.Body)) choice = small[i].Item2;
            return choice;
        }

        private static Choice Tile(Rect r, int i, int rows, int count)
        {
            (string label, string note, Icon icon) = i switch
            {
                0 => ("Map", "travel to statues", Icon.Map),
                1 => ("Germs", PlayerSpecies.Current.Name, Icon.Germs),
                2 => ("Notebook", $"{NotebookScreen.FoundCount} of {NotebookScreen.TotalCount} pages", Icon.Notebook),
                3 => ("Mutations", $"{Genome.Material} to spend", Icon.Mutations),
                4 => ("Combos", $"{Combos.Length} moves", Icon.Combos),
                5 => ("How to play", "keys and tutorial", Icon.HowTo),
                6 => ("Settings", "sound, picture, keys", Icon.Settings),
                _ => ("Feedback", Feedback.WasBlocked ? "click with the mouse" : "tell us what you think", Icon.Feedback),
            };
            bool enabled = i != 7 || Feedback.Available;
            // The usual button underneath gives it the hover, the press, the ring and the sounds.
            bool clicked = UiStyle.Button(r, "", enabled: enabled);
            int nav = UiNav.LastIndex, to = UiNav.Side(nav);
            if (to != 0 && i + to * rows >= 0 && i + to * rows < count) UiNav.MoveTo(nav + to * rows);
            float iconSize = Mathf.Clamp(r.height * 0.32f, 26f, 68f);
            float block = iconSize + 10f + 24f + 20f, y = r.y + (r.height - block) * 0.5f;
            Draw(icon, new Rect(r.center.x - iconSize * 0.5f, y, iconSize, iconSize), enabled ? UiStyle.Ink : UiStyle.InkSoft);
            UiStyle.Print(new Rect(r.x + 4f, y + iconSize + 10f, r.width - 8f, 24f), label, tile);
            UiStyle.Print(new Rect(r.x + 4f, y + iconSize + 34f, r.width - 8f, 20f), note, tileNote);
            if (!clicked) return Choice.None;
            switch (i)
            {
                case 0: return Choice.Map;
                case 1: Go(Page.Germs); return Choice.None;
                case 2: return Choice.Notebook;
                case 3: return Choice.Mutations;
                case 4: Go(Page.Combos); return Choice.None;
                case 5: return Choice.HowToPlay;
                case 6: return Choice.Settings;
                default: return Choice.Feedback;
            }
        }

        /// <summary>Your germ, turning, with its name, level and health.</summary>
        private static void You(Rect r)
        {
            SpeciesInfo s = PlayerSpecies.Current;
            float size = Mathf.Min(r.width, r.height - 150f);
            var pic = new Rect(r.x, r.y, r.width, size);
            UiStyle.Rounded(pic, UiStyle.PaperHover, UiStyle.ControlRadius + 4f);
            if (model != null && model.Texture != null) GUI.DrawTexture(pic, model.Texture, ScaleMode.ScaleToFit, false);
            UiStyle.Outline(pic, UiStyle.Ink, 2.5f, UiStyle.ControlRadius + 4f);
            float y = pic.yMax + 12f;
            UiStyle.Print(new Rect(r.x, y, r.width, 30f), s.Name, name);
            UiStyle.Print(new Rect(r.x, y + 30f, r.width, 22f), s.Feel, soft);
            y += 60f;
            UiStyle.Print(new Rect(r.x, y, r.width, 22f), $"<b>Level {Experience.Level}</b>", body);
            ShellPlates plates = Immune.ImmuneTarget.Current != null ? Immune.ImmuneTarget.Current.GetComponent<ShellPlates>() : null;
            if (plates != null) UiStyle.Print(new Rect(r.x, y, r.width, 22f), $"{plates.Current} of {plates.Max} plates", right);
            UiStyle.Bar(new Rect(r.x, y + 26f, r.width, 8f), Experience.Progress, UiStyle.Gold, UiStyle.InkLine);
        }

        // ---- Germs ----

        private static void Germs(Rect r)
        {
            Header(r, "Germs", "Switch in a resting cell: {Mutate}");
            IReadOnlyList<SpeciesInfo> all = SpeciesCatalog.All;
            const float gap = 16f;
            float top = r.y + 60f, w = (r.width - gap * (all.Count - 1)) / all.Count;
            for (int i = 0; i < all.Count; i++)
            {
                SpeciesInfo s = all[i];
                var c = new Rect(r.x + i * (w + gap), top, w, r.yMax - top);
                bool you = s.Id == PlayerSpecies.CurrentId, open = SpeciesCatalog.IsUnlocked(s.Id, Experience.Level);
                if (you) UiStyle.Rounded(new Rect(c.x, c.y, c.width, 5f), UiStyle.Mint, 2.5f);
                float x = c.x, y = c.y + 16f, tw = c.width - 8f;
                UiStyle.Print(new Rect(x, y, tw, 30f), s.Name, name);
                y += 32f;
                UiStyle.Print(new Rect(x, y, tw, 22f), you ? "You are this one" : open ? $"{Capital(s.Feel)}. Unlocked" : $"{Capital(s.Feel)}. Unlocks at level {s.UnlockLevel}", soft);
                y += 34f;
                y = Part(x, y, tw, $"{{Ram}}  {s.AttackName}", s.AttackText);
                y = Part(x, y, tw, $"{{Skill}}  {s.Skill}", s.SkillText + $" Every {s.SkillCooldown:0}\u00a0s.");
                y = Part(x, y, tw, $"{{Ultimate}}  {s.Ultimate}", s.UltimateText);
                if (y + 22f < c.yMax) UiStyle.Print(new Rect(x, y, tw, 22f), $"{s.Plates} plates, {Speed(s.Speed)}", soft);
            }
        }

        private static float Part(float x, float y, float w, string head, string text)
        {
            UiStyle.Print(new Rect(x, y, w, 26f), $"<b>{head}</b>", reading);
            float h = reading.CalcHeight(new GUIContent(Prompts.Fill(text)), w);
            UiStyle.Print(new Rect(x, y + 26f, w, h), text, reading);
            return y + h + 46f;
        }

        private static string Speed(float speed) => speed > 1.05f ? "fast" : speed < 0.95f ? "slow" : "average speed";
        private static string Capital(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        // ---- Combos ----

        private static void ComboList(Rect r)
        {
            Header(r, "Combos", null);
            float notesH = body.CalcHeight(new GUIContent(ComboNotes), r.width);
            float top = r.y + 58f, rowH = Mathf.Min(48f, (r.yMax - notesH - 14f - top) / Combos.Length);
            float keyW = Mathf.Min(270f, r.width * 0.32f), nameW = Mathf.Min(150f, r.width * 0.17f);
            for (int i = 0; i < Combos.Length; i++)
            {
                (ComboMove move, string keys, string what) = Combos[i];
                float y = top + i * rowH;
                if (i > 0) UiStyle.Fill(new Rect(r.x, y, r.width, 1f), UiStyle.InkLine);
                UiStyle.Print(new Rect(r.x, y, nameW, rowH), ComboMath.Name(move), tileLeft);
                UiStyle.Print(new Rect(r.x + nameW + 12f, y, keyW, rowH), keys, middle);
                UiStyle.Print(new Rect(r.x + nameW + keyW + 28f, y, r.width - nameW - keyW - 28f, rowH), what, middle);
            }
            UiStyle.Print(new Rect(r.x, r.yMax - notesH, r.width, notesH), ComboNotes, body);
        }

        private static GUIStyle tileLeft, middle;

        /// <summary>A page's name, a Back button on the right and a line beside it.</summary>
        private static void Header(Rect r, string heading, string line)
        {
            if (UiStyle.Button(new Rect(r.xMax - 110f, r.y, 110f, 40f), "Back", size: UiStyle.Body + 1)) Go(Page.Menu);
            UiStyle.Print(new Rect(r.x, r.y, r.width - 130f, 40f), heading, pageTitle);
            if (line != null) UiStyle.Print(new Rect(r.x + 200f, r.y, r.width - 330f, 40f), line, right2);
        }

        private static GUIStyle right2, reading;

        // ---- Icons: ink strokes on a 24-unit square ----

        private static readonly Dictionary<Icon, float[][]> Strokes = new()
        {
            [Icon.Map] = new[] { new float[] { 3, 6, 9, 3, 15, 6, 21, 3, 21, 18, 15, 21, 9, 18, 3, 21, 3, 6 }, new float[] { 9, 3, 9, 18 }, new float[] { 15, 6, 15, 21 } },
            [Icon.Notebook] = new[] { new float[] { 5, 3, 19, 3, 19, 21, 5, 21, 5, 3 }, new float[] { 9, 3, 9, 21 }, new float[] { 12, 8, 16, 8 }, new float[] { 12, 12, 16, 12 } },
            [Icon.Germs] = new[] { Ring(12, 12, 5.5f), new float[] { 12, 6.5f, 12, 2 }, new float[] { 12, 17.5f, 12, 22 }, new float[] { 16.8f, 9.2f, 20.7f, 7 }, new float[] { 7.2f, 14.8f, 3.3f, 17 }, new float[] { 16.8f, 14.8f, 20.7f, 17 }, new float[] { 7.2f, 9.2f, 3.3f, 7 } },
            [Icon.Combos] = new[] { new float[] { 3, 5, 9, 12, 3, 19 }, new float[] { 9, 5, 15, 12, 9, 19 }, new float[] { 15, 5, 21, 12, 15, 19 } },
            [Icon.Mutations] = new[] { Wave(1f), Wave(-1f), new float[] { 8.2f, 5, 15.8f, 5 }, new float[] { 8.2f, 19, 15.8f, 19 }, new float[] { 8.5f, 12, 15.5f, 12 } },
            [Icon.HowTo] = new[] { Ring(12, 12, 9.5f) },
            [Icon.Settings] = new[] { new float[] { 3, 6, 21, 6 }, new float[] { 3, 12, 21, 12 }, new float[] { 3, 18, 21, 18 }, Ring(15, 6, 2f), Ring(8, 12, 2f), Ring(17, 18, 2f) },
            [Icon.Feedback] = new[] { new float[] { 3, 4, 21, 4, 21, 16, 12, 16, 7, 21, 7, 16, 3, 16, 3, 4 }, new float[] { 8, 10, 16, 10 } },
        };

        private static float[] Ring(float x, float y, float radius)
        {
            const int n = 20;
            var p = new float[(n + 1) * 2];
            for (int i = 0; i <= n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                p[i * 2] = x + Mathf.Cos(a) * radius;
                p[i * 2 + 1] = y + Mathf.Sin(a) * radius;
            }
            return p;
        }

        private static float[] Wave(float sign)
        {
            const int n = 16;
            var p = new float[(n + 1) * 2];
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                p[i * 2] = 12f + sign * 4.5f * Mathf.Cos(t * Mathf.PI * 2f);
                p[i * 2 + 1] = 2f + 20f * t;
            }
            return p;
        }

        private static void Draw(Icon icon, Rect r, Color ink)
        {
            if (Event.current.type != EventType.Repaint) return;
            float k = r.width / 24f, width = Mathf.Max(2f, k * 1.7f);
            foreach (float[] s in Strokes[icon])
                for (int i = 0; i + 3 < s.Length; i += 2)
                {
                    var a = new Vector2(r.x + s[i] * k, r.y + s[i + 1] * k);
                    var b = new Vector2(r.x + s[i + 2] * k, r.y + s[i + 3] * k);
                    UiStyle.Line(a, b, ink, width);
                    // Round joins, or corners show a notch.
                    UiStyle.Rounded(new Rect(b.x - width * 0.5f, b.y - width * 0.5f, width, width), ink, width * 0.5f);
                }
            if (icon != Icon.HowTo) return;
            question.fontSize = Mathf.RoundToInt(r.height * 0.6f);
            UiStyle.Print(r, "?", question);
        }

        private static void MakeStyles()
        {
            if (name != null) return;
            pageTitle = UiStyle.Headline(UiStyle.Title, UiStyle.Ink, TextAnchor.MiddleLeft);
            name = UiStyle.Headline(UiStyle.Heading, UiStyle.Ink, TextAnchor.MiddleLeft);
            tile = UiStyle.Headline(UiStyle.Large, UiStyle.Ink, TextAnchor.MiddleCenter);
            tileLeft = UiStyle.Headline(UiStyle.Large, UiStyle.Ink, TextAnchor.MiddleLeft);
            question = UiStyle.Headline(UiStyle.Large, UiStyle.Ink, TextAnchor.MiddleCenter);
            body = UiStyle.Label(UiStyle.Body, UiStyle.Ink, wrap: true);
            reading = UiStyle.Label(UiStyle.Large, UiStyle.Ink, wrap: true);
            middle = UiStyle.Label(UiStyle.Body, UiStyle.Ink, TextAnchor.MiddleLeft, wrap: true);
            soft = UiStyle.Label(UiStyle.Body, UiStyle.InkSoft, TextAnchor.MiddleLeft);
            tileNote = UiStyle.Label(UiStyle.Small, UiStyle.InkSoft, TextAnchor.MiddleCenter);
            right = UiStyle.Label(UiStyle.Body, UiStyle.InkSoft, TextAnchor.UpperRight);
            right2 = UiStyle.Label(UiStyle.Body, UiStyle.InkSoft, TextAnchor.MiddleRight);
        }
    }
}
