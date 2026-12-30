using Lysogenic.Core;
using Lysogenic.Immune;
using Lysogenic.Audio;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lysogenic.Game
{
    /// <summary>
    /// The whole-body map (M), styled as an anatomy chart. The person is drawn in code, with each part of the body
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
        public bool EverOpened { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        private void Awake()
        {
            pause = InputSystem.actions.FindAction("Player/Pause", true);
            toggle = InputSystem.actions.FindAction("Player/Map", true);
            playerMap = pause.actionMap;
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
            float w = Mathf.Min(960f, Screen.width - 30f), h = Mathf.Min(620f, Screen.height - 30f);
            var panel = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
            UiStyle.Sheet(panel);
            UiStyle.Print(new Rect(panel.x + 28f, panel.y + 18f, w - 56f, 36f), "The body", head);
            UiStyle.Print(new Rect(panel.x + 28f, panel.y + 24f, w - 56f, 26f), Prompts.Fill((Prompts.UsingGamepad && Prompts.Name("Map") == "(unbound)" ? "Pick a part.   {Back} to close" : "Pick a part.   {Map} or {Back} to close")), smallRight);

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
