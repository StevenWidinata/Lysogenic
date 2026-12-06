using System.Collections.Generic;
using Lysogenic.Core;
using Lysogenic.Infection;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lysogenic.Game
{
    /// <summary>
    /// The notebook (Tab). A list of every page on the left, by section, with the ones you haven't found as blank
    /// slots saying how to fill them; the open page on the right. Time stands still while it's open, like the pause
    /// menu. Placeholder look until the art pass, in the same paper style as the mutation screen.
    /// </summary>
    public sealed class NotebookScreen : MonoBehaviour
    {
        private static readonly Color Paper = new(0.96f, 0.94f, 0.88f);
        private static readonly Color Ink = new(0.16f, 0.13f, 0.18f);
        private static readonly Color FadedInk = new(0.16f, 0.13f, 0.18f, 0.55f);
        private static readonly Color Line = new(0.16f, 0.13f, 0.18f, 0.15f);
        private static readonly Color Mint = new(0.55f, 0.95f, 0.78f);
        private static readonly Color Coral = new(0.93f, 0.38f, 0.34f);

        private InputAction pause;
        private InputActionMap playerMap;
        private string selected;
        private int closedFrame = -10;
        private Vector2 listScroll, pageScroll;
        private readonly HashSet<string> seen = new();
        private GUIStyle head, section, item, itemSelected, blank, title, body, small, smallRight, bar, thumb, none;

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
            Keyboard k = Keyboard.current;
            bool tab = k != null && k.tabKey.wasPressedThisFrame;
            if (IsOpen)
            {
                if (tab || pause.WasPressedThisFrame()) Close();
                return;
            }
            if (tab && CanOpen) Open();
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            EverOpened = true;
            Time.timeScale = 0f;
            foreach (InputAction a in playerMap.actions)
                if (a != pause) a.Disable();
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
            MakeStyles();
            GUI.depth = -10;
            Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.55f));
            float w = Mathf.Min(920f, Screen.width - 30f), h = Mathf.Min(540f, Screen.height - 30f);
            var panel = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
            Fill(panel, Paper);

            GUI.Label(new Rect(panel.x + 24f, panel.y + 16f, w - 48f, 32f), "Notebook", head);
            GUI.Label(new Rect(panel.x + 24f, panel.y + 22f, w - 48f, 26f),
                $"<b>{FoundCount}</b> of {TotalCount} pages found.   <b>Tab</b> or <b>Esc</b> to close", smallRight);

            float listW = Mathf.Min(270f, w * 0.36f);
            var list = new Rect(panel.x + 16f, panel.y + 60f, listW, h - 76f);
            var page = new Rect(list.xMax + 24f, list.y, panel.xMax - list.xMax - 48f, list.height);
            Fill(new Rect(list.xMax + 11f, list.y, 1f, list.height), Line);

            // The thin thumb, only while the notebook draws: other screens keep the default.
            GUIStyle defaultThumb = GUI.skin.verticalScrollbarThumb;
            GUI.skin.verticalScrollbarThumb = thumb;
            DrawList(list);
            DrawPage(page);
            GUI.skin.verticalScrollbarThumb = defaultThumb;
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
            listScroll = GUI.BeginScrollView(r, listScroll, new Rect(0f, 0f, r.width - 18f, contentH), false, false, none, bar);
            float y = 0f;
            last = null;
            foreach (NotebookSlot s in NotebookCatalog.All)
            {
                if (s.Section != last)
                {
                    GUI.Label(new Rect(8f, y + 6f, r.width - 26f, 22f), NotebookCatalog.SectionTitle(s.Section), section);
                    y += headH;
                    last = s.Section;
                }
                var row = new Rect(0f, y, r.width - 18f, rowH - 2f);
                bool known = Encyclopedia.IsKnown(s.Id);
                bool isNew = known && !seen.Contains(s.Id);
                string label = known ? Encyclopedia.Lookup(s.Id)?.title ?? s.Id : "?";
                if (isNew) label += $"   <color=#{ColorUtility.ToHtmlStringRGB(Coral)}><size=12>new</size></color>";
                GUIStyle style = s.Id == selected ? itemSelected : known ? item : blank;
                if (s.Id == selected) Fill(new Rect(row.x, row.y, 4f, row.height), Coral);
                if (GUI.Button(row, label, style)) Select(s.Id);
                y += rowH;
            }
            GUI.EndScrollView();
        }

        private void DrawPage(Rect r)
        {
            NotebookSlot slot = NotebookCatalog.Find(selected);
            if (slot == null) return;
            if (!Encyclopedia.IsKnown(slot.Id))
            {
                GUI.Label(new Rect(r.x, r.y + 4f, r.width, 30f), "?", title);
                GUI.Label(new Rect(r.x, r.y + 40f, r.width, 60f),
                    $"Not found yet. {NotebookCatalog.FindHint(slot.Find)}.", body);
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
            foreach (string p in parts) contentH += body.CalcHeight(new GUIContent(p), textW) + 14f;
            pageScroll = GUI.BeginScrollView(r, pageScroll, new Rect(0f, 0f, textW, contentH), false, false, none, bar);
            GUI.Label(new Rect(0f, 0f, textW, 32f), e.title, title);
            string sectionName = NotebookCatalog.SectionTitle(slot.Section);
            if (sectionName != e.title) GUI.Label(new Rect(0f, 30f, textW, 18f), sectionName, small);
            float y = 58f;
            foreach (string p in parts)
            {
                float ph = body.CalcHeight(new GUIContent(p), textW);
                GUI.Label(new Rect(0f, y, textW, ph), p, body);
                y += ph + 14f;
            }
            GUI.EndScrollView();
        }

        private void MakeStyles()
        {
            if (head != null) return;
            head = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold, richText = true };
            head.normal.textColor = Ink;
            section = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, richText = true };
            section.normal.textColor = FadedInk;
            title = new GUIStyle(head) { fontSize = 21 };
            body = new GUIStyle(GUI.skin.label) { fontSize = 15, richText = true, wordWrap = true };
            body.normal.textColor = Ink;
            small = new GUIStyle(GUI.skin.label) { fontSize = 13, richText = true };
            small.normal.textColor = FadedInk;
            smallRight = new GUIStyle(small) { alignment = TextAnchor.UpperRight };
            smallRight.normal.textColor = Ink;
            item = Row(Ink, Paper, Color.Lerp(Paper, Mint, 0.35f));
            itemSelected = Row(Ink, Color.Lerp(Paper, Mint, 0.55f), Color.Lerp(Paper, Mint, 0.55f));
            blank = Row(FadedInk, Paper, Color.Lerp(Paper, Mint, 0.2f));
            // A thin ink scrollbar instead of the default grey one.
            // Same name as the default thumb, which is how a scrollbar finds its thumb style.
            thumb = new GUIStyle { name = GUI.skin.verticalScrollbarThumb.name, fixedWidth = 6f, border = new RectOffset(0, 0, 0, 0) };
            thumb.normal.background = Solid(new Color(Ink.r, Ink.g, Ink.b, 0.35f));
            bar = new GUIStyle(GUI.skin.verticalScrollbar) { fixedWidth = 6f, border = new RectOffset(0, 0, 0, 0), margin = new RectOffset(6, 0, 0, 0) };
            bar.normal.background = Solid(Line);
            none = GUIStyle.none;
        }

        private static GUIStyle Row(Color text, Color fill, Color hover)
        {
            var s = new GUIStyle(GUI.skin.button)
            {
                fontSize = 14, alignment = TextAnchor.MiddleLeft, richText = true,
                padding = new RectOffset(14, 8, 2, 2), border = new RectOffset(0, 0, 0, 0),
            };
            s.normal.background = Solid(fill);
            s.hover.background = Solid(hover);
            s.active.background = Solid(Mint);
            s.focused.background = s.normal.background;
            s.normal.textColor = s.hover.textColor = s.focused.textColor = text;
            s.active.textColor = Ink;
            return s;
        }

        private static void Fill(Rect r, Color c)
        {
            Color was = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = was;
        }

        private static Texture2D Solid(Color c)
        {
            var t = new Texture2D(1, 1) { hideFlags = HideFlags.DontSave };
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }
    }
}
