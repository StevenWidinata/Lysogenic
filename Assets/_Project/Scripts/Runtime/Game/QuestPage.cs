using System.Linq;
using Lysogenic.Progression;
using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>
    /// The Esc menu's quests (Phase 39.1): the main goal and everybody's favour in a list, and on the right the one you
    /// picked: who asks, its three steps, what you get, and a button to have the goal line follow it.
    /// </summary>
    public static class QuestPage
    {
        /// <summary>The favour you're looking at, or null for the main goal.</summary>
        public static Favour Picked { get; private set; }

        private static GUIStyle body, soft;

        /// <summary>Start on what you're following.</summary>
        public static void Open() => Picked = FavourBook.Find(Favours.Followed);

        public static void Pick(Favour f) => Picked = f;

        /// <summary>You've been in its organ, so the list can say who's there.</summary>
        public static bool Known(Favour f) => Favours.StageOf(f) != Favours.Stage.Unasked || Explored.All.Any(k => k.StartsWith(f.Zone + "/", System.StringComparison.Ordinal));

        private static string Organ(Favour f) => (BodyAtlas.ForZone(f.Zone)?.Name ?? "body").ToLowerInvariant();

        public static void Draw(Rect r)
        {
            MakeStyles();
            UiStyle.TitleNote($"Favours done: {Favours.Finished} of {FavourBook.All.Count}");
            const float gap = 8f;
            float listW = Mathf.Round(Mathf.Clamp(r.width * 0.38f, 230f, 420f));
            int n = FavourBook.All.Count + 1;
            float rowH = Mathf.Min(58f, (r.height - gap * (n - 1)) / n);
            for (int i = 0; i < n; i++)
            {
                Favour f = i == 0 ? null : FavourBook.All[i - 1];
                if (Row(new Rect(r.x, r.y + i * (rowH + gap), listW, rowH), f)) Picked = f;
            }
            var page = new Rect(r.x + listW + 18f, r.y, r.width - listW - 18f, r.height);
            UiStyle.Box(page, UiStyle.White, UiStyle.White, Section.Quests.Light);
            var inside = new Rect(page.x + 20f, page.y + 16f, page.width - 40f, page.height - 36f);
            if (Picked == null) Main(inside); else Detail(inside, Picked);
        }

        private static bool Row(Rect r, Favour f)
        {
            bool picked = Picked == f, known = f == null || Known(f);
            bool clicked = UiStyle.Button(r, "", tint: picked ? Section.Quests.Light : null);
            float mid = r.center.y - UiStyle.U, pic = r.height >= 52f ? 24f : 16f;
            string title = f == null ? "The main goal" : known ? f.Title : r.width < 260f ? $"In the {Organ(f)}" : $"Somebody in the {Organ(f)}";
            if (f == null) UiStyle.Picture("goal", new Vector2(r.x + 30f, mid), r.height >= 52f ? 2 : 1);
            else if (known) UiStyle.Picture(f.Id, new Vector2(r.x + 30f, mid), r.height >= 52f ? 2 : 1);
            else UiStyle.Shadow(f.Id, new Vector2(r.x + 30f, mid), r.height >= 52f ? 2 : 1, UiStyle.NightLight);
            (string icon, string note) = Status(f, known);
            bool two = r.height >= 50f;
            float tx = r.x + 30f + pic + 6f, tw = r.xMax - tx - 34f;
            UiStyle.Write(new Rect(tx, two ? mid - 24f : mid - 14f, tw, two ? 26f : 28f), title, UiStyle.Large, UiStyle.Ink);
            if (two) UiStyle.Write(new Rect(tx, mid + 1f, tw, 20f), note, UiStyle.Body, UiStyle.InkSoft);
            if (icon != null) UiStyle.Picture(icon, new Vector2(r.xMax - 20f, mid), 1);
            return clicked;
        }

        /// <summary>How it stands in a few words, and a mark for it: the goal's own mark on the one you follow.</summary>
        private static (string Icon, string Note) Status(Favour f, bool known)
        {
            if (f == null) return (Favours.Followed == null ? "goal" : null, Favours.Followed == null ? "you're following this" : "always there");
            string follows = Favours.Followed == f.Id ? "goal" : null;
            switch (Favours.StageOf(f))
            {
                case Favours.Stage.Done: return ("check", "done");
                case Favours.Stage.Ready: return (follows ?? "quests", $"go back to {f.Name}");
                case Favours.Stage.Doing: return (follows, $"{Favours.StepsDone(f)} of {f.Steps.Length} steps, {Organ(f)}");
                default: return known ? ("quests", $"{f.Name}, {Organ(f)}") : ("lock", "not met yet");
            }
        }

        private static void Main(Rect r)
        {
            UiStyle.Picture("goal", new Vector2(r.x + 24f, r.y + 24f), 3);
            UiStyle.Write(new Rect(r.x + 60f, r.y + 6f, r.width - 60f, 36f), "The main goal", UiStyle.Heading, UiStyle.Ink);
            string goal = GoalLine.Current != null ? GoalLine.Current.MainText : null;
            string text = string.IsNullOrEmpty(goal) ? "Nothing to do right now. Look around." : goal;
            float h = body.CalcHeight(new GUIContent(Core.Prompts.Fill(text)), r.width);
            UiStyle.Print(new Rect(r.x, r.y + 64f, r.width, h), text, body);
            UiStyle.Print(new Rect(r.x, r.y + 64f + h + 12f, r.width, 60f), "Everybody on the left has a small favour to ask. There's no hurry, and you can do them in any order.", soft);
            FollowButton(r, null);
        }

        private static void Detail(Rect r, Favour f)
        {
            bool known = Known(f);
            Favours.Stage stage = Favours.StageOf(f);
            const float face = 72f;
            if (known) UiStyle.Picture(f.Id, new Vector2(r.x + face * 0.5f, r.y + face * 0.5f), 3);
            else UiStyle.Shadow(f.Id, new Vector2(r.x + face * 0.5f, r.y + face * 0.5f), 3, UiStyle.NightLight);
            float tx = r.x + face + 16f, tw = r.xMax - tx;
            UiStyle.Write(new Rect(tx, r.y + 4f, tw, 36f), known ? f.Title : "Somebody you haven't met", UiStyle.Heading, UiStyle.Ink);
            UiStyle.Write(new Rect(tx, r.y + 42f, tw, 24f), known ? $"{f.Name}, {f.Kind} in the {Organ(f)}" : $"in the {Organ(f)}", UiStyle.Body, UiStyle.InkSoft);
            float y = r.y + face + 16f;
            if (stage == Favours.Stage.Unasked)
            {
                string where = known ? $"{f.Name} needs a hand. Look for the yellow mark near a statue, and press {{Dock}} to talk."
                    : $"Go to the {Organ(f)} first. Somebody near a statue there could use some help.";
                UiStyle.Print(new Rect(r.x, y, r.width, 60f), where, body);
                y += body.CalcHeight(new GUIContent(Core.Prompts.Fill(where)), r.width) + 16f;
            }
            else
            {
                int done = Favours.StepsDone(f);
                for (int i = 0; i < f.Steps.Length; i++)
                {
                    FavourStep s = f.Steps[i];
                    bool now = i == done;
                    string text = i < done ? s.Goal : now ? Favours.GoalText(f) : $"{f.Name} will tell you.";
                    float h = Mathf.Max(34f, body.CalcHeight(new GUIContent(text), r.width - 56f) + 12f);
                    var row = new Rect(r.x, y, r.width, h);
                    if (now) UiStyle.Fill(row, Section.Quests.Tint);
                    UiStyle.Picture(i < done ? "check" : now ? "goal" : "lock", new Vector2(row.x + 22f, row.center.y), i <= done ? 2 : 1, i <= done ? 1f : 0.6f);
                    UiStyle.Print(new Rect(row.x + 48f, row.y + 6f, row.width - 56f, h - 12f), text, i <= done ? body : soft);
                    y += h + 4f;
                }
                if (stage == Favours.Stage.Ready) { UiStyle.Print(new Rect(r.x, y + 4f, r.width, 24f), $"All done. Go back to {f.Name}.", body); y += 30f; }
                y += 8f;
            }
            if (known && y + 36f < r.yMax - 52f)
            {
                // What you get, or got.
                bool got = stage == Favours.Stage.Done;
                UiStyle.Write(new Rect(r.x, y, 90f, 28f), got ? "You got" : "You get", UiStyle.Body, UiStyle.InkSoft);
                float x = r.x + 92f;
                foreach ((string icon, string word, Color c) in new[] { ("accessories", Wardrobe.Find(f.Gift).Name, Section.Accessories.Light), ("coin", $"{f.Coins}", UiStyle.Gold), ("ultimate", $"{f.Exp} exp", UiStyle.Hex(0xB8E986)) })
                {
                    float w = UiStyle.TagWidth(word);
                    if (x + w > r.xMax) { x = r.x; y += 34f; }
                    UiStyle.Tag(new Vector2(x, y), icon, word, c);
                    x += w + 8f;
                }
            }
            if (stage is Favours.Stage.Doing or Favours.Stage.Ready) FollowButton(r, f);
        }

        private static void FollowButton(Rect r, Favour f)
        {
            bool following = Favours.Followed == f?.Id;
            var b = new Rect(r.x, r.yMax - 44f, Mathf.Min(280f, r.width), 44f);
            if (UiStyle.Button(b, following ? "You're following this" : "Follow this", primary: !following, enabled: !following, icon: "goal")) Favours.Follow(f);
            if (f != null && GameSession.Current != null && GameSession.Current.ZoneName != f.Zone && r.width > 520f)
                UiStyle.Print(new Rect(b.xMax + 14f, b.y, r.xMax - b.xMax - 14f, b.height), $"The arrow shows once you're in the {Organ(f)}.", soft);
        }

        private static void MakeStyles()
        {
            if (body != null) return;
            body = UiStyle.Label(UiStyle.Body + 1, UiStyle.Ink, wrap: true);
            soft = UiStyle.Label(UiStyle.Body, UiStyle.InkSoft, wrap: true);
        }
    }
}
