using System.Collections.Generic;
using Lysogenic.Core;
using Lysogenic.Infection;
using Lysogenic.Audio;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lysogenic.Game
{
    /// <summary>
    /// The notebook, from the pause menu (Tab shows single facts, <see cref="Facts"/>). A list of every page on the left, by section, with the ones you haven't found as blank
    /// slots saying how to fill them; the open page on the right. Time stands still while it's open, like the pause
    /// menu. A sheet of lab paper in the game's UI style (<see cref="UiStyle"/>), like the mutation screen and body map.
    /// </summary>
    public sealed class NotebookScreen : MonoBehaviour
    {
        private static readonly Color Ink = UiStyle.Ink;
        private static readonly Color FadedInk = UiStyle.InkSoft;
        private static readonly Color Coral = UiStyle.Coral;

        private InputAction pause;
        private InputAction toggle;
        private InputActionMap playerMap;
        private string selected;
        private int closedFrame = -10;
        private Vector2 listScroll, pageScroll;
        private bool bring;
        private readonly HashSet<string> seen = new();
        private GUIStyle head, section, item, itemSelected, blank, title, lettering, body, small, smallRight, none;

        public static NotebookScreen Current { get; private set; }
        public bool IsOpen { get; private set; }
        /// <summary>The pause key belongs to this screen right now (it's open, or just closed with that key).</summary>
        public bool HoldsPause => IsOpen || closedFrame == Time.frameCount;
        public string Selected => selected;
        /// <summary>It has been opened at least once this session.</summary>
        public bool EverOpened { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        /// <summary>Pages found so far, out of every page the notebook has.</summary>
        public static int FoundCount
        {
            get
            {
                int n = 0;
                foreach (NotebookSlot s in NotebookCatalog.All) if (Encyclopedia.IsKnown(s.Id)) n++;
                return n;
            }
        }

        public static int TotalCount => NotebookCatalog.All.Count;

        private void Awake()
        {
            pause = InputSystem.actions.FindAction("Player/Pause", true);
            toggle = InputSystem.actions.FindAction("Player/Notebook", true);
            playerMap = pause.actionMap;
        }

        private void OnEnable() => Current = this;

        private void OnDisable()
        {
            if (IsOpen) Close();
            if (Current == this) Current = null;
        }

        /// <summary>While playing, with no other screen or menu up.</summary>
        public bool CanOpen =>
            GameSession.Current != null && GameSession.Current.State == GameSession.Mode.Playing && Time.timeScale > 0f
            && (MutationScreen.Current == null || !MutationScreen.Current.IsOpen);

        private void Update()
        {
            bool tab = toggle.WasPressedThisFrame();
            if (IsOpen)
            {
                if (tab || pause.WasPressedThisFrame() || UiNav.BackPressed) Close();
                // The right stick reads down the page.
                pageScroll.y = Mathf.Max(0f, pageScroll.y - UiNav.ScrollStick * 700f * Time.unscaledDeltaTime);
                return;
            }
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            UiNav.Reset(focusFirst: false);
            Sound.Play(Sfx.UiOpen, 0.5f);
            EverOpened = true;
            Time.timeScale = 0f;
            foreach (InputAction a in playerMap.actions)
                if (a != pause && a != toggle) a.Disable();
            PointerGate.Hold();
            // Open on the newest page you haven't read yet, else where you were.
            string newest = null;
            foreach (EncyclopediaEntry e in Encyclopedia.Entries)
                if (!seen.Contains(e.id)) newest = e.id;
            if (newest != null || selected == null) Select(newest ?? FirstFound());
            bring = true;
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            Sound.Play(Sfx.UiClose, 0.45f);
            closedFrame = Time.frameCount;
            Time.timeScale = 1f;
            foreach (InputAction a in playerMap.actions) a.Enable();
            PointerGate.Release();
        }

        /// <summary>Open a page (found or blank) by its id.</summary>
        public void Select(string id)
        {
            selected = id;
            pageScroll = Vector2.zero;
            if (Encyclopedia.IsKnown(id)) seen.Add(id);
        }

        /// <summary>How many of a section's pages you have: "2 / 9".</summary>
        private static string Found(NotebookSection section)
        {
            int have = 0, all = 0;
            foreach (NotebookSlot s in NotebookCatalog.All)
            {
                if (s.Section != section) continue;
                all++;
                if (Encyclopedia.IsKnown(s.Id)) have++;
            }
            return $"{have} / {all}";
        }

        private static string FirstFound()
        {
            foreach (NotebookSlot s in NotebookCatalog.All) if (Encyclopedia.IsKnown(s.Id)) return s.Id;
            return NotebookCatalog.All[0].Id;
        }

        // ---- Drawing ----

        private void OnGUI()
        {
            if (!IsOpen) return;
            UiStyle.Begin();
            MakeStyles();
            GUI.depth = -10;
            UiStyle.DimScreen();
            float w = Mathf.Min(1060f, Screen.width - 24f), h = Mathf.Min(Mathf.Max(600f, Screen.height * 0.7f), Screen.height - 24f);
            var panel = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
            Rect inside = UiStyle.Window(panel, Section.Notebook, "Notebook");
            UiStyle.TitleNote($"{FoundCount} of {TotalCount} pages found");

            float listW = Mathf.Min(300f, w * 0.36f);
            var list = new Rect(inside.x, inside.y, listW, inside.height);
            var page = new Rect(list.xMax + 14f, list.y, inside.xMax - list.xMax - 14f, list.height);
            UiStyle.Well(list, UiStyle.White, Section.Notebook.Dark);
            UiStyle.Box(page, UiStyle.White, UiStyle.White, Section.Notebook.Light);
            DrawList(new Rect(list.x + 4f, list.y + 4f, list.width - 8f, list.height - 8f));
            DrawPage(new Rect(page.x + 20f, page.y + 16f, page.width - 34f, page.height - 30f));
            // Last, so the ring still starts on the list.
            if (UiStyle.Button(UiStyle.TitleRight, "Back")) Close();
        }

        private void DrawList(Rect r)
        {
            const float rowH = 28f, headH = 36f;
            float contentH = 0f;
            NotebookSection? last = null;
            foreach (NotebookSlot s in NotebookCatalog.All)
            {
                if (s.Section != last) { contentH += headH; last = s.Section; }
                contentH += rowH;
            }
            listScroll = GUI.BeginScrollView(r, listScroll, new Rect(0f, 0f, r.width - 18f, contentH), false, false, none, GUI.skin.verticalScrollbar);
            float y = 0f;
            last = null;
            foreach (NotebookSlot s in NotebookCatalog.All)
            {
                if (s.Section != last)
                {
                    var bar = new Rect(2f, y + 5f, r.width - 22f, 26f);
                    UiStyle.Box(bar, Look(s.Section).Colour);
                    UiStyle.Picture(Look(s.Section).Icon, new Vector2(bar.x + 15f, bar.center.y - 1f), 1);
                    UiStyle.Write(new Rect(bar.x + 28f, bar.y, bar.width - 32f, bar.height - 2f), NotebookCatalog.SectionTitle(s.Section), UiStyle.Body, UiStyle.Ink);
                    UiStyle.Write(new Rect(bar.x, bar.y, bar.width - 8f, bar.height - 2f), Found(s.Section), UiStyle.Small, UiStyle.Ink, TextAnchor.MiddleRight);
                    y += headH;
                    last = s.Section;
                }
                var row = new Rect(0f, y, r.width - 18f, rowH - 2f);
                bool known = Encyclopedia.IsKnown(s.Id);
                bool isNew = known && !seen.Contains(s.Id);
                string label = known ? Encyclopedia.Lookup(s.Id)?.title ?? s.Id : "Not found yet";
                GUIStyle style = s.Id == selected ? itemSelected : known ? item : blank;
                if (GUI.Button(row, label, style)) Select(s.Id);
                if (s.Id == selected) UiStyle.Picture("cursor", new Vector2(row.x + 9f, row.center.y), 1);
                if (isNew) UiStyle.Tag(new Vector2(row.xMax - UiStyle.TagWidth("new") - 2f, row.y + 1f), "ultimate", "new", UiStyle.Gold);
                if (bring && s.Id == selected && Event.current.type == EventType.Repaint)
                {
                    // Opened: have the page you're on in the middle of the list.
                    bring = false;
                    listScroll.y = Mathf.Clamp(y - r.height * 0.5f, 0f, Mathf.Max(0f, contentH - r.height));
                }
                int nav = UiNav.Register(row);
                if (UiNav.IsFocused(nav) && selected != s.Id && Event.current.type == EventType.Repaint) Select(s.Id);
                y += rowH;
            }
            GUI.EndScrollView();
            UiNav.KeepInView(ref listScroll, r);
        }

        private void DrawPage(Rect r)
        {
            NotebookSlot slot = NotebookCatalog.Find(selected);
            if (slot == null) return;
            if (!Encyclopedia.IsKnown(slot.Id))
            {
                UiStyle.Print(new Rect(r.x, r.y + 4f, r.width, 30f), "?", title);
                UiStyle.Print(new Rect(r.x, r.y + 40f, r.width, 60f),
                    $"Not found yet. {NotebookCatalog.FindHint(slot)}.", body);
                return;
            }
            EncyclopediaEntry e = Encyclopedia.Lookup(slot.Id);
            if (e == null) return;
            string[] parts =
            {
                $"<b>What it is.</b> {e.whatItIs}",
                $"<b>What it does in the body.</b> {e.whatItDoes}",
                $"<b>What it means for you.</b> {e.whatItMeansForYou}",
            };
            float textW = r.width - 18f;
            float contentH = 44f;
            foreach (string p in parts) contentH += body.CalcHeight(new GUIContent(Prompts.Fill(p)), textW) + 14f;
            pageScroll = GUI.BeginScrollView(r, pageScroll, new Rect(0f, 0f, textW, contentH), false, false, none, GUI.skin.verticalScrollbar);
            UiStyle.Print(new Rect(0f, 0f, textW, 34f), e.title, title);
            // The section, as a tag beside the title.
            string sectionName = NotebookCatalog.SectionTitle(slot.Section);
            if (sectionName != e.title)
            {
                float tw = title.CalcSize(new GUIContent(e.title)).x;
                UiStyle.Tag(new Vector2(Mathf.Min(tw + 14f, textW - UiStyle.TagWidth(sectionName) - 4f), 4f), Look(slot.Section).Icon, sectionName, Look(slot.Section).Colour);
            }
            float y = 52f;
            foreach (string p in parts)
            {
                float ph = body.CalcHeight(new GUIContent(Prompts.Fill(p)), textW);
                UiStyle.Print(new Rect(0f, y, textW, ph), p, body);
                y += ph + 14f;
            }
            GUI.EndScrollView();
        }

        private void MakeStyles()
        {
            if (head != null) return;
            head = UiStyle.Pixel(UiStyle.Title, Ink);
            section = UiStyle.Label(UiStyle.Small, FadedInk, bold: true);
            title = UiStyle.Pixel(UiStyle.Heading, Ink);
            lettering = UiStyle.Lettering(UiStyle.Large + 2, UiStyle.MintDark, TextAnchor.MiddleLeft);
            body = UiStyle.Label(UiStyle.Body + 1, Ink, wrap: true);
            small = UiStyle.Label(UiStyle.Small, FadedInk);
            smallRight = UiStyle.Label(UiStyle.Small, Ink, TextAnchor.UpperRight);
            // Rows let the page show through; the selected one takes the notebook's colour, and the spike points at it.
            var clear = new Color(0f, 0f, 0f, 0f);
            item = Row(Ink, clear, UiStyle.PaperHover);
            itemSelected = Row(Ink, Section.Notebook.Light, Section.Notebook.Light);
            blank = Row(FadedInk, clear, UiStyle.PaperHover);
            none = GUIStyle.none;
        }

        private static GUIStyle Row(Color text, Color fill, Color hover)
        {
            var s = new GUIStyle(GUI.skin.button)
            {
                font = UiStyle.Text, fontSize = UiStyle.Body - 1, alignment = TextAnchor.MiddleLeft, richText = true,
                padding = new RectOffset(22, 8, 2, 2), border = new RectOffset(0, 0, 0, 0),
            };
            s.normal.background = Solid(fill);
            s.hover.background = Solid(hover);
            s.active.background = Solid(UiStyle.Mint);
            s.focused.background = s.normal.background;
            s.normal.textColor = s.hover.textColor = s.focused.textColor = text;
            s.active.textColor = Ink;
            return s;
        }

        private static Texture2D Solid(Color c) => UiStyle.Solid(c);

        /// <summary>Each part of the notebook's picture and colour.</summary>
        private static (string Icon, Color Colour) Look(NotebookSection s) => s switch
        {
            NotebookSection.Cells => ("area", UiStyle.Hex(0xFFA9C6)),
            NotebookSection.Immune => ("damage", UiStyle.Hex(0xFF9A8F)),
            NotebookSection.Body => ("map", UiStyle.Hex(0x9CCBFF)),
            _ => ("germs", UiStyle.Hex(0x8FE8CC)),
        };
    }
}
