using System.Collections.Generic;
using Lysogenic.Core;
using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>
    /// A part of the menus and its colour. The colour is on the button that opens it and all over its page, so you know
    /// where you are without reading (asked for by the owner, 2027-01-01).
    /// </summary>
    public sealed class Section
    {
        public readonly string Icon;
        public readonly Color Main, Dark, Light, Tint;

        private Section(string icon, int rgb)
        {
            Icon = icon;
            Main = UiStyle.Hex(rgb);
            // Shadows lean to plum and lights to white, like a hand-picked 16-bit palette, not just darker and paler.
            Dark = Color.Lerp(Main, UiStyle.Hex(0x3A1A5E), 0.42f);
            Light = Color.Lerp(Main, Color.white, 0.5f);
            Tint = Color.Lerp(Main, UiStyle.Hex(0xFFFDF8), 0.84f);
        }

        public static readonly Section Map = new("map", 0x3E8FF0), Germs = new("germs", 0x2FBF96), Notebook = new("notebook", 0xF08A3C),
            Mutations = new("mutations", 0x9B5DE5), Combos = new("combos", 0xEF4B5A), Accessories = new("accessories", 0xF06CB8),
            HowTo = new("howto", 0xF7C531), Settings = new("settings", 0x7C86A8), Feedback = new("feedback", 0x35BFD6);
    }

    /// <summary>
    /// The menus' 16-bit look: chunky pixel frames with a light and a dark edge, pixel lettering (Jersey, SIL Open Font
    /// License) and pictures drawn in Resources/Ui/pixel-art.txt. Everything sits on whole pixels. Sentences stay in the
    /// reading face. In every menu red is your attack, blue your skill, gold your ultimate; green goes on, amber takes care
    /// and red leaves. The bars in play keep their smooth plates (<see cref="PlateAt"/>), in the same colours.
    /// </summary>
    public static partial class UiStyle
    {
        public static readonly Color White = Hex(0xFFFDF8);
        /// <summary>The board the Esc menu's buttons sit on, and boxes people talk in.</summary>
        public static readonly Color Night = Hex(0x33225A), NightDark = Hex(0x231543), NightLight = Hex(0x6C56A8), NightText = Hex(0xCFC4F2);
        public static readonly Color AttackRed = Hex(0xF0485A), SkillBlue = Hex(0x4FA3FF), UltimateGold = Hex(0xFFD23F);
        public static readonly Color Go = Hex(0x3FD9A8), Careful = Hex(0xFFB648), Leave = Hex(0xFF7A7F);
        private static readonly Color Bone = Hex(0xC9C2DE);

        /// <summary>One menu pixel, in screen pixels.</summary>
        public static int U => Screen.height >= 1000 ? 3 : 2;

        // ---- Lettering

        private static Font small10, big15;
        private static readonly Dictionary<(int, Color, TextAnchor, bool), GUIStyle> pixelStyles = new();

        /// <summary>
        /// Pixel lettering near <paramref name="size"/>: only the sizes where a dot of the font is a whole number of pixels
        /// (small 19, normal 27, titles 37, the logo 93). A fresh style, so a caller may change it.
        /// </summary>
        public static GUIStyle Pixel(int size, Color colour, TextAnchor align = TextAnchor.UpperLeft, bool wrap = false)
        {
            GUIStyle s = Label(size, colour, align, wrap);
            if (small10 == null) small10 = Load("Fonts/Jersey10-Regular");
            if (big15 == null) big15 = Load("Fonts/Jersey15-Regular");
            bool normal = size > Body + 1 && size <= Heading + 2;
            s.font = normal ? big15 : small10;
            s.fontSize = normal ? 27 : size <= Body + 1 ? 19 : size <= 40 ? 37 : 93;
            return s;
        }

        private static GUIStyle Kept(int size, Color colour, TextAnchor align, bool wrap = false)
        {
            var key = (size, colour, align, wrap);
            if (!pixelStyles.TryGetValue(key, out GUIStyle s)) pixelStyles[key] = s = Pixel(size, colour, align, wrap);
            return s;
        }

        /// <summary>One line of pixel lettering, in the biggest size up to <paramref name="size"/> that fits.</summary>
        public static void Write(Rect r, string label, int size, Color colour, TextAnchor align = TextAnchor.MiddleLeft)
        {
            label = Prompts.Fill(label);
            GUIStyle s = Kept(size, colour, align);
            if (size > Heading + 2 && s.CalcSize(new GUIContent(label)).x > r.width) s = Kept(size = Heading, colour, align);
            if (size > Body + 1 && s.CalcSize(new GUIContent(label)).x > r.width) s = Kept(Body, colour, align);
            GUI.Label(Snap(r), label, s);
        }

        /// <summary>Small lettering over a picture, on two lines if it needs them, with a dark edge so it reads on anything.</summary>
        public static void WriteOver(Rect r, string label, Color fill, TextAnchor align)
        {
            r = Snap(r);
            GUIStyle ink = Kept(Body, NightDark, align, true);
            for (int y = -2; y <= 2; y += 2)
                for (int x = -2; x <= 2; x += 2)
                    if (x != 0 || y != 0) GUI.Label(new Rect(r.x + x, r.y + y, r.width, r.height), label, ink);
            GUI.Label(r, label, Kept(Body, fill, align, true));
        }

        /// <summary>Lettering with a dark edge all round and a drop under it: titles on a colour.</summary>
        public static void WriteInked(Rect r, string label, int size, Color fill, TextAnchor align = TextAnchor.MiddleLeft, int edge = 0)
        {
            r = Snap(r);
            int o = edge > 0 ? edge : U;
            GUIStyle ink = Kept(size, Ink, align);
            for (int y = -1; y <= 2; y++)
                for (int x = -1; x <= 1; x++)
                    if (x != 0 || y != 0) GUI.Label(new Rect(r.x + x * o, r.y + y * o, r.width, r.height), label, ink);
            GUI.Label(r, label, Kept(size, fill, align));
        }

        // ---- Pictures

        private static readonly Dictionary<string, Texture2D> art = new();

        /// <summary>A pixel picture by name, or null.</summary>
        public static Texture2D Art(string name)
        {
            if (art.Count == 0) ReadArt();
            return name != null && art.TryGetValue(name, out Texture2D t) ? t : null;
        }

        private static void ReadArt()
        {
            var file = Resources.Load<TextAsset>("Ui/pixel-art");
            if (file == null) { Debug.LogWarning("[Lysogenic] The menus' pixel art is missing."); art["?"] = Texture2D.whiteTexture; return; }
            var ink = new Dictionary<char, Color32>();
            var rows = new List<string>();
            string name = null;
            foreach (string raw in (file.text + "\n@").Split('\n'))
            {
                string line = raw.TrimEnd('\r', ' ');
                if (line.StartsWith("# k="))
                    foreach (string pair in line.Substring(2).Split(' '))
                        if (ColorUtility.TryParseHtmlString(pair.Substring(2), out Color c)) ink[pair[0]] = c;
                if (line.StartsWith("#") || line.Length == 0) continue;
                if (line[0] != '@') { rows.Add(line); continue; }
                if (name != null && rows.Count > 0)
                {
                    int w = rows[0].Length, h = rows.Count;
                    var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                    var px = new Color32[w * h];
                    for (int y = 0; y < h; y++)
                        for (int x = 0; x < w; x++)
                            if (x < rows[y].Length && ink.TryGetValue(rows[y][x], out Color32 c)) px[(h - 1 - y) * w + x] = c;
                    t.SetPixels32(px);
                    t.Apply(false, true);
                    art[name] = t;
                }
                name = line.Substring(1).Trim();
                rows.Clear();
            }
        }

        /// <summary>A picture at <paramref name="scale"/> screen pixels a dot, centred on <paramref name="at"/>.</summary>
        public static void Picture(string name, Vector2 at, int scale, float alpha = 1f)
        {
            if (Event.current.type != EventType.Repaint) return;
            Texture2D t = Art(name);
            if (t == null) return;
            float w = t.width * scale, h = t.height * scale;
            Color was = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(new Rect(Mathf.Round(at.x - w * 0.5f), Mathf.Round(at.y - h * 0.5f), w, h), t, ScaleMode.StretchToFill, true);
            GUI.color = was;
        }

        /// <summary>The same picture as a flat dark shape: something you haven't got yet.</summary>
        public static void Shadow(string name, Vector2 at, int scale, Color c)
        {
            if (Event.current.type != EventType.Repaint) return;
            Texture2D t = Art(name);
            if (t == null) return;
            float w = t.width * scale, h = t.height * scale;
            Color was = GUI.color;
            GUI.color = new Color(Gpu(c).r * 0.6f, Gpu(c).g * 0.6f, Gpu(c).b * 0.6f, c.a);
            GUI.DrawTexture(new Rect(Mathf.Round(at.x - w * 0.5f), Mathf.Round(at.y - h * 0.5f), w, h), t, ScaleMode.StretchToFill, true);
            GUI.color = was;
        }

        // ---- Boxes

        private static Rect Snap(Rect r) => new(Mathf.Round(r.x), Mathf.Round(r.y), Mathf.Round(r.width), Mathf.Round(r.height));

        /// <summary>
        /// The pixel box everything is made of: a dark edge with its corners cut, a light line along the top and left and a
        /// shaded one along the bottom and right (<paramref name="lip"/> pixels deep, so buttons look pressable).
        /// </summary>
        public static void Box(Rect r, Color fill, Color light, Color shade, int lip = 1, Color? edge = null)
        {
            if (Event.current.type != EventType.Repaint) return;
            r = Snap(r);
            int u = U;
            Color e = edge ?? Ink;
            Fill(new Rect(r.x + u, r.y, r.width - 2 * u, r.height), e);
            Fill(new Rect(r.x, r.y + u, r.width, r.height - 2 * u), e);
            var i = new Rect(r.x + u, r.y + u, r.width - 2 * u, r.height - 2 * u);
            Fill(i, fill);
            Fill(new Rect(i.x, i.y, i.width, u), light);
            Fill(new Rect(i.x, i.y, u, i.height), light);
            Fill(new Rect(i.x, i.yMax - u * lip, i.width, u * lip), shade);
            Fill(new Rect(i.xMax - u, i.y, u, i.height), shade);
            // Cut corners inside too.
            Fill(new Rect(i.x, i.y, u, u), e);
            Fill(new Rect(i.xMax - u, i.y, u, u), e);
            Fill(new Rect(i.x, i.yMax - u, u, u), e);
            Fill(new Rect(i.xMax - u, i.yMax - u, u, u), e);
        }

        public static void Box(Rect r, Color fill, int lip = 1) =>
            Box(r, fill, Color.Lerp(fill, Color.white, 0.55f), Color.Lerp(fill, Hex(0x3A1A5E), 0.35f), lip);

        /// <summary>A flat well in a page: for lists and pictures that sit in it.</summary>
        public static void Well(Rect r, Color fill, Color edge)
        {
            if (Event.current.type != EventType.Repaint) return;
            r = Snap(r);
            int u = U;
            Fill(new Rect(r.x + u, r.y, r.width - 2 * u, r.height), edge);
            Fill(new Rect(r.x, r.y + u, r.width, r.height - 2 * u), edge);
            Fill(new Rect(r.x + u, r.y + u, r.width - 2 * u, r.height - 2 * u), fill);
        }

        private static Texture2D half, quarter, weave;

        /// <summary>Two rows of dots thinning out, the way a 16-bit picture fades one colour into the next.</summary>
        private static void Fade(Rect r, Color c, bool down)
        {
            if (Event.current.type != EventType.Repaint) return;
            half ??= Dots(2, 2, (x, y) => (x + y) % 2 == 0);
            quarter ??= Dots(4, 2, (x, y) => (x + y * 2) % 4 == 0);
            int u = U;
            Tile(new Rect(r.x, down ? r.y : r.y + 4 * u, r.width, 4 * u), half, u, c);
            Tile(new Rect(r.x, down ? r.y + 4 * u : r.y, r.width, 4 * u), quarter, u, c);
        }

        private static Texture2D Dots(int w, int h, System.Func<int, int, bool> on)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, hideFlags = HideFlags.DontSave };
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) t.SetPixel(x, y, on(x, y) ? Color.white : new Color(1f, 1f, 1f, 0f));
            t.Apply();
            return t;
        }

        private static void Tile(Rect r, Texture2D t, int dot, Color c)
        {
            Color was = GUI.color;
            GUI.color = Gpu(c);
            GUI.DrawTextureWithTexCoords(r, t, new Rect(0f, 0f, r.width / (t.width * dot), r.height / (t.height * dot)), true);
            GUI.color = was;
        }

        public const float TitleH = 56f;

        /// <summary>
        /// A page: a frame with a band in the section's colour holding its picture and name, and the page under it in the
        /// same colour, very pale. Returns the room inside; <see cref="TitleRight"/> is the band's right end.
        /// </summary>
        public static Rect Window(Rect r, Section s, string title)
        {
            r = Snap(r);
            int u = U;
            if (Event.current.type == EventType.Repaint)
            {
                Fill(new Rect(r.x + 3 * u, r.yMax, r.width - 3 * u, 3 * u), new Color(0f, 0f, 0f, 0.4f));
                Fill(new Rect(r.xMax, r.y + 3 * u, 3 * u, r.height - 3 * u), new Color(0f, 0f, 0f, 0.4f));
                Frame(r, s.Light, s.Dark, s.Tint);
                var band = new Rect(r.x + 3 * u, r.y + 3 * u, r.width - 6 * u, TitleH - 3 * u);
                Fill(band, s.Main);
                Fill(new Rect(band.x, band.yMax - 2 * u, band.width, 2 * u), s.Dark);
                Fill(new Rect(band.x, band.yMax, band.width, u), Ink);
                Fade(new Rect(band.x, band.yMax + u, band.width, 8 * u), Color.Lerp(s.Main, s.Tint, 0.45f), down: true);
                Picture(s.Icon, new Vector2(band.x + 34f, band.center.y - u), 2);
            }
            WriteInked(new Rect(r.x + 3 * u + 62f, r.y + 2 * u, r.width - 220f, TitleH - 3 * u), title, Title, White);
            TitleRight = new Rect(r.xMax - 3 * u - 122f, r.y + 3 * u + 5f, 112f, TitleH - 6 * u - 9f);
            return new Rect(r.x + 26f, r.y + TitleH + 24f, r.width - 52f, r.height - TitleH - 46f);
        }

        /// <summary>Where a Back button goes on the last <see cref="Window"/>.</summary>
        public static Rect TitleRight { get; private set; }

        /// <summary>A line of text in the band, left of where Back goes.</summary>
        public static void TitleNote(string text, string icon = null)
        {
            text = System.Text.RegularExpressions.Regex.Replace(Prompts.Fill(text), "<.*?>", "");
            float left = icon != null ? 34f : 12f;
            float w = Mathf.Ceil(Kept(Body, White, TextAnchor.MiddleLeft).CalcSize(new GUIContent(text)).x) + left + 12f;
            var r = new Rect(TitleRight.x - 14f - w, TitleRight.center.y - 15f, w, 30f);
            Well(r, NightDark, Ink);
            if (icon != null) Picture(icon, new Vector2(r.x + 19f, r.center.y), 1);
            Write(new Rect(r.x + left, r.y, w - left, r.height), text, Body, White);
        }

        /// <summary>The dark board: the Esc menu itself, and the box people talk in.</summary>
        public static void Board(Rect r)
        {
            if (Event.current.type != EventType.Repaint) return;
            r = Snap(r);
            int u = U;
            Fill(new Rect(r.x + 3 * u, r.yMax, r.width - 3 * u, 3 * u), new Color(0f, 0f, 0f, 0.4f));
            Fill(new Rect(r.xMax, r.y + 3 * u, 3 * u, r.height - 3 * u), new Color(0f, 0f, 0f, 0.4f));
            Frame(r, White, Bone, Night);
            Wallpaper(new Rect(r.x + 3 * u, r.y + 3 * u, r.width - 6 * u, r.height - 6 * u));
        }

        /// <summary>Small diamonds, barely there, for a big dark board.</summary>
        public static void Wallpaper(Rect r)
        {
            if (Event.current.type != EventType.Repaint) return;
            weave ??= Dots(16, 16, (x, y) => Mathf.Abs(x - 4) + Mathf.Abs(y - 4) == 2 || Mathf.Abs(x - 12) + Mathf.Abs(y - 12) == 2);
            Tile(r, weave, U, new Color(NightLight.r, NightLight.g, NightLight.b, 0.16f));
        }

        private static void Frame(Rect r, Color light, Color shade, Color fill)
        {
            int u = U;
            Fill(new Rect(r.x + 2 * u, r.y, r.width - 4 * u, r.height), Ink);
            Fill(new Rect(r.x, r.y + 2 * u, r.width, r.height - 4 * u), Ink);
            Fill(new Rect(r.x + u, r.y + u, r.width - 2 * u, r.height - 2 * u), Ink);
            Fill(new Rect(r.x + 2 * u, r.y + u, r.width - 4 * u, u), light);
            Fill(new Rect(r.x + u, r.y + 2 * u, u, r.height - 4 * u), light);
            Fill(new Rect(r.x + 2 * u, r.yMax - 2 * u, r.width - 4 * u, u), shade);
            Fill(new Rect(r.xMax - 2 * u, r.y + 2 * u, u, r.height - 4 * u), shade);
            Fill(new Rect(r.x + 3 * u, r.y + 3 * u, r.width - 6 * u, r.height - 6 * u), fill);
        }

        // ---- Meters

        /// <summary>A meter in blocks, with a dark well round it.</summary>
        public static void Meter(Rect r, float value, Color fill, int blocks = 0)
        {
            if (Event.current.type != EventType.Repaint) return;
            r = Snap(r);
            int u = U;
            Well(r, NightDark, Ink);
            var i = new Rect(r.x + 2 * u, r.y + 2 * u, r.width - 4 * u, r.height - 4 * u);
            float w = Mathf.Round(i.width * Mathf.Clamp01(value));
            if (w > 0f)
            {
                Fill(new Rect(i.x, i.y, w, i.height), fill);
                Fill(new Rect(i.x, i.y, w, u), Color.Lerp(fill, Color.white, 0.5f));
            }
            for (int b = 1; b < blocks; b++) Fill(new Rect(Mathf.Round(i.x + i.width * b / blocks) - u * 0.5f, i.y, u, i.height), Ink);
        }

        public static float TagWidth(string word) => Mathf.Ceil(Kept(Body, Ink, TextAnchor.MiddleLeft).CalcSize(new GUIContent(word)).x) + 34f;

        /// <summary>A small coloured tag: a picture and a word.</summary>
        public static float Tag(Vector2 at, string icon, string word, Color c)
        {
            GUIStyle s = Kept(Body, Ink, TextAnchor.MiddleLeft);
            float w = TagWidth(word);
            var r = new Rect(at.x, at.y, w, 24f);
            Box(r, Color.Lerp(c, Color.white, 0.45f), Color.Lerp(c, Color.white, 0.75f), c);
            Picture(icon, new Vector2(r.x + 15f, r.center.y), 1);
            GUI.Label(Snap(new Rect(r.x + 26f, r.y, w - 26f, r.height)), word, s);
            return w;
        }

        // ---- Keys, as pictures

        /// <summary>
        /// The control bound to <paramref name="action"/>, drawn: the mouse with that button lit, or a keycap with its name.
        /// <paramref name="hold"/> puts "hold" beside it. Returns how wide it was.
        /// </summary>
        public static float Key(Vector2 at, string action, bool hold = false, float height = 32f)
        {
            string label = Prompts.Name(action);
            string mouse = label switch { "left click" => "click", "right mouse" => "rightclick", "the mouse" => "mouse", _ => null };
            float x = at.x;
            // W A S D: a cap each.
            string[] each = label.Split(' ');
            if (each.Length > 1 && System.Array.TrueForAll(each, k => k.Length == 1))
            {
                foreach (string k in each) x += Cap(new Vector2(x, at.y), k, height);
                return x - at.x;
            }
            if (mouse != null && height < 30f)
            {
                Picture(mouse, new Vector2(x + 9f, at.y + height * 0.5f), 1);
                x += 20f;
            }
            else
            if (mouse != null)
            {
                Picture(mouse, new Vector2(x + 16f, at.y + height * 0.5f), 2);
                x += 34f;
            }
            else
            {
                x += Cap(new Vector2(x, at.y), label, height);
            }
            if (hold)
            {
                GUIStyle s = Kept(Body, White, TextAnchor.MiddleCenter);
                float w = Mathf.Ceil(s.CalcSize(new GUIContent("hold")).x) + 16f;
                Box(new Rect(x + 2f, at.y + height * 0.5f - 12f, w, 24f), AttackRed);
                GUI.Label(Snap(new Rect(x + 2f, at.y + height * 0.5f - 12f, w, 23f)), "hold", s);
                x += w + 4f;
            }
            return x - at.x;
        }

        private static float Cap(Vector2 at, string label, float height)
        {
            GUIStyle s = Kept(Body, Ink, TextAnchor.MiddleCenter);
            float w = Mathf.Max(height, Mathf.Ceil(s.CalcSize(new GUIContent(label)).x) + 16f);
            Box(new Rect(at.x, at.y, w, height), White, White, Bone, 2);
            GUI.Label(Snap(new Rect(at.x, at.y, w, height - 2 * U)), label, s);
            return w + 2f;
        }

        /// <summary>How wide <see cref="Key"/> will be.</summary>
        public static float KeyWidth(string action, float height)
        {
            string label = Prompts.Name(action);
            if (label is "left click" or "right mouse" or "the mouse") return height < 30f ? 20f : 34f;
            float w = 0f;
            string[] each = label.Split(' ');
            if (!(each.Length > 1 && System.Array.TrueForAll(each, k => k.Length == 1))) each = new[] { label };
            foreach (string k in each) w += Mathf.Max(height, Mathf.Ceil(Kept(Body, Ink, TextAnchor.MiddleCenter).CalcSize(new GUIContent(k)).x) + 16f) + 2f;
            return w;
        }

        /// <summary>A line like "hold {Scan}" or "{Vertical+} / {Vertical-}" drawn as keys, from the left.</summary>
        public static void Keys(Vector2 at, string line, float height)
        {
            float x = at.x;
            bool hold = false;
            foreach (string word in line.Split(' '))
            {
                if (word == "hold") { hold = true; continue; }
                if (word.StartsWith("{"))
                {
                    x += Key(new Vector2(x, at.y), word.Trim('{', '}'), hold, height) + 2f;
                    hold = false;
                    continue;
                }
                GUIStyle s = Kept(Body, InkSoft, TextAnchor.MiddleLeft);
                float w = s.CalcSize(new GUIContent(word)).x;
                GUI.Label(Snap(new Rect(x + 2f, at.y, w + 4f, height)), word, s);
                x += w + 8f;
            }
        }

        /// <summary>What the arrow keys or a pad are on: a gold ring with a dark edge, and the spike pointing at it.</summary>
        internal static void Ring(Rect r)
        {
            r = Snap(r);
            int u = U;
            foreach ((int far, int thick, Color c) in new[] { (3 * u, 3 * u, Ink), (2 * u, u, Gold) })
            {
                var o = new Rect(r.x - far, r.y - far, r.width + far * 2, r.height + far * 2);
                Fill(new Rect(o.x, o.y, o.width, thick), c);
                Fill(new Rect(o.x, o.yMax - thick, o.width, thick), c);
                Fill(new Rect(o.x, o.y + thick, thick, o.height - 2 * thick), c);
                Fill(new Rect(o.xMax - thick, o.y + thick, thick, o.height - 2 * thick), c);
            }
            Pointer(new Rect(r.x - 2 * u, r.y, r.width, r.height));
        }

        /// <summary>The virus's own spike as the pointer: beside whatever the mouse or the ring is on.</summary>
        internal static void Pointer(Rect r)
        {
            float nudge = GameSettings.ReduceMotion ? 0f : Mathf.Floor(Mathf.Repeat(Time.unscaledTime * 3f, 2f)) * U;
            Picture("cursor", new Vector2(r.x - 6f - nudge, r.center.y), 2);
        }
    }
}
