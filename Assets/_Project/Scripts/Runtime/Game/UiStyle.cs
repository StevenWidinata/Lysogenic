using UnityEngine;
using UnityEngine.InputSystem;

namespace Lysogenic.Game
{
    /// <summary>
    /// The UI style sheet in code (Phase 19.5, docs/art/ui-style.html; the menus since 2027-01-01). Every screen and HUD
    /// piece draws through this, so the game has one look. What runs while you play is rounded plum plates with paper-white
    /// text; anything that stops time is a 16-bit menu (UiPixel.cs): pixel frames and lettering, and a colour for every
    /// section. Mint means you and going on, gold exp, jackpots and a ready ultimate, coral danger. Type in play:
    /// Grandstander (chunky, for numbers) and Atkinson Hyperlegible (for reading, in the menus too), Gochi Hand (the
    /// hand-lettered callouts with a leader line and a dot, like labels on an anatomy chart; only there).
    /// Call <see cref="Begin"/> at the top of OnGUI.
    /// </summary>
    public static partial class UiStyle
    {
        // ---- Colours (GDD 8: plum ink #24122E, mint #3FE0B5, gold #FFD23F, coral #FF6B5B)

        public static readonly Color Ink = Hex(0x24122E);
        /// <summary>Quieter ink for notes. Solid: a see-through ink blends in linear light and came out far too pale to read.</summary>
        public static readonly Color InkSoft = Hex(0x5F5266);
        public static readonly Color InkLine = new(Ink.r, Ink.g, Ink.b, 0.14f);
        /// <summary>Lab paper: a cool white, so it stands off the pink and red of the body behind it.</summary>
        public static readonly Color Paper = Hex(0xF7F8FB);
        public static readonly Color PaperHover = Hex(0xE8EEF7);
        public static readonly Color Rule = new(0.55f, 0.69f, 0.88f, 0.32f);
        public static readonly Color RuleStrong = new(0.55f, 0.69f, 0.88f, 0.55f);
        public static readonly Color Plate = new(Ink.r, Ink.g, Ink.b, 0.86f);
        public static readonly Color PlateText = Paper;
        public static readonly Color PlateTextSoft = new(Paper.r, Paper.g, Paper.b, 0.68f);
        public static readonly Color PlateTrack = new(Paper.r, Paper.g, Paper.b, 0.16f);
        public static readonly Color Mint = Hex(0x3FE0B5);
        public static readonly Color MintDark = Hex(0x1FAE8A);
        public static readonly Color MintLight = Hex(0x9FF3D9);
        public static readonly Color Gold = Hex(0xFFD23F);
        public static readonly Color Coral = Hex(0xFF6B5B);
        public static readonly Color Amber = Hex(0xFFA94D);
        public static readonly Color Veil = new(Ink.r * 0.5f, Ink.g * 0.5f, Ink.b * 0.5f, 0.6f);

        // ---- Sizes (px): the type scale and the radii

        public const int Tiny = 11, Small = 13, Body = 15, Large = 18, Heading = 24, Title = 30, Hero = 64;
        public const float PlateRadius = 10f, SheetRadius = 18f, ControlRadius = 10f, InkWidth = 3f, RuleStep = 20f;

        // ---- Fonts (Resources/Fonts, SIL Open Font License)

        private static Font display, text, textBold, hand;
        public static Font Display => display != null ? display : display = Load("Fonts/Grandstander-ExtraBold");
        public static Font Text => text != null ? text : text = Load("Fonts/AtkinsonHyperlegible-Regular");
        public static Font TextBold => textBold != null ? textBold : textBold = Load("Fonts/AtkinsonHyperlegible-Bold");
        public static Font Hand => hand != null ? hand : hand = Load("Fonts/GochiHand-Regular");

        private static Font Load(string path)
        {
            var f = Resources.Load<Font>(path);
            if (f == null) Debug.LogWarning($"[Lysogenic] UI font missing: {path}");
            return f;
        }

        private static GUISkin skin;
        private static GUIStyle clickArea;

