using Lysogenic.Audio;
using Lysogenic.Core;
using Lysogenic.Infection;
using Lysogenic.Progression;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lysogenic.Game
{
    /// <summary>What a kind of mutation looks like everywhere: its picture, its word and its colour (the menus' own: red your attack, blue your skill, gold your ultimate).</summary>
    public static class TraitLook
    {
        public static string Icon(Trait t) => t switch
        {
            Trait.Attack => "attack", Trait.Skill => "skill", Trait.Ultimate => "ultimate", Trait.Cells => "t-cells",
            Trait.Moving => "t-moving", Trait.Hiding => "t-hiding", _ => "plate",
        };

        public static string Word(Trait t, string germ) => t switch
        {
            Trait.Attack => "Attack", Trait.Skill => "Skill", Trait.Ultimate => "Ultimate", Trait.Cells => germ == SpeciesCatalog.Bacterium ? "Colonies" : "Cells",
            Trait.Moving => "Moving", Trait.Hiding => "Hiding", _ => "Shell",
        };

        public static Color Colour(Trait t) => t switch
        {
            Trait.Attack => UiStyle.AttackRed, Trait.Skill => UiStyle.SkillBlue, Trait.Ultimate => UiStyle.UltimateGold, Trait.Cells => UiStyle.Hex(0xFF8FC0),
            Trait.Moving => UiStyle.Hex(0x4FD2E8), Trait.Hiding => UiStyle.Hex(0xB48CFF), _ => UiStyle.Go,
        };
    }

    /// <summary>
    /// Your mutations: a tree that fills the screen, shaped like the germ you're playing (<see cref="GermTree"/>). Opens with
    /// G inside an infected cell, the safe room; from the Esc menu you can read it anywhere. Time stands still while it's
    /// open. Growing is permanent. The picked mutation is explained at the side, next to your germ, and what you grow pops
    /// in on it. Also shows a small note whenever you earn genetic material.
    /// </summary>
    public sealed class MutationScreen : MonoBehaviour
    {
        [SerializeField] private DockingController docker;

        private InputAction mutate, pause;
        private InputActionMap playerMap;
        private string selected;
        private int closedFrame = -10;
        private bool preview, lookOnly;
        private string toast;
        private float toastUntil;
        private MutationPreview previewRig;
        private readonly TreePicture picture = new();
        private readonly System.Collections.Generic.Dictionary<string, float> grownAt = new();
        private GUIStyle says, note, small;

        public static MutationScreen Current { get; private set; }
        public bool IsOpen { get; private set; }
        /// <summary>The pause key belongs to this screen right now (it's open, or just closed with that key).</summary>
        public bool HoldsPause => IsOpen || closedFrame == Time.frameCount;
        public string Selected => selected;
        /// <summary>The preview model's look, once the screen has been opened.</summary>
        public MutationLook PreviewLook => previewRig != null ? previewRig.Look : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        public void Configure(DockingController dock) => docker = dock;

        private void Awake()
        {
            mutate = InputSystem.actions.FindAction("Player/Mutate", true);
            pause = InputSystem.actions.FindAction("Player/Pause", true);
            playerMap = mutate.actionMap;
        }

        private void OnEnable()
        {
            Current = this;
            Genome.Earned += OnEarned;
        }

        private void OnDisable()
        {
            Genome.Earned -= OnEarned;
            if (IsOpen) Close();
            if (Current == this) Current = null;
        }

        private void OnDestroy()
        {
            if (previewRig != null) Destroy(previewRig.gameObject);
            picture.Release();
        }

        private void OnEarned(int amount, string why)
        {
            toast = $"+{amount} genetic material ({why})";
            toastUntil = Time.unscaledTime + 2.5f;
        }

        /// <summary>Only in the safe room: inside an infected cell (or the bacterium's colony), while playing.</summary>
        public bool CanOpen =>
            InSafeRoom
            && GameSession.Current != null && GameSession.Current.State == GameSession.Mode.Playing && Time.timeScale > 0f;

        private bool InSafeRoom => docker != null && (docker.State == DockingController.Phase.Inside || docker.IsInColonyInside);

        private void Update()
        {
            if (IsOpen)
            {
                // On a pad Mutate is on the d-pad, which moves the ring in here: only B or Start closes it then.
                bool toggled = mutate.WasPressedThisFrame() && !UiNav.Moves(mutate.activeControl);
                if (toggled || pause.WasPressedThisFrame() || UiNav.BackPressed) Close();
                else if (!preview && !InSafeRoom) Close();
                return;
            }
            if (mutate.WasPressedThisFrame() && CanOpen) Open();
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            UiNav.Reset();
            Sound.Play(Sfx.UiOpen, 0.5f);
            Time.timeScale = 0f;
            foreach (InputAction a in playerMap.actions)
                if (a != mutate && a != pause) a.Disable();
            PointerGate.Hold();
            GermTree tree = MutationTree.Yours;
            // Keep your last pick only if you can grow it now; it may even be on another germ's tree.
            if (selected == null || !tree.Holds(selected) || Genome.Check(selected) != Genome.Verdict.Ok) selected = FirstWorthShowing();
            // The ring opens on the chosen one, and moves by where things are, not by their order.
            UiNav.Mover = Next;
            for (int i = 0; i < tree.Nodes.Count; i++)
                if (Prompts.UsingGamepad && tree.Nodes[i].Id == selected) UiNav.MoveTo(i);
            if (previewRig == null && docker != null)
                previewRig = MutationPreview.Create(docker.GetComponentInChildren<MutationLook>(true), new Color(0f, 0f, 0f, 0f));
            if (previewRig != null) { previewRig.StepBack(1.4f); previewRig.Show(true); }
        }

        /// <summary>Dev builds only: open it anywhere, to look at it.</summary>
        public void OpenPreview()
        {
            preview = true;
            Open();
        }

        /// <summary>From the Esc menu: read the tree anywhere. Growing still takes the safety of a cell you've infected.</summary>
        public void OpenToLook()
        {
            preview = true;
            lookOnly = !InSafeRoom;
            Open();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            lookOnly = false;
            Sound.Play(Sfx.UiClose, 0.45f);
            preview = false;
            closedFrame = Time.frameCount;
            UiNav.Mover = null;
            Time.timeScale = 1f;
            if (previewRig != null) previewRig.Show(false);
            foreach (InputAction a in playerMap.actions) a.Enable();
            PointerGate.Release();
        }

        /// <summary>Buy the selected mutation. True if it was bought.</summary>
        public bool BuySelected()
        {
            if (selected == null) return false;
            if (lookOnly || !Genome.Buy(selected))
            {
                Sound.Play(Sfx.UiDenied, 0.6f);
                return false;
            }
            Sound.Play(Sfx.Mutation, 0.7f);
            grownAt[selected] = Time.unscaledTime;
            GameSession.Current?.SaveNow();
            return true;
        }

        private static string FirstWorthShowing()
        {
            foreach (TreeNode n in MutationTree.Yours.Nodes)
                if (Genome.Check(n.Id) == Genome.Verdict.Ok) return n.Id;
            // Nothing you can pay for: the first one you could reach.
            foreach (TreeNode n in MutationTree.Yours.Nodes)
                if (Genome.Check(n.Id) == Genome.Verdict.TooExpensive) return n.Id;
            return MutationTree.Yours.Nodes[0].Id;
        }

        private int Next(int from, int x, int y)
        {
            var nodes = MutationTree.Yours.Nodes;
            if (from >= 0 && from < nodes.Count) return Toward(MutationTree.Yours, from, x, y);
            // The first push only shows the ring, on the one that's picked.
            for (int i = 0; i < nodes.Count; i++) if (nodes[i].Id == selected) return i;
            return 0;
        }

        /// <summary>
        /// Where a push (<paramref name="x"/>, <paramref name="y"/>) takes you from a mutation, by its place on the tree: the
        /// nearest one that way, and one straight ahead over one off to the side.
        /// </summary>
        public static int Toward(GermTree tree, int from, int x, int y)
        {
            var way = new Vector2(x, y);
            int best = from;
            float score = float.MaxValue;
            for (int i = 0; i < tree.Nodes.Count; i++)
            {
                Vector2 to = tree.Nodes[i].At - tree.Nodes[from].At;
                float along = Vector2.Dot(to, way);
                if (i == from || along < 4f || along < to.magnitude * 0.35f) continue;
                float s = to.magnitude * (2.2f - along / to.magnitude);
                if (s < score) { score = s; best = i; }
            }
            return best;
        }

        // ---- Drawing ----

        private void OnGUI()
        {
            UiStyle.Begin();
            MakeStyles();
            if (!IsOpen)
            {
                if (toast != null && Time.unscaledTime < toastUntil)
                {
                    // Under the hint card when one's up, not on top of it.
                    var t = new Rect((Screen.width - 340f) * 0.5f, Mathf.Max(16f, TutorialHints.CardBottom + 8f), 340f, 30f);
                    UiStyle.Toast(t, UiStyle.Gold);
                    UiStyle.Print(t, toast, small);
                }
                return;
            }

            GUI.depth = -10;
            string germ = PlayerSpecies.CurrentId;
            GermTree tree = MutationTree.Yours;
            int u = UiStyle.U;
            var full = new Rect(0f, 0f, Screen.width, Screen.height);
            UiStyle.Fill(full, UiStyle.Ink);
            UiStyle.Window(full, Section.Mutations, $"{PlayerSpecies.Current.Name}'s mutations");
            var page = new Rect(3 * u, UiStyle.TitleH + u, full.width - 6 * u, full.height - UiStyle.TitleH - 4 * u);
            UiStyle.Fill(page, UiStyle.Night);
            UiStyle.Wallpaper(page);
            UiStyle.TitleNote(page.width >= 900f ? $"{Genome.Material} genetic material to spend" : $"{Genome.Material}", "mutations");
            if (UiStyle.Button(UiStyle.TitleRight, "Back", focusable: false)) { Close(); return; }

            // The tree gets all the room there is; what's picked is explained at the side, or underneath on a narrow screen.
            bool wide = page.width >= 940f;
            float side = wide ? Mathf.Round(Mathf.Clamp(page.width * 0.25f, 290f, 420f)) : page.width;
            float under = wide ? 0f : Mathf.Clamp(page.height * 0.34f, 150f, 210f);
            var info = wide ? new Rect(page.xMax - side, page.y, side, page.height) : new Rect(page.x, page.yMax - under, page.width, under);
            var room = new Rect(page.x, page.y, page.width - (wide ? side : 0f), page.height - under);
            UiStyle.Fill(info, UiStyle.NightDark);
            UiStyle.Fill(wide ? new Rect(info.x, info.y, u, info.height) : new Rect(info.x, info.y, info.width, u), UiStyle.Ink);
            float key = room.width >= 720f && room.height >= 420f ? Key(room, germ) : 0f;
            var field = new Rect(room.x + 4f, room.y + 4f, room.width - 8f, room.height - 8f - key);
            picture.Draw(field, tree, u + 1);
            Face(field, germ);
            for (int i = 0; i < tree.Nodes.Count; i++) Node(field, tree.Nodes[i], picture.Scale >= 2f); // Smaller, the names would run into each other: the panel says it.
            Explain(info, wide, germ, tree);
        }

        /// <summary>The colour key along the bottom. Returns how much room it took.</summary>
        private static float Key(Rect room, string germ)
        {
            const float h = 36f;
            float total = -8f;
            for (Trait t = Trait.Attack; t <= Trait.Shell; t++) total += UiStyle.TagWidth(TraitLook.Word(t, germ)) + 8f;
            float x = Mathf.Round(room.center.x - total * 0.5f), y = room.yMax - h;
            for (Trait t = Trait.Attack; t <= Trait.Shell; t++) x += UiStyle.Tag(new Vector2(x, y + 2f), TraitLook.Icon(t), TraitLook.Word(t, germ), TraitLook.Colour(t)) + 8f;
            return h;
        }

        /// <summary>The germ's own face, in the middle of its body.</summary>
        private void Face(Rect field, string germ)
        {
            if (germ == SpeciesCatalog.ShapeShifter) return;
            Vector2 at = picture.On(field, germ == SpeciesCatalog.Bacterium ? MutationTree.RingAt : Vector2.zero);
            UiStyle.Picture(germ, at, Mathf.Clamp(Mathf.FloorToInt(picture.Scale * 54f / 24f), 1, 8));
        }

        private void Node(Rect field, TreeNode n, bool names)
        {
            Mutation m = MutationTree.Find(n.Id);
            Genome.Verdict v = Genome.Check(m.Id);
            bool owned = v == Genome.Verdict.Owned, locked = v == Genome.Verdict.NeedsEarlier, can = v == Genome.Verdict.Ok;
            int u = UiStyle.U, scale = Mathf.Clamp(Mathf.FloorToInt((picture.Scale * 21f - 8f) / 16f), 1, 5);
            float size = 16 * scale + 5 * u + 4f;
            // It swells for a moment as it grows.
            if (grownAt.TryGetValue(m.Id, out float since) && !GameSettings.ReduceMotion)
            {
                float t = (Time.unscaledTime - since) / 0.35f;
                if (t < 1f) size += Mathf.Round(Mathf.Sin(t * Mathf.PI) * 14f);
            }
            Vector2 at = picture.On(field, n.At);
            var r = new Rect(Mathf.Round(at.x - size * 0.5f), Mathf.Round(at.y - size * 0.5f), Mathf.Round(size), Mathf.Round(size));
            bool hover = r.Contains(Event.current.mousePosition);
            Color own = TraitLook.Colour(m.Trait);
            if (Event.current.type == EventType.Repaint)
            {
                if (m.Id == selected) UiStyle.Well(new Rect(r.x - 2 * u, r.y - 2 * u, r.width + 4 * u, r.height + 4 * u), UiStyle.White, UiStyle.White);
                // Grown: its whole colour. Open: pale, with its colour as the edge. Not yet: dark.
                Color fill = owned ? own : locked ? UiStyle.NightDark : Color.Lerp(own, UiStyle.White, can ? 0.72f : 0.3f);
                if (!owned && !locked && !can) fill = Color.Lerp(UiStyle.Night, own, 0.4f);
                if (hover) fill = Color.Lerp(fill, UiStyle.White, 0.25f);
                Color edge = owned || can ? UiStyle.Ink : locked ? UiStyle.NightLight : own;
                UiStyle.Box(r, fill, locked ? UiStyle.Night : Color.Lerp(fill, UiStyle.White, 0.55f), locked ? UiStyle.NightDark : Color.Lerp(fill, UiStyle.Hex(0x3A1A5E), 0.4f), locked ? 1 : 2, edge);
                UiStyle.Picture(m.Id, new Vector2(r.center.x, r.center.y - u * 0.5f), scale, locked ? 0.4f : 1f);
            }
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { selected = m.Id; Sound.Play(Sfx.Fit, 0.35f); }
            int nav = UiNav.Register(r);
            if (UiNav.IsFocused(nav) && Event.current.type == EventType.Repaint) selected = m.Id;
            // A (or Enter) grows the one the ring is on.
            if (UiNav.Pressed(nav)) BuySelected();

            if (owned) UiStyle.Picture("check", new Vector2(r.xMax - 3f, r.y + 3f), Mathf.Max(1, scale - 1));
            else
            {
                // What it costs, on a little plate over its corner.
                var price = new Rect(r.xMax - 15f, r.y - 9f, 28f, 24f);
                UiStyle.Box(price, can ? UiStyle.White : UiStyle.NightDark, can ? UiStyle.White : UiStyle.NightLight, can ? own : UiStyle.NightDark);
                UiStyle.Write(new Rect(price.x, price.y - 1f, price.width, price.height), m.Cost.ToString(), UiStyle.Body, can ? UiStyle.Ink : UiStyle.NightText, TextAnchor.MiddleCenter);
            }
            if (!names) return;
            float nw = Mathf.Min(picture.Scale * 38f, 150f);
            var label = new Rect(r.center.x - nw * 0.5f, n.NameAbove ? r.y - 38f - 2f : r.yMax + 2f, nw, 38f);
            UiStyle.WriteOver(label, m.Name, locked ? UiStyle.NightText : UiStyle.White, n.NameAbove ? TextAnchor.LowerCenter : TextAnchor.UpperCenter);
        }

        private void Explain(Rect r, bool wide, string germ, GermTree tree)
        {
            Mutation m = MutationTree.Find(selected);
            if (m == null) return;
            Genome.Verdict v = Genome.Check(m.Id);
            float x = r.x + 20f, w = r.width - 40f, y = r.y + 16f, bottom = r.yMax - 16f;
            const float buttonH = 48f;
            string label = v switch
            {
                Genome.Verdict.Ok when lookOnly => "Grow it inside a cell",
                Genome.Verdict.Ok => UiNav.Active ? $"{Prompts.Name("Press")}: grow it" : "Grow it",
                Genome.Verdict.Owned => "Grown",
                Genome.Verdict.NeedsEarlier => "Not yet",
                _ => $"{m.Cost - Genome.Material} more to find",
            };
            float buttonW = wide ? w : Mathf.Min(260f, w * 0.4f);
            var button = new Rect(wide ? x : r.xMax - 20f - buttonW, bottom - buttonH, buttonW, buttonH);
            if (wide)
            {
                float pic = Mathf.Min(w, r.height * 0.36f);
                EscMenu.Stage(new Rect(x + (w - pic) * 0.5f, y, pic, pic), previewRig != null ? previewRig.Texture : null, germ);
                y += pic + 18f;
            }
            else w -= buttonW + 20f;
            UiStyle.Write(new Rect(x, y, w, 30f), m.Name, UiStyle.Large, UiStyle.White);
            y += 34f;
            UiStyle.Tag(new Vector2(x, y), TraitLook.Icon(m.Trait), TraitLook.Word(m.Trait, germ), TraitLook.Colour(m.Trait));
            y += 34f;
            string text = Prompts.Fill(m.Effect);
            float h = says.CalcHeight(new GUIContent(text), w);
            GUI.Label(new Rect(x, y, w, h), text, says);
            y += h + 10f;
            string also = v == Genome.Verdict.NeedsEarlier ? $"First grow {First(tree.Find(m.Id))}." : v == Genome.Verdict.Ok && !lookOnly ? "You keep it for good: there are no refunds." : null;
            if (also != null)
            {
                float ah = note.CalcHeight(new GUIContent(also), w);
                GUI.Label(new Rect(x, y, w, ah), also, note);
                y += ah + 10f;
            }
            // What you grew as another germ and still works, so nothing you own is out of sight.
            string others = Others(tree);
            if (wide && others != null)
            {
                float oh = note.CalcHeight(new GUIContent(others), w);
                if (button.y - 12f - oh > y) GUI.Label(new Rect(x, button.y - 12f - oh, w, oh), others, note);
            }
            if (UiStyle.Button(button, label, primary: true, enabled: v == Genome.Verdict.Ok && !lookOnly, focusable: false)) BuySelected();
        }

        private static string First(TreeNode n)
        {
            string s = null;
            foreach (string id in n.Needs) s = s == null ? MutationTree.Find(id).Name : $"{s} or {MutationTree.Find(id).Name}";
            return s;
        }

        private static string Others(GermTree tree)
        {
            string s = null;
            foreach (string id in Genome.OwnedIds)
                if (!tree.Holds(id) && Genome.Works(id)) s = s == null ? MutationTree.Find(id).Name : $"{s}, {MutationTree.Find(id).Name}";
            return s == null ? null : $"Also yours, from another germ: {s}.";
        }

        private void MakeStyles()
        {
            if (says != null) return;
            says = UiStyle.Label(UiStyle.Body + 2, UiStyle.White, wrap: true);
            note = UiStyle.Label(UiStyle.Body, UiStyle.NightText, wrap: true);
            small = UiStyle.Label(UiStyle.Small, UiStyle.PlateText, TextAnchor.MiddleCenter, wrap: true);
        }
    }
}
