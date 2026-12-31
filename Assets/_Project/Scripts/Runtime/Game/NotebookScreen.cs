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
            float w = Mathf.Min(920f, Screen.width - 30f), h = Mathf.Min(560f, Screen.height - 30f);
            var panel = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
            UiStyle.Sheet(panel);

            UiStyle.Print(new Rect(panel.x + 28f, panel.y + 18f, w - 56f, 36f), "Notebook", head);
            UiStyle.Print(new Rect(panel.x + 28f, panel.y + 24f, w - 56f, 26f),
                $"<b>{FoundCount}</b> of {TotalCount} pages found.   {{Back}} to close", smallRight);

            float listW = Mathf.Min(270f, w * 0.36f);
            var list = new Rect(panel.x + 20f, panel.y + 68f, listW, h - 88f);
            var page = new Rect(list.xMax + 28f, list.y, panel.xMax - list.xMax - 52f, list.height);
            // The page's margin line, in ink like a ruled notebook's.
            UiStyle.Fill(new Rect(list.xMax + 13f, list.y, 1.5f, list.height), new Color(UiStyle.Coral.r, UiStyle.Coral.g, UiStyle.Coral.b, 0.55f));
            DrawList(list);
            DrawPage(page);
        }

        private void DrawList(Rect r)
        {
            const float rowH = 26f, headH = 30f;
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
                    UiStyle.Print(new Rect(8f, y + 6f, r.width - 26f, 22f), NotebookCatalog.SectionTitle(s.Section), section);
                    y += headH;
                    last = s.Section;
                }
                var row = new Rect(0f, y, r.width - 18f, rowH - 2f);
                bool known = Encyclopedia.IsKnown(s.Id);
                bool isNew = known && !seen.Contains(s.Id);
                string label = known ? Encyclopedia.Lookup(s.Id)?.title ?? s.Id : "?";
                if (isNew) label += $"   <color=#{ColorUtility.ToHtmlStringRGB(Coral)}><size=12>new</size></color>";
                GUIStyle style = s.Id == selected ? itemSelected : known ? item : blank;
                if (s.Id == selected) UiStyle.Rounded(new Rect(row.x, row.y + 3f, 4f, row.height - 6f), UiStyle.MintDark, 2f);
                if (GUI.Button(row, label, style)) Select(s.Id);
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
            // The section, hand-lettered beside the title, like a label on a specimen.
            string sectionName = NotebookCatalog.SectionTitle(slot.Section);
            if (sectionName != e.title)
            {
                float tw = title.CalcSize(new GUIContent(e.title)).x;
                UiStyle.Print(new Rect(Mathf.Min(tw + 14f, textW - 160f), 2f, 200f, 32f), sectionName, lettering);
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
            head = UiStyle.Headline(UiStyle.Title, Ink);
            section = UiStyle.Label(UiStyle.Small, FadedInk, bold: true);
            title = UiStyle.Headline(UiStyle.Heading, Ink);
            lettering = UiStyle.Lettering(UiStyle.Large + 2, UiStyle.MintDark, TextAnchor.MiddleLeft);
            body = UiStyle.Label(UiStyle.Body + 1, Ink, wrap: true);
            small = UiStyle.Label(UiStyle.Small, FadedInk);
            smallRight = UiStyle.Label(UiStyle.Small, Ink, TextAnchor.UpperRight);
            // Rows let the paper show through; the selected one is washed mint.
            var clear = new Color(0f, 0f, 0f, 0f);
            item = Row(Ink, clear, UiStyle.PaperHover);
            itemSelected = Row(Ink, UiStyle.MintLight, UiStyle.MintLight);
            blank = Row(FadedInk, clear, UiStyle.PaperHover);
            none = GUIStyle.none;
        }

        private static GUIStyle Row(Color text, Color fill, Color hover)
        {
            var s = new GUIStyle(GUI.skin.button)
            {
                font = UiStyle.Text, fontSize = UiStyle.Body - 1, alignment = TextAnchor.MiddleLeft, richText = true,
                padding = new RectOffset(14, 8, 2, 2), border = new RectOffset(0, 0, 0, 0),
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
    }
}