        /// <summary>Use the game's skin for the rest of this OnGUI: every label is set in the reading face.</summary>
        public static void Begin()
        {
            if (skin == null)
            {
                skin = Object.Instantiate(GUI.skin);
                skin.hideFlags = HideFlags.DontSave;
                skin.font = Text;
                skin.label.font = Text;
                skin.button.font = Display;
                // A thin ink scrollbar on paper, not the default grey one.
                skin.verticalScrollbar = new GUIStyle(skin.verticalScrollbar)
                    { fixedWidth = 6f, border = new RectOffset(0, 0, 0, 0), margin = new RectOffset(6, 0, 0, 0) };
                skin.verticalScrollbar.normal.background = Solid(InkLine);
                skin.verticalScrollbarThumb = new GUIStyle(skin.verticalScrollbarThumb) { fixedWidth = 6f, border = new RectOffset(0, 0, 0, 0) };
                skin.verticalScrollbarThumb.normal.background = Solid(new Color(Ink.r, Ink.g, Ink.b, 0.4f));
            }
            GUI.skin = skin;
        }

        // ---- Text styles

        /// <summary>A label whose <c>{Action}</c> tokens are filled with the controls bound to them now (<see cref="Lysogenic.Core.Prompts"/>).</summary>
        public static void Print(Rect r, string text, GUIStyle style) => GUI.Label(r, Lysogenic.Core.Prompts.Fill(text), style);

        public static void Print(Rect r, GUIContent content, GUIStyle style) => GUI.Label(r, content, style);

        public static void Print(Rect r, string text) => GUI.Label(r, Lysogenic.Core.Prompts.Fill(text));

        /// <summary>Reading text: Atkinson Hyperlegible.</summary>
        public static GUIStyle Label(int size, Color colour, TextAnchor align = TextAnchor.UpperLeft, bool wrap = false, bool bold = false)
        {
            var s = new GUIStyle(GUIStyle.none)
            {
                font = bold ? TextBold : Text, fontSize = size, alignment = align, wordWrap = wrap, richText = true,
                clipping = TextClipping.Clip,
            };
            s.normal.textColor = colour;
            return s;
        }

        /// <summary>Titles, numbers and buttons: Grandstander ExtraBold.</summary>
        public static GUIStyle Headline(int size, Color colour, TextAnchor align = TextAnchor.UpperLeft)
        {
            GUIStyle s = Label(size, colour, align);
            s.font = Display;
            return s;
        }

        /// <summary>Hand lettering, for callouts only.</summary>
        public static GUIStyle Lettering(int size, Color colour, TextAnchor align = TextAnchor.MiddleLeft)
        {
            GUIStyle s = Label(size, colour, align);
            s.font = Hand;
            return s;
        }

        /// <summary>Headline lettering in <paramref name="fill"/> with a thick ink outline round it, like the characters.</summary>
        public static void InkedHeadline(Rect r, string label, int size, Color fill, TextAnchor align = TextAnchor.MiddleCenter)
        {
            GUIStyle s = Headline(size, Ink, align);
            float o = Mathf.Max(2f, size * 0.06f);
            for (int i = 0; i < 16; i++)
            {
                float a = i / 16f * Mathf.PI * 2f;
                GUI.Label(new Rect(r.x + Mathf.Cos(a) * o, r.y + Mathf.Sin(a) * o, r.width, r.height), label, s);
            }
            // A drop of ink under it, so it sits on the world like a sticker.
            GUI.Label(new Rect(r.x, r.y + o * 1.6f, r.width, r.height), label, s);
            s.normal.textColor = fill;
            GUI.Label(r, label, s);
        }

        // ---- Surfaces

        /// <summary>Darkens the game behind a sheet.</summary>
        public static void DimScreen(float alpha = 1f)
        {
            Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(Veil.r, Veil.g, Veil.b, Veil.a * alpha));
        }

        /// <summary>A plum HUD plate.</summary>
        public static void PlateAt(Rect r, float alpha = 1f) =>
            Rounded(r, new Color(Plate.r, Plate.g, Plate.b, Plate.a * alpha), PlateRadius);

        /// <summary>A plate with a coloured tab down its left edge (a toast or a prompt): the tab says what kind it is.</summary>
        public static void Toast(Rect r, Color accent)
        {
            PlateAt(r);
            Rounded(new Rect(r.x + 6f, r.y + 6f, 4f, r.height - 12f), accent, 2f);
        }

        /// <summary>A rounded meter: a faint track and a coloured fill.</summary>
        public static void Bar(Rect r, float value, Color fill, Color? track = null)
        {
            float radius = r.height * 0.5f;
            Rounded(r, track ?? PlateTrack, radius);
            float v = Mathf.Clamp01(value);
            if (v <= 0f) return;
            Rounded(new Rect(r.x, r.y, Mathf.Max(r.height, r.width * v), r.height), fill, radius);
        }

        private static string hovered;
        private static int drawnFrame = -10;

