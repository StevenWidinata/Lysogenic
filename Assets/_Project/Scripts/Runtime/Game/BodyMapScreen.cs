using Lysogenic.Core;
using Lysogenic.Immune;
using Lysogenic.Audio;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lysogenic.Game
{
    /// <summary>
    /// The map (M). It opens on the organ you're in as a 3D model with the statues you can travel to (<see cref="OrganMap"/>,
    /// Phase 38); a button steps back to the whole body, styled as an anatomy chart. There the person is drawn in code, with each part of the body
    /// filled by its state: taken, being infected (filling up as cells fall), open, locked, or later. Click a part for
    /// its progress, what opens it and a line about what it does. A strip along the bottom shows the body clock and
    /// when the fever, antibodies and T cells arrive. Time stands still while it's open. Placeholder look until the
    /// art pass.
    /// </summary>
    public sealed class BodyMapScreen : MonoBehaviour
    {
        // The anatomy chart's colours (UiStyle for the shared ones): skin the lungs' tissue pink, the hub vessel red.
        private static readonly Color Ink = UiStyle.Ink;
        private static readonly Color FadedInk = UiStyle.InkSoft;
        private static readonly Color Line = UiStyle.InkLine;
        private static readonly Color Mint = UiStyle.Mint;
        private static readonly Color Coral = UiStyle.Coral;
        private static readonly Color Skin = UiStyle.Hex(0xF8D5CF);
        private static readonly Color Vessel = new(0.76f, 0.16f, 0.25f, 0.45f);
        private static readonly Color OpenFill = UiStyle.Paper;
        private static readonly Color LockedFill = UiStyle.Hex(0xC9C1D3);
        private static readonly Color HubFill = UiStyle.Hex(0xC2283F);

        public enum View { Organ, Body }

        private OrganMap organ;
        private InputAction pause;
        private InputAction toggle;
        private InputActionMap playerMap;
        private int closedFrame = -10;
        private string selected;
        private PlayStyle style;
        private Texture2D figure, blob, ring;
        private GUIStyle head, title, body, small, smallRight, label, tipStyle;

        public static BodyMapScreen Current { get; private set; }
        public bool IsOpen { get; private set; }
        public bool HoldsPause => IsOpen || closedFrame == Time.frameCount;
        public string Selected => selected;
        /// <summary>The organ in 3D, or the whole body.</summary>
        public View Showing { get; private set; }
        /// <summary>The organ's model while the map is open, or null.</summary>
        public OrganMap Organ => organ;
        public bool EverOpened { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        private void Awake()
        {
            pause = InputSystem.actions.FindAction("Player/Pause", true);
            toggle = InputSystem.actions.FindAction("Player/Map", true);
            playerMap = pause.actionMap;
            if (!TryGetComponent(out Explorer _)) gameObject.AddComponent<Explorer>();
        }

        private void OnEnable() => Current = this;

        private void OnDisable()
        {
            if (IsOpen) Close();
            if (Current == this) Current = null;
        }

        private void OnDestroy()
        {
            foreach (Texture2D t in new[] { figure, blob, ring }) if (t != null) Destroy(t);
        }

        /// <summary>While playing, with no other screen or menu up (they all stop time).</summary>
        public bool CanOpen => GameSession.Current != null && GameSession.Current.State == GameSession.Mode.Playing && Time.timeScale > 0f;

        private void Update()
        {
            bool m = toggle.WasPressedThisFrame();
            if (IsOpen)
            {
                if (m || pause.WasPressedThisFrame() || UiNav.BackPressed) Close();
                return;
            }
            if (m && CanOpen) Open();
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
            // Time stands still while it's open, so counting once is enough.
            style = GameSession.Current.Style;
            // Start on where you are.
            selected = (BodyAtlas.ForZone(GameSession.Current?.ZoneName) ?? BodyAtlas.Find(BodyAtlas.Lungs)).Id;
            if (organ != null) Destroy(organ.gameObject);
            organ = OrganMap.Create(GameSession.Current.ZoneName);
            Showing = organ != null ? View.Organ : View.Body;
            // The statue you'd most likely want: the one you rested at last.
            if (organ != null && World.RestingCell.Last != null) organ.Select(World.RestingCell.Last.name, look: false);
        }

        /// <summary>From the organ to the whole body, or back.</summary>
        public void Show(View view)
        {
            if (view == View.Organ && organ == null) return;
            Showing = view;
            UiNav.Reset(focusFirst: false);
            Sound.Play(Sfx.UiMove, 0.5f);
        }

        /// <summary>To a statue you've woken. If you can't go now, the map says why and stays.</summary>
        public bool Travel(string zone, string restingCell)
        {
            GameSession session = GameSession.Current;
            if (session == null) return false;
            if (!session.CanTravel(out _))
            {
                Sound.Play(Sfx.UiDenied, 0.6f);
                return false;
            }
            if (IsOpen) Close();
            return session.TravelTo(zone, restingCell);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            if (organ != null) Destroy(organ.gameObject);
            organ = null;
            Sound.Play(Sfx.UiClose, 0.45f);
            closedFrame = Time.frameCount;
            Time.timeScale = 1f;
            foreach (InputAction a in playerMap.actions) a.Enable();
            PointerGate.Release();
        }

        public void Select(string id)
        {
            if (BodyAtlas.Find(id) != null) selected = id;
        }

        // ---- State of each part ----

        public static BodyPartState StateOf(BodyPart part)
        {
            return BodyAtlas.StateOf(part, Finished, Taken(part), Progression.Experience.Exp);
        }

        private static bool Finished(string organ) => GameSession.Current != null && GameSession.Current.IsOrganFinished(organ);

        /// <summary>Cells taken plus what the bacterium's colonies count for (a mat as two cells).</summary>
        private static int Taken(BodyPart part) => Cells(part) + Colonies(part);

        private static int Cells(BodyPart part) => part.Built && GameSession.Current != null ? GameSession.Current.TakenCells(part.Zone) : 0;

        private static int Colonies(BodyPart part) => part.Built && GameSession.Current != null ? GameSession.Current.ColonyPoints(part.Zone) : 0;

        private static int Total(BodyPart part) =>
            part.Built && GameSession.Current != null ? GameSession.Current.TotalCells(part.Zone, part.TotalCells) : part.TotalCells;

        // ---- Drawing ----

        private void OnGUI()
        {
            if (!IsOpen) return;
            UiStyle.Begin();
            MakeStyles();
            GUI.depth = -10;
            UiStyle.DimScreen();
            if (Showing == View.Organ && organ != null)
            {
                DrawOrgan();
                return;
            }
            float w = Mathf.Min(960f, Screen.width - 30f), h = Mathf.Min(620f, Screen.height - 30f);
            var panel = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
            UiStyle.Sheet(panel);
            UiStyle.Print(new Rect(panel.x + 28f, panel.y + 18f, w - 56f, 36f), "The body", head);
            UiStyle.Print(new Rect(panel.x + 28f, panel.y + 24f, w - 56f, 26f), Prompts.Fill((Prompts.UsingGamepad && Prompts.Name("Map") == "(unbound)" ? "Pick a part.   {Back} to close" : "Pick a part.   " + CloseHint)), smallRight);

            const float clockH = 84f;
            float figH = h - 64f - clockH - 12f;
            float scale = figH / BodyAtlas.FigureHeight;
            var fig = new Rect(panel.x + 40f, panel.y + 58f, BodyAtlas.FigureWidth * scale, figH);
            DrawFigure(fig, scale);

            // A gutter for the "You are here" callout, so it never runs into the details.
            float detailX = fig.xMax + 150f;
            DrawDetails(new Rect(detailX, panel.y + 64f, panel.xMax - detailX - 28f, figH - 10f));
            DrawClock(new Rect(panel.x + 28f, panel.yMax - clockH - 8f, w - 56f, clockH));
        }

        private const string CloseHint = "{Map} or {Back} to close";
        private static string Closing => Prompts.UsingGamepad && Prompts.Name("Map") == "(unbound)" ? "{Back} to close" : CloseHint;

        /// <summary>The organ in 3D on the left, and what's in it on the right: the statues first, because they're where you can go.</summary>
        private void DrawOrgan()
        {
            GameSession session = GameSession.Current;
            string zone = session.ZoneName;
            BodyPart part = BodyAtlas.ForZone(zone);
            float w = Mathf.Min(1480f, Screen.width - 24f), h = Mathf.Min(880f, Screen.height - 24f);
            var panel = new Rect(Mathf.Round((Screen.width - w) * 0.5f), Mathf.Round((Screen.height - h) * 0.5f), w, h);
            UiStyle.Sheet(panel);
            float side = Mathf.Clamp(w * 0.26f, 250f, 330f);
            var area = new Rect(panel.x + 6f, panel.y + 6f, w - side - 18f, h - 12f);
            string pressed = organ.Draw(area);
            if (pressed != null)
            {
                Sound.Play(Sfx.UiMove, 0.5f);
                organ.Select(pressed);
                }
            UiStyle.Print(new Rect(area.x + 20f, area.y + 14f, area.width, 40f), part != null ? part.Name : "Map", head);
            UiStyle.Print(new Rect(area.x + 20f, area.yMax - 30f, area.width - 40f, 20f),
                Prompts.UsingGamepad ? "Right stick turns it, the triggers zoom" : "Drag to turn it, scroll to zoom", small);

            var r = new Rect(area.xMax + 6f, panel.y + 22f, side - 22f, h - 44f);
            Fill(new Rect(r.x - 8f, panel.y + 18f, 1f, h - 36f), Line);
            r.xMin += 10f;
            UiStyle.Print(new Rect(r.x, r.y, r.width, 20f), Closing, smallRight);
            float y = r.y + 28f;
            if (part != null)
            {
                string progress = part.Built ? BodyAtlas.ProgressLine(Cells(part), Total(part), Colonies(part)) : null;
                string line = progress ?? BodyAtlas.StatusLine(part, StateOf(part), Finished, Progression.Experience.Exp);
                float lh = body.CalcHeight(new GUIContent(line), r.width);
                UiStyle.Print(new Rect(r.x, y, r.width, lh), line, body);
                y += lh + 6f;
                if (progress != null) UiStyle.Bar(new Rect(r.x, y, r.width, 8f), Taken(part) / (float)Mathf.Max(1, Total(part)), Mint, Line);
                y += 24f;
            }

            // Every statue here: the awake ones by name, the rest only counted.
            var awake = session.StatuesAwake(zone);
            int all = 0;
            foreach (World.RestingCell c in World.RestingCell.All) if (c.gameObject.scene.name == zone) all++;
            UiStyle.Print(new Rect(r.x, y, r.width, 28f), "Statues", title);
            UiStyle.Print(new Rect(r.x, y + 7f, r.width, 20f), $"{awake.Count} of {all} awake", smallRight);
            y += 36f;
            foreach (string name in awake)
            {
                bool picked = name == organ.Selected;
                var row = new Rect(r.x, y, r.width, 40f);
                bool clicked = UiStyle.Button(row, Explored.NameOf(zone, name), size: UiStyle.Body + 1);
                int nav = UiNav.LastIndex;
                if (picked) UiStyle.Rounded(new Rect(row.x + 8f, row.y + 9f, 5f, row.height - 18f), Mint, 2.5f);
                if (UiNav.IsFocused(nav) && !picked && Event.current.type == EventType.Repaint) { organ.Select(name); }
                // With the mouse a click picks it; with the ring it's picked already, so pressing goes there.
                if (clicked && UiNav.Active && picked) { Travel(zone, name); return; }
                if (clicked) { organ.Select(name); }
                y += 48f;
            }
            if (awake.Count < all)
            {
                string more = awake.Count == 0 ? "None awake yet. Rest in a resting cell to wake its statue. Then you can travel to it from here." : "Rest in a resting cell to wake its statue.";
                smallWrap ??= UiStyle.Label(UiStyle.Body, FadedInk, wrap: true);
                float mh = smallWrap.CalcHeight(new GUIContent(more), r.width);
                UiStyle.Print(new Rect(r.x, y, r.width, mh), more, smallWrap);
            }

            // The way there, at the bottom.
            bool can = session.CanTravel(out string why);
            string to = organ.Selected != null && awake.Contains(organ.Selected) ? organ.Selected : null;
            float by = r.yMax - 44f;
            float half = (r.width - 10f) * 0.5f;
            if (to != null)
            {
                if (!can)
                {
                    smallWrap ??= UiStyle.Label(UiStyle.Body, FadedInk, wrap: true);
                    float wh = smallWrap.CalcHeight(new GUIContent(why), r.width);
                    UiStyle.Print(new Rect(r.x, by - 62f - wh, r.width, wh), why, smallWrap);
                }
                if (UiStyle.Button(new Rect(r.x, by - 54f, r.width, 46f), "Travel there", primary: true, enabled: can)) { Travel(zone, to); return; }
            }
            if (UiStyle.Button(new Rect(r.x, by, half, 40f), "Find me", size: UiStyle.Body)) organ.LookAtYou();
            if (UiStyle.Button(new Rect(r.x + half + 10f, by, half, 40f), "Whole body", size: UiStyle.Body)) Show(View.Body);
        }

        private GUIStyle smallWrap;

        private void DrawFigure(Rect fig, float scale)
        {
            figure ??= MakeFigure();
            blob ??= MakeEllipse(false);
            ring ??= MakeEllipse(true);
            GUI.DrawTexture(fig, figure, ScaleMode.StretchToFill);

            Event e = Event.current;
            BodyPart hover = null;
            foreach (BodyPart p in BodyAtlas.All)
            {
                BodyPartState st = StateOf(p);
                foreach (Rect shape in p.Shapes)
                {
                    Rect r = ShapeRect(fig, scale, shape);
                    DrawPart(r, p, st);
                    if (p.Id == selected) Tint(r, ring, Coral, 1.18f);
                }
                // On a gamepad, the d-pad moves round the parts and whichever is in focus is shown.
                int nav = UiNav.Register(ShapeRect(fig, scale, p.Shapes[0]));
                if (UiNav.IsFocused(nav) && e.type == EventType.Repaint) selected = p.Id;
                // Right goes over to the part's buttons, which are drawn after the parts.
                if (UiNav.Side(nav) > 0 && UiNav.Count > BodyAtlas.All.Count) UiNav.MoveTo(BodyAtlas.All.Count);
                if (Hit(p, fig, scale, e.mousePosition)) hover = p;
            }

            // "You are here", beside the part you're in.
            BodyPart here = BodyAtlas.ForZone(GameSession.Current?.ZoneName);
            if (here != null)
            {
                // A hand-lettered callout, out beside the figure so it covers nothing (the anatomy chart's labels).
                Rect r = ShapeRect(fig, scale, here.Shapes[here.Shapes.Length - 1]);
                UiStyle.Callout(r.center, new Vector2(fig.xMax + 16f, r.center.y - 14f), "You are here", Coral, UiStyle.Large + 2);
            }
            if (hover != null)
            {
                GUIContent name = new($"<b>{hover.Name}</b>");
                var tip = new Rect(e.mousePosition.x + 14f, e.mousePosition.y - 12f, tipStyle.CalcSize(name).x + 20f, 26f);
                UiStyle.PlateAt(tip);
                UiStyle.Print(tip, name, tipStyle);
            }

            if (e.type == EventType.MouseDown && e.button == 0)
            {
                // Top-most first: the list is drawn back to front.
                for (int i = BodyAtlas.All.Count - 1; i >= 0; i--)
                {
                    if (!Hit(BodyAtlas.All[i], fig, scale, e.mousePosition)) continue;
                    selected = BodyAtlas.All[i].Id;
                    e.Use();
                    break;
                }
            }
        }

        private void DrawPart(Rect r, BodyPart p, BodyPartState st)
        {
            switch (st)
            {
                case BodyPartState.Later:
                    Tint(r, blob, new Color(LockedFill.r, LockedFill.g, LockedFill.b, 0.25f), 1f);
                    Tint(r, ring, new Color(Ink.r, Ink.g, Ink.b, 0.25f), 1f);
                    break;
                case BodyPartState.Locked:
                    Tint(r, blob, LockedFill, 1f);
                    Tint(r, ring, FadedInk, 1f);
                    break;
                case BodyPartState.Taken:
                    Tint(r, blob, Mint, 1f);
                    Tint(r, ring, Ink, 1f);
                    break;
                case BodyPartState.Infecting:
                {
                    // Fills up from the bottom as its cells fall.
                    Tint(r, blob, OpenFill, 1f);
                    int total = Mathf.Max(1, Total(p));
                    float share = Mathf.Clamp01(Taken(p) / (float)total);
                    float fillH = r.height * share;
                    GUI.BeginGroup(new Rect(r.x, r.yMax - fillH, r.width, fillH));
                    Tint(new Rect(0f, fillH - r.height, r.width, r.height), blob, Mint, 1f);
                    GUI.EndGroup();
                    Tint(r, ring, Ink, 1f);
                    break;
                }
                default:
                    Tint(r, blob, p.Kind == BodyPartKind.Hub ? HubFill : OpenFill, 1f);
                    Tint(r, ring, Ink, 1f);
                    break;
            }
        }

        private void DrawDetails(Rect r)
        {
            BodyPart p = BodyAtlas.Find(selected);
            if (p == null) return;
            BodyPartState st = StateOf(p);
            float y = r.y;
            UiStyle.Print(new Rect(r.x, y, r.width, 32f), p.Name, title);
            y += 36f;
            string status = BodyAtlas.StatusLine(p, st, Finished, Progression.Experience.Exp);
            float sh = body.CalcHeight(new GUIContent($"<b>{status}</b>"), r.width);
            UiStyle.Print(new Rect(r.x, y, r.width, sh), $"<b>{status}</b>", body);
            y += sh + 6f;
            string progress = p.Built ? BodyAtlas.ProgressLine(Cells(p), Total(p), Colonies(p)) : null;
            if (progress != null)
            {
                UiStyle.Print(new Rect(r.x, y, r.width, 22f), progress, body);
                var bar = new Rect(r.x, y + 26f, Mathf.Min(260f, r.width), 8f);
                UiStyle.Bar(bar, Taken(p) / (float)Mathf.Max(1, Total(p)), Mint, Line);
                y += 44f;
            }
            y += 8f;
            float bh = body.CalcHeight(new GUIContent(p.Blurb), r.width);
            UiStyle.Print(new Rect(r.x, y, r.width, bh), p.Blurb, body);
            y = DrawStatues(p, new Rect(r.x, y + bh + 14f, r.width, r.yMax - 34f - y - bh)) - bh;
            // Loud or quiet (31.3), above the key, if the window leaves room for it.
            var leaning = new Rect(r.x, r.yMax - 106f, Mathf.Min(320f, r.width), 72f);
            if (y + bh + 10f <= leaning.y) DrawStyle(leaning);

            // The key, at the bottom of the column.
            float ky = r.yMax - 22f, kx = r.x;
            foreach ((string name, Color fill) in new[]
                     { ("Taken", Mint), ("Open", OpenFill), ("Locked", LockedFill), ("Later", new Color(LockedFill.r, LockedFill.g, LockedFill.b, 0.3f)) })
            {
                var sw = new Rect(kx, ky + 3f, 14f, 14f);
                Tint(sw, blob, fill, 1f);
                Tint(sw, ring, Ink, 1f);
                UiStyle.Print(new Rect(sw.xMax + 6f, ky, 70f, 20f), name, label);
                kx += 90f;
            }
        }

        /// <summary>The statues you've woken in the part picked: press one to go there. Returns where they end.</summary>
        private float DrawStatues(BodyPart p, Rect r)
        {
            float y = r.y;
            GameSession session = GameSession.Current;
            var awake = p.Built && session != null ? session.StatuesAwake(p.Zone) : null;
            bool here = organ != null && session != null && p.Zone == session.ZoneName;
            if (awake != null && awake.Count > 0)
            {
                bool can = session.CanTravel(out string why);
                UiStyle.Print(new Rect(r.x, y, r.width, 22f), can ? "<b>Travel to a statue</b>" : $"<b>{why}</b>", body);
                y += 28f;
                float bw = (Mathf.Min(r.width, 400f) - 10f) * 0.5f;
                for (int i = 0; i < awake.Count; i++)
                {
                    var b = new Rect(r.x + (i % 2) * (bw + 10f), y + i / 2 * 44f, bw, 36f);
                    if (UiStyle.Button(b, Explored.NameOf(p.Zone, awake[i]), size: UiStyle.Body, enabled: can)) { Travel(p.Zone, awake[i]); return y; }
                    BackToFigure(p);
                }
                y += (awake.Count + 1) / 2 * 44f;
            }
            if (here)
            {
                if (UiStyle.Button(new Rect(r.x, y, 190f, 36f), $"See the {p.Name.ToLowerInvariant()} in 3D", size: UiStyle.Body)) Show(View.Organ);
                BackToFigure(p);
                y += 44f;
            }
            return y;
        }

        private static void BackToFigure(BodyPart p)
        {
            if (UiNav.Side(UiNav.LastIndex) >= 0) return;
            for (int i = 0; i < BodyAtlas.All.Count; i++) if (BodyAtlas.All[i] == p) UiNav.MoveTo(i);
        }

        /// <summary>How you've played, from quiet to loud, with a mark where you are now. It decides the ending.</summary>
        private void DrawStyle(Rect r)
        {
            UiStyle.Print(new Rect(r.x, r.y, r.width, 22f), $"<b>How you play</b>   {style.Line}", body);
            var bar = new Rect(r.x, r.y + 33f, r.width, 6f);
            UiStyle.Bar(bar, 0f, Coral, Line);
            Fill(new Rect(bar.center.x - 1f, bar.y - 4f, 2f, bar.height + 8f), FadedInk);
            if (!style.TooEarly) Tint(new Rect(bar.x + bar.width * style.Lean - 7f, bar.center.y - 7f, 14f, 14f), blob, Coral, 1f);
            UiStyle.Print(new Rect(r.x, bar.yMax + 7f, 80f, 20f), "Quiet", label);
            UiStyle.Print(new Rect(r.xMax - 80f, bar.yMax + 7f, 80f, 20f), "Loud", smallRight);
        }

        /// <summary>The day, and how hard the body is fighting: a step for every organ you've taken (32.1), or for the days if they're ahead.</summary>
        private void DrawClock(Rect r)
        {
            Fill(new Rect(r.x, r.y, r.width, 1f), Line);
            BodyClock clock = BodyClock.Current;
            if (clock == null) return;
            int organs = 0;
            foreach (BodyPart p in BodyAtlas.All) if (p.Kind == BodyPartKind.Organ) organs++;
            int today = Mathf.FloorToInt(clock.Day);
            string next = "   " + NextLine(clock);
            UiStyle.Print(new Rect(r.x, r.y + 8f, r.width, 38f), $"<b>Day {today}, {HostDay.Name(clock.Part)}</b>   {StageLine(clock.Stage)}{next}", body);

            var bar = new Rect(r.x, r.y + 46f, r.width, 6f);
            float X(float steps) => bar.x + bar.width * Mathf.Clamp01(steps / organs);
            UiStyle.Bar(bar, (X(clock.Steps) - bar.x) / bar.width, Coral, Line);
            for (BodyStage stage = BodyStage.Fever; stage <= BodyStage.TCells; stage++)
            {
                int step = clock.StepOf(stage);
                float x = X(step);
                bool arrived = clock.Stage >= stage;
                Fill(new Rect(x - 1f, bar.y - 6f, 2f, bar.height + 12f), arrived ? Coral : Ink);
                UiStyle.Print(new Rect(x - 70f, bar.y + 12f, 140f, 20f), $"{StageName(stage)}, {Organs(step)}", arrived ? small : label);
            }
            var now = new Rect(X(clock.Steps) - 5f, bar.y - 4f, 10f, 14f);
            Tint(now, blob, Coral, 1f);
        }

        private static string Organs(int n) => n == 1 ? "1 organ" : $"{n} organs";

        /// <summary>What the body does next, and what brings it.</summary>
        public static string NextLine(BodyClock clock) =>
            clock.IsLastStage ? "Every defence is out."
            : clock.OrgansToNext == 0 ? $"Next: {StageName(clock.Stage + 1)}, any moment."
            : $"Next: {StageName(clock.Stage + 1)} when you take {(clock.OrgansToNext == 1 ? "1 more organ" : $"{clock.OrgansToNext} more")}, or on day {Mathf.CeilToInt(clock.LatestDay(clock.Stage + 1))}.";

        private static string StageName(BodyStage s) => s switch
        {
            BodyStage.Fever => "Fever",
            BodyStage.Antibodies => "Antibodies",
            BodyStage.TCells => "T cells",
            _ => "Calm",
        };

        private static string StageLine(BodyStage s) => s switch
        {
            BodyStage.Innate => "The body hasn't noticed much yet.",
            BodyStage.Fever => "The host has a fever.",
            BodyStage.Antibodies => "Antibodies are hunting your spike.",
            _ => "T cells are checking every cell.",
        };

        // ---- Geometry ----

        private static Rect ShapeRect(Rect fig, float scale, Rect shape) =>
            new(fig.x + (shape.x - shape.width) * scale, fig.y + (shape.y - shape.height) * scale, shape.width * 2f * scale, shape.height * 2f * scale);

        private static bool Hit(BodyPart p, Rect fig, float scale, Vector2 mouse)
        {
            // A little bigger than drawn, so small parts are easy to click.
            foreach (Rect s in p.Shapes)
            {
                float rx = Mathf.Max(s.width, 6f) * scale, ry = Mathf.Max(s.height, 6f) * scale;
                float dx = (mouse.x - (fig.x + s.x * scale)) / rx, dy = (mouse.y - (fig.y + s.y * scale)) / ry;
                if (dx * dx + dy * dy <= 1f) return true;
            }
            return false;
        }

        // The figure as capsules (head, neck, chest, hips, arms, hands, legs, feet) and its vessels, in figure units.
        private static readonly (Vector2 a, Vector2 b, float r)[] BodyCapsules =
        {
            (new(100f, 48f), new(100f, 48f), 34f),
            (new(100f, 78f), new(100f, 104f), 13f),
            (new(100f, 132f), new(100f, 196f), 50f),
            (new(100f, 214f), new(100f, 250f), 41f),
            (new(56f, 116f), new(32f, 214f), 12f), (new(32f, 214f), new(25f, 288f), 9.5f), (new(24f, 300f), new(24f, 300f), 12f),
            (new(144f, 116f), new(168f, 214f), 12f), (new(168f, 214f), new(175f, 288f), 9.5f), (new(176f, 300f), new(176f, 300f), 12f),
            (new(80f, 250f), new(73f, 340f), 19f), (new(73f, 340f), new(70f, 398f), 13f), (new(68f, 405f), new(52f, 409f), 9f),
            (new(120f, 250f), new(127f, 340f), 19f), (new(127f, 340f), new(130f, 398f), 13f), (new(132f, 405f), new(148f, 409f), 9f),
        };

        private static readonly (Vector2 a, Vector2 b)[] Vessels =
        {
            (new(100f, 84f), new(100f, 250f)),
            (new(100f, 118f), new(56f, 124f)), (new(56f, 124f), new(32f, 214f)), (new(32f, 214f), new(25f, 290f)),
            (new(100f, 118f), new(144f, 124f)), (new(144f, 124f), new(168f, 214f)), (new(168f, 214f), new(175f, 290f)),
            (new(100f, 250f), new(80f, 262f)), (new(80f, 262f), new(73f, 340f)), (new(73f, 340f), new(70f, 398f)),
            (new(100f, 250f), new(120f, 262f)), (new(120f, 262f), new(127f, 340f)), (new(127f, 340f), new(130f, 398f)),
        };

        private static float Segment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = ab.sqrMagnitude < 1e-4f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - (a + ab * t)).magnitude;
        }

        /// <summary>The person: a soft silhouette with an ink outline and faint vessels, drawn once into a texture.</summary>
        private static Texture2D MakeFigure()
        {
            const int k = 2;
            int tw = (int)BodyAtlas.FigureWidth * k, th = (int)BodyAtlas.FigureHeight * k;
            var tex = new Texture2D(tw, th, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[tw * th];
            for (int y = 0; y < th; y++)
            for (int x = 0; x < tw; x++)
            {
                // Texture rows run bottom-up; figure units run top-down.
                var p = new Vector2((x + 0.5f) / k, BodyAtlas.FigureHeight - (y + 0.5f) / k);
                float d = float.MaxValue;
                foreach ((Vector2 a, Vector2 b, float r) c in BodyCapsules) d = Mathf.Min(d, Segment(p, c.a, c.b) - c.r);
                Color col = new(Skin.r, Skin.g, Skin.b, 0f);
                if (d < 1f)
                {
                    col = Skin;
                    float v = float.MaxValue;
                    foreach ((Vector2 a, Vector2 b) s in Vessels) v = Mathf.Min(v, Segment(p, s.a, s.b));
                    if (v < 1.4f) col = Color.Lerp(col, new Color(Vessel.r, Vessel.g, Vessel.b), Vessel.a * Mathf.Clamp01(1.4f - v));
                    // The outline: ink in the last two units, softened at the very edge.
                    float edge = Mathf.Clamp01((d + 2.2f) / 1.2f);
                    col = Color.Lerp(col, Ink, edge);
                    col.a = Mathf.Clamp01(1f - d);
                }
                px[y * tw + x] = col;
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        /// <summary>A white ellipse (or its outline) with a soft edge, to tint.</summary>
        private static Texture2D MakeEllipse(bool outline)
        {
            const int n = 96;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float d = (Mathf.Sqrt(dx * dx + dy * dy) - 1f) * n * 0.5f; // pixels from the edge, negative inside
                float a = outline ? Mathf.Clamp01(1f - Mathf.Abs(d + 3f) / 2.5f) : Mathf.Clamp01(-d);
                px[y * n + x] = new Color(1f, 1f, 1f, a);
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        private static void Tint(Rect r, Texture tex, Color c, float grow)
        {
            if (grow != 1f)
            {
                Vector2 centre = r.center;
                r.size *= grow;
                r.center = centre;
            }
            UiStyle.Tinted(r, tex, c);
        }

        private void MakeStyles()
        {
            if (head != null) return;
            head = UiStyle.Headline(UiStyle.Title, Ink);
            title = UiStyle.Headline(UiStyle.Heading, Ink);
            body = UiStyle.Label(UiStyle.Body, Ink, wrap: true);
            small = UiStyle.Label(UiStyle.Small, FadedInk);
            smallRight = UiStyle.Label(UiStyle.Small, Ink, TextAnchor.UpperRight);
            label = UiStyle.Label(UiStyle.Small, Ink);
            tipStyle = UiStyle.Label(UiStyle.Small, UiStyle.PlateText, TextAnchor.MiddleCenter);
        }

        private static void Fill(Rect r, Color c) => UiStyle.Fill(r, c);
    }
}
