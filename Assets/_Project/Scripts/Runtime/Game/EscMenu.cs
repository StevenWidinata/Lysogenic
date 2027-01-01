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
    /// grid of everything you can look up on the right, each in its own colour, and what to do now underneath. Three pages of its own, the germs with
    /// their attack, skill and ultimate, every combo with the keys for it, and the quests (<see cref="QuestPage"/>); the rest open their own screens. Drawn by
    /// <see cref="GameMenus"/>, which does what the buttons ask.
    /// </summary>
    public static class EscMenu
    {
        public enum Page { Menu, Germs, Combos, Quests }

        public enum Choice { None, Resume, Map, Notebook, Mutations, Accessories, HowToPlay, Settings, Feedback, Save, SkipTutorial, Restart, Quit }

        /// <summary>Every named move: how to do it in words, and what it's good for. The page draws the keys (<see cref="Steps"/>).</summary>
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

        /// <summary>What a move is good at, as a tag: its picture, its word and its colour.</summary>
        private enum Good { Hard, Dizzy, Up, Around, Far, Throws }

        /// <summary>The same moves as pictures: each press in order ("*" is a hold, "+" is any hit), and what it's good at.</summary>
        private static (string[] Keys, Good[] At) Steps(ComboMove move) => move switch
        {
            ComboMove.Flurry => (new[] { "Ram", "Ram", "Ram", "Ram" }, new[] { Good.Hard, Good.Throws }),
            ComboMove.Heavy => (new[] { "Ram*" }, new[] { Good.Hard, Good.Dizzy }),
            ComboMove.Uppercut => (new[] { "Ram", "Ram*" }, new[] { Good.Up, Good.Dizzy }),
            ComboMove.Skewer => (new[] { "Ram", "Ram", "Ram*" }, new[] { Good.Hard, Good.Far }),
            ComboMove.Slam => (new[] { "Ram", "Ram", "Ram", "Ram*" }, new[] { Good.Around }),
            ComboMove.DashStrike => (new[] { "Dash", "Ram" }, new[] { Good.Far }),
            ComboMove.Dive => (new[] { "Vertical+", "Ram" }, new[] { Good.Around }),
            _ => (new[] { "+", "+", "+", "Burst" }, new[] { Good.Hard, Good.Around }),
        };

        public const string ComboNotes =
            "Hits in a row add damage: 1 more from 5 hits, 2 from 10, 3 from 20. Every hit fills your ultimate.\n" +
            "An immune cell turns yellow before it strikes. Dodge right then to break its chain, and hit back while it's open.";

        public static Page Showing { get; private set; }

        private static MutationPreview model;
        private static GUIStyle body, onNight, noteOnTile;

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
            model = you != null ? MutationPreview.Create(you.GetComponentInChildren<MutationLook>(true), new Color(0f, 0f, 0f, 0f)) : null;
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
            scroll = Vector2.zero;
            UiNav.Reset();
            if (page == Page.Quests) QuestPage.Open();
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
            switch (Showing)
            {
                case Page.Germs: Germs(UiStyle.Window(r, Section.Germs, "Germs")); return Choice.None;
                case Page.Combos: ComboList(UiStyle.Window(r, Section.Combos, "Combos")); return Choice.None;
                case Page.Quests:
                    Rect inside = UiStyle.Window(r, Section.Quests, "Quests");
                    BackButton();
                    QuestPage.Draw(inside);
                    return Choice.None;
                default:
                    UiStyle.Board(r);
                    return Menu(new Rect(r.x + 26f, r.y + 24f, r.width - 52f, r.height - 48f), canRestart);
            }
        }

        private static Vector2 scroll;

        /// <summary>
        /// Start a page that may be taller than its window: then it scrolls, by the wheel, the right stick or the up and down
        /// keys. Returns the room to draw in. Close it with GUI.EndScrollView.
        /// </summary>
        private static Rect Scrolled(Rect r, float needs)
        {
            bool over = needs > r.height + 1f;
            if (!over) scroll = Vector2.zero;
            else if (Event.current.type == EventType.Repaint)
            {
                UnityEngine.InputSystem.Keyboard kb = UnityEngine.InputSystem.Keyboard.current;
                float push = -UiNav.ScrollStick;
                if (kb != null) push += (kb.downArrowKey.isPressed ? 1f : 0f) - (kb.upArrowKey.isPressed ? 1f : 0f);
                scroll.y = Mathf.Clamp(scroll.y + push * 700f * Time.unscaledDeltaTime, 0f, needs - r.height);
            }
            var inside = new Rect(0f, 0f, r.width - (over ? 20f : 0f), Mathf.Max(needs, r.height));
            scroll = GUI.BeginScrollView(r, scroll, inside, false, false, GUIStyle.none, GUI.skin.verticalScrollbar);
            return inside;
        }

        private static void BackButton()
        {
            if (UiStyle.Button(UiStyle.TitleRight, "Back")) Go(Page.Menu);
        }

        // ---- The grid ----

        private static Choice Menu(Rect r, bool canRestart)
        {
            Choice choice = Choice.None;
            bool showGerm = r.width >= 760f;
            float side = showGerm ? Mathf.Round(Mathf.Clamp(r.width * 0.275f, 276f, 380f)) : 0f;
            // Resume first: it's where the ring starts, and what Enter does.
            const float rowH = 48f, gap = 12f;
            float bottom = r.yMax - rowH;
            float gx = r.x + side + (showGerm ? 24f : 0f), gw = r.xMax - gx;
            if (UiStyle.Button(new Rect(showGerm ? r.x : gx, bottom, showGerm ? side : 150f, rowH), "Resume", primary: true)) choice = Choice.Resume;
            if (showGerm) You(new Rect(r.x, r.y, side, bottom - r.y - 14f));

            // What to do now, in the goal's own words, over the way out.
            string goal = GoalLine.Current != null ? GoalLine.Current.Text : null;
            float goalH = 0f;
            if (!string.IsNullOrEmpty(goal))
            {
                float th2 = onNight.CalcHeight(new GUIContent(Prompts.Fill(goal)), gw - 76f);
                goalH = Mathf.Max(48f, th2 + 20f);
                var box = new Rect(gx, bottom - gap - goalH, gw, goalH);
                UiStyle.Well(box, UiStyle.NightDark, UiStyle.Ink);
                UiStyle.Picture("goal", new Vector2(box.x + 32f, box.center.y), 2);
                UiStyle.Print(new Rect(box.x + 62f, box.y, gw - 76f, goalH), goal, onNight);
                goalH += gap;
            }

            // Nine things to look at, column by column, so up and down stay in a column and left and right cross them.
            int cols = gw >= 400f ? 3 : 2;
            int rows = Mathf.CeilToInt(Tiles / (float)cols);
            float tw = (gw - gap * (cols - 1)) / cols;
            float th = Mathf.Clamp((bottom - goalH - r.y - gap * rows) / rows, 62f, 200f);
            for (int i = 0; i < Tiles; i++)
            {
                var at = new Rect(gx + (i / rows) * (tw + gap), r.y + (i % rows) * (th + gap), tw, th);
                Choice c = Tile(at, i, rows);
                if (c != Choice.None) choice = c;
            }

            // Saving and leaving: green goes on, amber takes care, red leaves.
            var small = new List<(string, Choice, Color?, string)> { ("Save", Choice.Save, null, "save") };
            if (GuidedStart.Active) small.Add(("Skip tutorial", Choice.SkipTutorial, null, "howto"));
            if (canRestart) small.Add(("Restart organ", Choice.Restart, UiStyle.Careful, "restart"));
            if (Feedback.Available) small.Add((Feedback.WasBlocked ? "Use the mouse" : "Feedback", Choice.Feedback, null, "feedback"));
            small.Add(("Save and quit", Choice.Quit, UiStyle.Leave, "quit"));
            float sx = showGerm ? gx : gx + 162f, sw = (r.xMax - sx - gap * (small.Count - 1)) / small.Count;
            for (int i = 0; i < small.Count; i++)
                if (UiStyle.Button(new Rect(sx + i * (sw + gap), bottom, sw, rowH), sw < 124f ? Brief(small[i].Item2, small[i].Item1) : small[i].Item1, tint: small[i].Item3, icon: small[i].Item4)) choice = small[i].Item2;
            return choice;
        }

        private static string Brief(Choice c, string label) => c == Choice.Restart ? "Restart" : c == Choice.Quit ? "Quit" : label;

        private const int Tiles = 9;

        /// <summary>One section: its picture on its own colour, its name and how far you are on a dark strip under it.</summary>
        private static Choice Tile(Rect r, int i, int rows)
        {
            (string label, string note, Section look) = i switch
            {
                0 => ("Map", "travel to statues", Section.Map),
                1 => ("Quests", $"{Favours.Finished} of {FavourBook.All.Count} favours", Section.Quests),
                2 => ("Germs", PlayerSpecies.Current.Name, Section.Germs),
                3 => ("Mutations", $"{Genome.Material} to spend", Section.Mutations),
                4 => ("Combos", $"{Combos.Length} moves", Section.Combos),
                5 => ("Accessories", $"{Wardrobe.Owned.Count} of {Wardrobe.All.Count + Wardrobe.Gifts.Count}", Section.Accessories),
                6 => ("Notebook", $"{NotebookScreen.FoundCount} of {NotebookScreen.TotalCount} pages", Section.Notebook),
                7 => ("How to play", "keys and tutorial", Section.HowTo),
                _ => ("Settings", "sound, picture, keys", Section.Settings),
            };
            // The usual button underneath gives it the hover, the press, the ring and the sounds.
            bool clicked = UiStyle.Button(r, "", tint: look.Main);
            int nav = UiNav.LastIndex, to = UiNav.Side(nav);
            if (to != 0 && i + to * rows >= 0 && i + to * rows < Tiles) UiNav.MoveTo(nav + to * rows);
            int u = UiStyle.U;
            bool tall = r.height >= 112f;
            if (tall)
            {
                const float strip = 50f;
                var s = new Rect(r.x + u, r.yMax - strip - 3 * u, r.width - 2 * u, strip);
                UiStyle.Fill(s, UiStyle.NightDark);
                UiStyle.Fill(new Rect(s.x, s.y, s.width, u), UiStyle.Ink);
                float room = s.y - r.y;
                int scale = room >= 104f ? 5 : room >= 72f ? 4 : 3;
                UiStyle.Picture(look.Icon, new Vector2(r.center.x, r.y + u + room * 0.5f), scale);
                UiStyle.Write(new Rect(s.x + 6f, s.y + 3f, s.width - 12f, 27f), label, UiStyle.Large, UiStyle.White, TextAnchor.MiddleCenter);
                UiStyle.Print(new Rect(s.x + 6f, s.y + 28f, s.width - 12f, 18f), note, noteOnTile);
            }
            else
            {
                // A low window: the picture on the left, the name beside it.
                UiStyle.Picture(look.Icon, new Vector2(r.x + 40f, r.center.y - u), 3);
                var s = new Rect(r.x + 76f, r.y + u, r.width - 76f - u, r.height - 4 * u);
                UiStyle.Fill(s, UiStyle.NightDark);
                UiStyle.Write(new Rect(s.x + 10f, s.center.y - 26f, s.width - 14f, 27f), label, UiStyle.Large, UiStyle.White);
                noteOnTile.alignment = TextAnchor.MiddleLeft;
                if (noteOnTile.CalcSize(new GUIContent(note)).x <= s.width - 14f) UiStyle.Print(new Rect(s.x + 10f, s.center.y + 2f, s.width - 14f, 18f), note, noteOnTile);
                noteOnTile.alignment = TextAnchor.MiddleCenter;
            }
            if (!clicked) return Choice.None;
            switch (i)
            {
                case 0: return Choice.Map;
                case 1: Go(Page.Quests); return Choice.None;
                case 2: Go(Page.Germs); return Choice.None;
                case 3: return Choice.Mutations;
                case 4: Go(Page.Combos); return Choice.None;
                case 5: return Choice.Accessories;
                case 6: return Choice.Notebook;
                case 7: return Choice.HowToPlay;
                default: return Choice.Settings;
            }
        }

        /// <summary>A germ's name without its "The": "Virus".</summary>
        private static string Short(SpeciesInfo s)
        {
            string n = s.Name.StartsWith("The ") ? s.Name.Substring(4) : s.Name;
            return char.ToUpperInvariant(n[0]) + n.Substring(1);
        }

        /// <summary>The colour a germ goes by in the menus: its own shell's.</summary>
        public static Color GermColour(string species) =>
            species == SpeciesCatalog.ShapeShifter ? UiStyle.Hex(0xFFA45C) : species == SpeciesCatalog.Bacterium ? UiStyle.Hex(0x4FB6DC) : UiStyle.Hex(0x3FD9A8);

        /// <summary>A germ on its stage: its colour behind it, a tiled floor, and the turning model.</summary>
        public static void Stage(Rect pic, Texture view, string species)
        {
            Color c = GermColour(species), sky = Color.Lerp(c, UiStyle.White, 0.72f), floor = Color.Lerp(c, UiStyle.Hex(0x3A1A5E), 0.25f);
            int u = UiStyle.U;
            UiStyle.Well(pic, sky, UiStyle.Ink);
            float horizon = Mathf.Round(pic.y + pic.height * 0.7f);
            // Bands of sky, then a floor of tiles that get wider towards you.
            for (int i = 0; i < 4; i++)
                UiStyle.Fill(new Rect(pic.x + u, horizon - (i + 1) * 8 * u, pic.width - 2 * u, (4 - i) * u), Color.Lerp(sky, c, 0.5f));
            UiStyle.Fill(new Rect(pic.x + u, horizon, pic.width - 2 * u, pic.yMax - u - horizon), floor);
            float y = horizon, h = 2 * u;
            for (int row = 0; y < pic.yMax - u; row++)
            {
                float rowH = Mathf.Min(h, pic.yMax - u - y);
                if (row % 2 == 0) UiStyle.Fill(new Rect(pic.x + u, y, pic.width - 2 * u, rowH), Color.Lerp(floor, UiStyle.White, 0.16f));
                y += h;
                h += 2 * u;
            }
            if (view != null) GUI.DrawTexture(new Rect(pic.x + u, pic.y + u, pic.width - 2 * u, pic.height - 2 * u), view, ScaleMode.ScaleToFit, true);
        }

        /// <summary>Your germ, turning, with its name, level and health.</summary>
        private static void You(Rect r)
        {
            SpeciesInfo s = PlayerSpecies.Current;
            float size = Mathf.Min(r.width, r.height - 172f);
            Stage(new Rect(r.x, r.y, r.width, size), model != null ? model.Texture : null, s.Id);
            float y = r.y + size + 10f;
            UiStyle.Write(new Rect(r.x, y, r.width, 28f), s.Name, UiStyle.Large, UiStyle.White);
            UiStyle.Write(new Rect(r.x, y, r.width, 28f), $"Level {Experience.Level}", UiStyle.Large, UiStyle.Gold, TextAnchor.MiddleRight);
            y += 34f;
            UiStyle.Meter(new Rect(r.x, y, r.width, 16f), Experience.Progress, UiStyle.Gold, 8);
            y += 26f;
            ShellPlates plates = Immune.ImmuneTarget.Current != null ? Immune.ImmuneTarget.Current.GetComponent<ShellPlates>() : null;
            if (plates != null)
            {
                float step = Mathf.Min(38f, (r.width - 32f) / Mathf.Max(1, plates.Max - 1));
                for (int i = 0; i < plates.Max; i++) UiStyle.Picture(i < plates.Current ? "plate" : "noplate", new Vector2(r.x + 16f + i * step, y + 16f), 2);
            }
            // What you have to spend.
            y += 42f;
            if (y + 32f > r.yMax) return;
            float x = r.x;
            foreach ((string icon, int n) in new[] { ("coin", Wallet.Coins), ("sugar", Wallet.Sugar), ("mutations", Genome.Material) })
            {
                UiStyle.Picture(icon, new Vector2(x + 16f, y + 16f), 2);
                UiStyle.Write(new Rect(x + 38f, y, r.width / 3f - 38f, 32f), n.ToString(), UiStyle.Large, UiStyle.White);
                x += r.width / 3f;
            }
        }

        // ---- Germs ----

        private static void Germs(Rect r)
        {
            BackButton();
            UiStyle.TitleNote("Switch in a resting cell: {Mutate}");
            IReadOnlyList<SpeciesInfo> all = SpeciesCatalog.All;
            const float gap = 14f, headH = 88f;
            float needs = 0f, guess = (r.width - 20f - gap * (all.Count - 1)) / all.Count - 32f;
            foreach (SpeciesInfo s in all)
                needs = Mathf.Max(needs, headH + 14f + 3f * 55f + TextH(s.AttackText, guess) + TextH(SkillLine(s), guess) + TextH(s.UltimateText, guess) + 34f);
            r = Scrolled(r, needs);
            float w = (r.width - gap * (all.Count - 1)) / all.Count;
            for (int i = 0; i < all.Count; i++)
            {
                SpeciesInfo s = all[i];
                var c = new Rect(r.x + i * (w + gap), r.y, w, r.height);
                bool you = s.Id == PlayerSpecies.CurrentId, open = SpeciesCatalog.IsUnlocked(s.Id, Experience.Level);
                Color own = GermColour(s.Id);
                UiStyle.Box(c, UiStyle.White, UiStyle.White, Color.Lerp(own, UiStyle.White, 0.5f));
                int u = UiStyle.U;
                var top = new Rect(c.x + u, c.y + u, c.width - 2 * u, headH);
                UiStyle.Fill(top, open ? own : UiStyle.NightLight);
                UiStyle.Fill(new Rect(top.x, top.yMax, top.width, u), UiStyle.Ink);
                var face = new Vector2(top.x + 44f, top.center.y);
                if (open) UiStyle.Picture(s.Id, face, 3); else UiStyle.Shadow(s.Id, face, 3, UiStyle.NightDark);
                float tx = top.x + 88f, tw = top.xMax - tx - 8f;
                UiStyle.WriteInked(new Rect(tx, top.y + 12f, tw, 30f), Short(s), tw < 130f ? UiStyle.Body : UiStyle.Large, UiStyle.White, edge: 1);
                if (you) UiStyle.Tag(new Vector2(tx, top.y + 48f), "check", "This is you", UiStyle.Go);
                else if (open) UiStyle.Tag(new Vector2(tx, top.y + 48f), "check", "Unlocked", UiStyle.White);
                else UiStyle.Tag(new Vector2(tx, top.y + 48f), "lock", $"At level {s.UnlockLevel}", UiStyle.Gold);

                float x = c.x + 14f, y = top.yMax + 14f;
                tw = c.width - 28f;
                y = Part(x, y, tw, "attack", UiStyle.AttackRed, "Ram", s.AttackName, s.AttackText);
                y = Part(x, y, tw, "skill", UiStyle.SkillBlue, "Skill", s.Skill, SkillLine(s));
                y = Part(x, y, tw, "ultimate", UiStyle.UltimateGold, "Ultimate", s.Ultimate, s.UltimateText);
                if (y + 20f > c.yMax - 6f) continue;
                UiStyle.Picture("plate", new Vector2(x + 8f, c.yMax - 24f), 1);
                UiStyle.Print(new Rect(x + 22f, c.yMax - 34f, tw - 22f, 20f), $"{s.Plates} plates, {Speed(s.Speed)}", body);
            }
            GUI.EndScrollView();
        }

        private static string SkillLine(SpeciesInfo s) => s.SkillText + $" Every {Species.SpeciesAbilities.CooldownOf(s):0}\u00a0s.";
        private static float TextH(string text, float w) => body.CalcHeight(new GUIContent(Prompts.Fill(text)), w);

        /// <summary>One thing a germ can do: a bar in its colour with its picture, name and key, and what it does.</summary>
        private static float Part(float x, float y, float w, string icon, Color c, string action, string head, string text)
        {
            var bar = new Rect(x, y, w, 36f);
            UiStyle.Box(bar, c);
            UiStyle.Picture(icon, new Vector2(x + 20f, bar.center.y - 1f), 2);
            float keyW = UiStyle.KeyWidth(action, 26f);
            UiStyle.Key(new Vector2(bar.xMax - keyW - 4f, y + 4f), action, height: 26f);
            UiStyle.Write(new Rect(x + 42f, y, w - keyW - 50f, 34f), head, UiStyle.Large, UiStyle.Ink);
            float h = body.CalcHeight(new GUIContent(Prompts.Fill(text)), w - 4f);
            UiStyle.Print(new Rect(x + 2f, y + 41f, w - 4f, h), text, body);
            return y + 41f + h + 14f;
        }

        private static string Speed(float speed) => speed > 1.05f ? "fast" : speed < 0.95f ? "slow" : "average speed";

        // ---- Combos ----

        private static (string Icon, string Word, Color C) TagFor(Good g) => g switch
        {
            Good.Hard => ("damage", "Hits hard", UiStyle.AttackRed),
            Good.Dizzy => ("dizzy", "Dizzy", UiStyle.Gold),
            Good.Up => ("launch", "Knocks up", UiStyle.SkillBlue),
            Good.Around => ("area", "All around", UiStyle.Hex(0xFF9440)),
            Good.Far => ("reach", "Far", UiStyle.Go),
            _ => ("fling", "Throws", UiStyle.Hex(0xB07CFF)),
        };

        private static void ComboList(Rect r)
        {
            BackButton();
            float notesH = body.CalcHeight(new GUIContent(ComboNotes), r.width - 20f);
            int cols = r.width >= 760f ? 2 : 1, rows = Mathf.CeilToInt(Combos.Length / (float)cols);
            const float gap = 12f;
            r = Scrolled(r, rows * 98f + (rows - 1) * gap + 14f + notesH);
            float w = (r.width - gap * (cols - 1)) / cols, h = Mathf.Min((r.height - notesH - 14f - gap * (rows - 1)) / rows, 132f);
            for (int i = 0; i < Combos.Length; i++)
            {
                (ComboMove move, _, string what) = Combos[i];
                (string[] keys, Good[] at) = Steps(move);
                var c = new Rect(r.x + i % cols * (w + gap), r.y + i / cols * (h + gap), w, h);
                UiStyle.Box(c, UiStyle.White, UiStyle.White, Section.Combos.Light);
                float x = c.x + 14f, y = c.y + Mathf.Max(5f, (h - 92f) * 0.4f);
                UiStyle.Write(new Rect(x, y, 170f, 28f), ComboMath.Name(move), UiStyle.Large, Section.Combos.Dark);
                float tx = c.xMax - 12f;
                for (int t = at.Length - 1; t >= 0; t--)
                {
                    (string icon, string word, Color colour) = TagFor(at[t]);
                    tx -= UiStyle.TagWidth(word);
                    UiStyle.Tag(new Vector2(tx, y + 2f), icon, word, colour);
                    tx -= 6f;
                }
                y += 32f;
                float kx = x;
                for (int k = 0; k < keys.Length; k++)
                {
                    if (k > 0) { UiStyle.Write(new Rect(kx, y, 18f, 30f), ">", UiStyle.Large, UiStyle.InkSoft, TextAnchor.MiddleCenter); kx += 20f; }
                    if (keys[k] == "+") { UiStyle.Picture("damage", new Vector2(kx + 16f, y + 16f), 2); kx += 34f; }
                    else kx += UiStyle.Key(new Vector2(kx, y), keys[k].TrimEnd('*'), keys[k].EndsWith("*"));
                }
                y += 36f;
                UiStyle.Print(new Rect(x, y, w - 28f, 22f), what, body);
            }
            UiStyle.Print(new Rect(r.x, r.yMax - notesH, r.width, notesH), ComboNotes, body);
            GUI.EndScrollView();
        }

        private static void MakeStyles()
        {
            if (body != null) return;
            body = UiStyle.Label(UiStyle.Body, UiStyle.Ink, wrap: true);
            onNight = UiStyle.Label(UiStyle.Body + 1, UiStyle.White, TextAnchor.MiddleLeft, wrap: true);
            noteOnTile = UiStyle.Label(UiStyle.Small, UiStyle.NightText, TextAnchor.MiddleCenter);
        }
    }
}