        /// <summary>
        /// A slider for a 0..1 setting: its name on the left, a green meter with a white knob, and the
        /// value as a percentage. Drag or click anywhere on the track. Returns the new value.
        /// </summary>
        public static float Slider(Rect r, string label, float value, string shown = null)
        {
            int id = GUIUtility.GetControlID(label.GetHashCode(), FocusType.Passive, r);
            float labelW = r.width * 0.36f, numW = 48f;
            var track = new Rect(r.x + labelW, r.y + r.height * 0.5f - 5f, r.width - labelW - numW - 12f, 10f);
            var hit = new Rect(track.x - 8f, r.y, track.width + 16f, r.height);
            Event e = Event.current;
            switch (e.GetTypeForControl(id))
            {
                case EventType.MouseDown when hit.Contains(e.mousePosition) && e.button == 0:
                    GUIUtility.hotControl = id;
                    value = Mathf.Clamp01((e.mousePosition.x - track.x) / track.width);
                    GUI.changed = true;
                    e.Use();
                    break;
                case EventType.MouseDrag when GUIUtility.hotControl == id:
                    value = Mathf.Clamp01((e.mousePosition.x - track.x) / track.width);
                    GUI.changed = true;
                    e.Use();
                    break;
                case EventType.MouseUp when GUIUtility.hotControl == id:
                    GUIUtility.hotControl = 0;
                    // Let go: a tick at the new loudness, so you hear where you left it.
                    Lysogenic.Audio.Sound.Play(Lysogenic.Audio.Sfx.UiMove, 0.6f);
                    e.Use();
                    break;
            }
            GUI.Label(new Rect(r.x + 8f, r.y, labelW - 16f, r.height), label, Label(Body, Ink, TextAnchor.MiddleLeft));
            Meter(new Rect(track.x, track.y - 3f, track.width, 16f), value, Go);
            Box(new Rect(track.x + (track.width - 18f) * value, track.y - 9f, 18f, 28f), White, White, Bone, 2);
            Write(new Rect(r.xMax - numW - 8f, r.y, numW + 8f, r.height), shown ?? $"{Mathf.RoundToInt(value * 100f)}%", Body, Ink, TextAnchor.MiddleRight);
            int nav = UiNav.Register(r);
            int side = UiNav.Side(nav);
            if (side != 0)
            {
                value = Mathf.Clamp01(Mathf.Round((value + side * 0.05f) * 20f) / 20f);
                GUI.changed = true;
                Lysogenic.Audio.Sound.Play(Lysogenic.Audio.Sfx.UiMove, 0.6f);
            }
            return value;
        }

        /// <summary>
        /// A pixel button: white, green for the main action, or <paramref name="tint"/> when its colour means something. It
        /// lightens under the pointer, the spike points at it, and it sinks when pressed. Its lettering takes the biggest
        /// size that fits; <paramref name="icon"/> is a picture before it. Returns true when clicked.
        /// </summary>
        public static bool Button(Rect r, string label, bool primary = false, int size = Large, bool enabled = true, bool focusable = true,
            Color? tint = null, string icon = null)
        {
            r = Snap(r);
            bool hover = enabled && r.Contains(Event.current.mousePosition);
            bool down = hover && Mouse.current != null && Mouse.current.leftButton.isPressed;
            int u = U;
            Color fill = !enabled ? Hex(0xDAD5E6) : tint ?? (primary ? Go : White);
            if (hover) fill = Color.Lerp(fill, tint == null && !primary ? Hex(0xFFE58A) : Color.white, 0.4f);
            Rect face = down ? new Rect(r.x, r.y + 2 * u, r.width, r.height - 2 * u) : r;
            Color shade = !enabled ? Hex(0xBDB6CE) : fill == White ? Bone : Color.Lerp(fill, Hex(0x3A1A5E), 0.35f);
            Box(face, fill, enabled ? Color.Lerp(fill, Color.white, 0.6f) : fill, shade, down ? 1 : 2, enabled ? Ink : Hex(0x8E86A6));
            if (!string.IsNullOrEmpty(label))
            {
                Color text = enabled ? Ink : InkSoft;
                var room = new Rect(face.x + 10f, face.y, face.width - 20f, face.height - (down ? u : 2 * u));
                // No room for the words beside the picture: the words matter more.
                if (icon != null && Kept(Body, text, TextAnchor.MiddleLeft).CalcSize(new GUIContent(label)).x > room.width - (r.height >= 40f ? 40f : 24f)) icon = null;
                if (icon == null) Write(room, label, Mathf.Max(size, r.height >= 40f ? Large : Small), text, TextAnchor.MiddleCenter);
                else
                {
                    // The picture and the words together in the middle.
                    float pic = r.height >= 40f ? 32f : 16f, gap = 8f;
                    GUIStyle s = Kept(Large, text, TextAnchor.MiddleLeft);
                    if (s.CalcSize(new GUIContent(label)).x > room.width - pic - gap) s = Kept(Body, text, TextAnchor.MiddleLeft);
                    float w = Mathf.Min(s.CalcSize(new GUIContent(label)).x, room.width - pic - gap), x = room.center.x - (w + pic + gap) * 0.5f;
                    Picture(icon, new Vector2(x + pic * 0.5f, room.center.y), pic > 20f ? 2 : 1, enabled ? 1f : 0.5f);
                    GUI.Label(Snap(new Rect(x + pic + gap, room.y, w + 4f, room.height)), label, s);
                }
            }
            if (hover && !UiNav.Active) Pointer(r);
            if (clickArea == null) clickArea = new GUIStyle(GUIStyle.none);
            bool was = GUI.enabled;
            GUI.enabled = was && enabled;
            bool clicked = GUI.Button(r, GUIContent.none, clickArea);
            GUI.enabled = was;
            // A pencil tick as the pointer comes onto a button, a stamp when it's pressed.
            // (Not on the frame a menu appears under a resting pointer.)
            if (Event.current.type == EventType.Repaint)
            {
                if (hover && hovered != label)
                {
                    if (drawnFrame >= Time.frameCount - 1) Lysogenic.Audio.Sound.Play(Lysogenic.Audio.Sfx.UiMove, 0.25f);
                    hovered = label;
                }
                drawnFrame = Time.frameCount;
            }
            // A gamepad or the arrow keys: the focus ring, and A or Enter presses it.
            int nav = focusable ? UiNav.Register(r) : -1;
            if (enabled && focusable && UiNav.Pressed(nav)) clicked = true;
            if (clicked) Lysogenic.Audio.Sound.Play(Lysogenic.Audio.Sfx.UiConfirm, 0.5f);
            return clicked;
        }

        /// <summary>
        /// An on/off setting: its name on the left and a small switch on the right (green and pushed right when on,
        /// with "On"/"Off" written beside it, so it never relies on colour). Click anywhere on the row. Returns the new value.
        /// </summary>
        public static bool Toggle(Rect r, string label, bool value)
        {
            bool hover = r.Contains(Event.current.mousePosition);
            if (hover) Fill(Snap(r), new Color(1f, 1f, 1f, 0.6f));
            GUI.Label(new Rect(r.x + 8f, r.y, r.width - 120f, r.height), label, Label(Body, Ink, TextAnchor.MiddleLeft, wrap: true));
            var track = new Rect(r.xMax - 64f, r.y + r.height * 0.5f - 12f, 52f, 24f);
            Well(track, value ? Go : Hex(0x8E86A6), Ink);
            Box(new Rect(value ? track.xMax - 26f : track.x, track.y - 1f, 26f, 26f), White, White, Bone, 2);
            Write(new Rect(track.x - 52f, r.y, 44f, r.height), value ? "On" : "Off", Body, value ? Ink : InkSoft, TextAnchor.MiddleRight);
            if (clickArea == null) clickArea = new GUIStyle(GUIStyle.none);
            int nav = UiNav.Register(r);
            if (GUI.Button(r, GUIContent.none, clickArea) || UiNav.Pressed(nav) || UiNav.Side(nav) != 0)
            {
                Lysogenic.Audio.Sound.Play(Lysogenic.Audio.Sfx.UiConfirm, 0.4f);
                return !value;
            }
            return value;
        }

        /// <summary>
        /// One of a few choices: its name on the left and the choices as a row of buttons, the chosen one green
        /// and pushed in. Returns the chosen index.
        /// </summary>
        public static int Choice(Rect r, string label, string[] options, int index)
        {
            float labelW = r.width * 0.36f;
            GUI.Label(new Rect(r.x + 8f, r.y, labelW - 8f, r.height), label, Label(Body, Ink, TextAnchor.MiddleLeft, wrap: true));
            float x = r.x + labelW, w = (r.width - labelW) / options.Length;
            if (clickArea == null) clickArea = new GUIStyle(GUIStyle.none);
            for (int i = 0; i < options.Length; i++)
            {
                var b = new Rect(x + i * w, r.y + 3f, w - 4f, r.height - 6f);
                bool on = i == index, hover = b.Contains(Event.current.mousePosition);
                if (on) Box(b, Go, 1); else Box(b, hover ? Hex(0xFFF3C4) : White, White, Bone, 2);
                Write(new Rect(b.x + 6f, b.y, b.width - 12f, b.height - U), options[i], Body, Ink, TextAnchor.MiddleCenter);
                if (!on && GUI.Button(b, GUIContent.none, clickArea))
                {
                    Lysogenic.Audio.Sound.Play(Lysogenic.Audio.Sfx.UiConfirm, 0.4f);
                    index = i;
                }
            }
            // On a gamepad the row is one stop: left and right pick, A steps round them.
            int nav = UiNav.Register(new Rect(x, r.y, r.width - labelW, r.height));
            int side = UiNav.Side(nav);
            bool press = UiNav.Pressed(nav);
            if (side != 0 || press)
            {
                int next = press ? (index + 1) % options.Length : Mathf.Clamp(index + side, 0, options.Length - 1);
                if (next != index) Lysogenic.Audio.Sound.Play(Lysogenic.Audio.Sfx.UiConfirm, 0.4f);
                index = next;
            }
            return index;
        }

        /// <summary>
        /// A label joined to what it names by a leader line ending in a dot, like an
        /// anatomy chart's. <paramref name="dot"/> is the point named, <paramref name="at"/> where the label starts.
        /// </summary>
        public static void Callout(Vector2 dot, Vector2 at, string label, Color ink, int size = Large, bool pixel = false)
        {
            Rounded(new Rect(dot.x - 3.5f, dot.y - 3.5f, 7f, 7f), ink, 3.5f);
            Line(dot, at, ink, 1.5f);
            TextAnchor side = at.x >= dot.x ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
            GUIStyle s = pixel ? Kept(size, ink, side) : Lettering(size, ink, side);
            float w = s.CalcSize(new GUIContent(label)).x + 4f;
            Rect r = at.x >= dot.x ? new Rect(at.x + 4f, at.y - size, w, size * 2f) : new Rect(at.x - 4f - w, at.y - size, w, size * 2f);
            GUI.Label(r, label, s);
        }

        // ---- Primitives

        public static void Fill(Rect r, Color c)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color was = GUI.color;
            GUI.color = Gpu(c);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = was;
        }

        /// <summary>A texture tinted with <paramref name="c"/> (the colour converted like every other fill).</summary>
        public static void Tinted(Rect r, Texture tex, Color c)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color was = GUI.color;
            GUI.color = Gpu(c);
            GUI.DrawTexture(r, tex, ScaleMode.StretchToFill);
            GUI.color = was;
        }

        /// <summary>
        /// The project renders in linear colour space, where IMGUI uses DrawTexture's tint as it is: a style-sheet
        /// (sRGB) colour has to be made linear first or it comes out much lighter (mint turns pale, plum ink mauve).
        /// Text colours don't need it. Alpha is kept.
        /// </summary>
        public static Color Gpu(Color c) => QualitySettings.activeColorSpace == ColorSpace.Linear ? c.linear : c;

        public static void Rounded(Rect r, Color c, float radius)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color was = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, Gpu(c), 0f, radius);
            GUI.color = was;
        }

        public static void Outline(Rect r, Color c, float width, float radius)
        {
            if (Event.current.type != EventType.Repaint) return;
            // Straight edges need whole pixels: half of one shows up only beside the corner, as a tick. Rings can have it.
            if (radius < Mathf.Min(r.width, r.height) * 0.5f - 0.5f) width = Mathf.Max(1f, Mathf.Floor(width));
            Color was = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, Gpu(c), width, radius);
            GUI.color = was;
        }

        public static void Line(Vector2 a, Vector2 b, Color c, float width)
        {
            if (Event.current.type != EventType.Repaint) return;
            Vector2 d = b - a;
            float len = d.magnitude;
            if (len < 0.5f) return;
            Matrix4x4 was = GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, a);
            Fill(new Rect(a.x, a.y - width * 0.5f, len, width), c);
            GUI.matrix = was;
        }

        public static Texture2D Solid(Color c)
        {
            var t = new Texture2D(1, 1) { hideFlags = HideFlags.DontSave };
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        public static string HexOf(Color c) => ColorUtility.ToHtmlStringRGBA(c);

        public static Color Hex(int rgb) =>
            new(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
    }
}
