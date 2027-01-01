using System;
using System.Collections.Generic;
using Lysogenic.Progression;
using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>
    /// The picture behind a germ's mutation tree (Phase 36.3): the germ's own shape, painted dot by dot at the menus' pixel
    /// size, and the roads between its mutations. A road is gold once you've grown along it, pale where you could go next
    /// and dark where you can't yet. Painted again only when something grows or the window changes.
    /// </summary>
    public sealed class TreePicture
    {
        /// <summary>The tree's own units from the middle to the edge of the picture, with room for names.</summary>
        public const float HalfWide = 172f, HalfHigh = 97f;

        private Texture2D texture;
        private Color32[] dots;
        private int w, h;
        private float unit, unitX, unitY;
        private string paintedFor;

        /// <summary>Screen pixels to one of the tree's units, for sizes. Places stretch a little more one way, to fill the room.</summary>
        public float Scale { get; private set; }
        private Vector2 stretch;

        /// <summary>Draw it over <paramref name="r"/> at <paramref name="dot"/> screen pixels a dot.</summary>
        public void Draw(Rect r, GermTree tree, int dot)
        {
            int wide = Mathf.Max(8, Mathf.CeilToInt(r.width / dot)), high = Mathf.Max(8, Mathf.CeilToInt(r.height / dot));
            float across = r.width / (2f * HalfWide), up = r.height / (2f * HalfHigh);
            Scale = Mathf.Min(across, up);
            stretch = new Vector2(Mathf.Min(across, Scale * 1.35f), Mathf.Min(up, Scale * 1.35f));
            if (Event.current.type != EventType.Repaint) return;
            string now = $"{tree.Germ} {wide} {high} {dot} {string.Join(",", Genome.OwnedIds)}";
            if (texture == null || now != paintedFor)
            {
                paintedFor = now;
                unit = Scale / dot;
                unitX = stretch.x / dot;
                unitY = stretch.y / dot;
                Paint(tree, wide, high);
            }
            GUI.DrawTexture(new Rect(Mathf.Round(r.x), Mathf.Round(r.y), wide * dot, high * dot), texture, ScaleMode.StretchToFill, true);
        }

        /// <summary>Where a node is on the screen.</summary>
        public Vector2 On(Rect r, Vector2 at) => r.center + Vector2.Scale(at, stretch);

        public void Release()
        {
            if (texture != null) UnityEngine.Object.Destroy(texture);
            texture = null;
            paintedFor = null;
        }

        private void Paint(GermTree tree, int wide, int high)
        {
            if (texture == null || w != wide || h != high)
            {
                Release2();
                texture = new Texture2D(wide, high, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                dots = new Color32[wide * high];
                w = wide;
                h = high;
            }
            Array.Clear(dots, 0, dots.Length);
            Color own = EscMenu.GermColour(tree.Germ);
            Color flesh = Color.Lerp(UiStyle.Night, own, 0.3f), rim = Color.Lerp(UiStyle.Night, own, 0.62f), shine = Color.Lerp(UiStyle.Night, own, 0.44f);
            switch (tree.Germ)
            {
                case SpeciesCatalog.ShapeShifter: PaintStrands(); break;
                case SpeciesCatalog.Bacterium: PaintBacterium(flesh, rim, shine); break;
                default: PaintVirus(tree, flesh, rim, shine); break;
            }
            // Roads in the order they matter, so a gold one is never crossed out by a dark one.
            var done = new HashSet<(string, string)>();
            for (int pass = 0; pass < 3; pass++)
            {
                done.Clear();
                foreach (TreeNode n in tree.Nodes)
                {
                    if (n.Needs.Length == 0) Road(Stub(tree, n), Genome.Has(n.Id) ? 2 : 1, pass);
                    foreach (string from in n.Needs)
                    {
                        if (done.Contains((from, n.Id)) || done.Contains((n.Id, from))) continue;
                        done.Add((from, n.Id));
                        bool a = Genome.Has(from), b = Genome.Has(n.Id);
                        Road(Way(tree, tree.Find(from), n), a && b ? 2 : a || b ? 1 : 0, pass);
                    }
                }
            }
            texture.SetPixels32(dots);
            texture.Apply(false);
        }

        private void Release2()
        {
            if (texture != null) UnityEngine.Object.Destroy(texture);
            texture = null;
        }

        private static readonly Color Dark = Color.Lerp(UiStyle.NightDark, UiStyle.NightLight, 0.45f);

        private void Road(Func<float, Vector2> way, int state, int pass)
        {
            if (way == null || state != pass) return;
            Path(way, 4.6f, UiStyle.NightDark);
            Path(way, 2.4f, state == 2 ? UiStyle.Gold : state == 1 ? UiStyle.NightText : Dark);
        }

        // ---- The three bodies

        private void PaintVirus(GermTree tree, Color flesh, Color rim, Color shine)
        {
            // Spikes first: they come out from under the shell, wider at the foot.
            foreach (TreeNode n in tree.Nodes)
            {
                if (n.Needs.Length == 0) continue;
                Vector2 tip = n.At, foot = tip.normalized * 20f;
                Taper(foot, tip, 21f, 10f, UiStyle.NightDark);
                Taper(foot, tip, 18f, 7.6f, shine);
                Taper(foot + new Vector2(-3f, -3f), tip + new Vector2(-1f, -1f), 3f, 1.6f, rim);
            }
            // The capsid: six-sided, like the real one from the side.
            Shape(p => Hex(p, 53f), UiStyle.NightDark);
            Shape(p => Hex(p, 51f), rim);
            Shape(p => Hex(p, 47f), flesh);
            Shape(p => Hex(p, 47f) && p.x + p.y < -34f, shine);
        }

        private static bool Hex(Vector2 p, float r)
        {
            float x = Mathf.Abs(p.x), y = Mathf.Abs(p.y) * 1.1f;
            return x < r * 0.96f && x * 0.55f + y < r * 1.02f;
        }

        private static readonly Color Fight = Color.Lerp(UiStyle.Night, UiStyle.Hex(0xFF8A4C), 0.55f), Hide = Color.Lerp(UiStyle.Night, UiStyle.Hex(0xB07CFF), 0.55f);

        private void PaintStrands()
        {
            // Rungs, then the strands: each passes over the other by turns, so it reads as a twist.
            for (int i = 0; i < 8; i++)
            {
                float x = MutationTree.StrandX(i), y = MutationTree.Twist(i) * MutationTree.StrandHeight;
                Path(t => new Vector2(x, Mathf.Lerp(-y, y, t)), 6.4f, UiStyle.NightDark);
                Path(t => new Vector2(x, Mathf.Lerp(-y, y, t)), 4.4f, Color.Lerp(UiStyle.Night, UiStyle.NightLight, 0.6f));
            }
            for (int half = 0; half < 10; half++)
            {
                float from = half * 1f - 1.05f, to = from + 1.05f;
                bool fightOver = half % 4 < 2;
                Strand(from, to, fightOver ? -1f : 1f);
                Strand(from, to, fightOver ? 1f : -1f);
            }
        }

        private void Strand(float from, float to, float side)
        {
            Vector2 At(float t)
            {
                float c = Mathf.Lerp(from, to, t);
                return new Vector2(MutationTree.StrandX(c), MutationTree.Twist(c) * side * MutationTree.StrandHeight);
            }
            Path(At, 11f, UiStyle.NightDark);
            Path(At, 8.6f, side > 0f ? Fight : Hide);
            Path(t => At(t) + new Vector2(0f, -2.4f), 1.8f, Color.Lerp(side > 0f ? Fight : Hide, UiStyle.White, 0.28f));
        }

        private void PaintBacterium(Color flesh, Color rim, Color shine)
        {
            Vector2 c = MutationTree.RingAt;
            // Hairs all round, then the tail, then the body over their roots.
            for (int i = 0; i < 22; i++)
            {
                float x = c.x - 76f + i * 7.2f, bend = -2.4f;
                foreach (float s in new[] { -1f, 1f })
                    Path(t => new Vector2(x + bend * t, c.y + s * Mathf.Lerp(66f, 76f + i % 3 * 2f, t)), 1.6f, rim);
            }
            Path(t => MutationTree.Tail(t), 10f, UiStyle.NightDark);
            Path(t => MutationTree.Tail(t), 7.4f, flesh);
            Path(t => MutationTree.Tail(t) + new Vector2(0f, -2f), 1.8f, shine);
            Rod(c, 107f, 69f, UiStyle.NightDark);
            Rod(c, 105f, 67f, rim);
            Rod(c, 101f, 63f, flesh);
            Path(t => c + new Vector2(Mathf.Lerp(-66f, 40f, t), -57f), 2.6f, shine);
            // The ring of DNA and the two little rings.
            Ring(c, MutationTree.RingSize, 9f, 6.6f, Color.Lerp(UiStyle.Night, UiStyle.SkillBlue, 0.28f));
            Ring(MutationTree.PlasmidA, MutationTree.PlasmidSize, 8f, 5.6f, flesh);
            Ring(MutationTree.PlasmidB, MutationTree.PlasmidSize, 8f, 5.6f, flesh);
        }

        private void Rod(Vector2 c, float halfW, float halfH, Color col) => Shape(p =>
        {
            Vector2 d = p - c;
            float along = Mathf.Max(0f, Mathf.Abs(d.x) - (halfW - halfH));
            return along * along + d.y * d.y < halfH * halfH;
        }, col);

        private void Ring(Vector2 c, Vector2 size, float outer, float inner, Color col)
        {
            Vector2 At(float t) => c + new Vector2(Mathf.Cos(t * Mathf.PI * 2f) * size.x, Mathf.Sin(t * Mathf.PI * 2f) * size.y);
            Path(At, outer, UiStyle.NightDark);
            Path(At, inner, col);
        }

        // ---- Roads

        /// <summary>From one mutation to the next, along the germ's own shape.</summary>
        public static Func<float, Vector2> Way(GermTree tree, TreeNode a, TreeNode b)
        {
            Vector2 p = a.At, q = b.At;
            if (tree.Germ == SpeciesCatalog.ShapeShifter && Mathf.Abs(p.x - q.x) > 1f)
            {
                float c0 = Column(p.x), c1 = Column(q.x), side = Mathf.Sign(p.y * MutationTree.Twist(c0));
                return t =>
                {
                    float c = Mathf.Lerp(c0, c1, t);
                    return new Vector2(MutationTree.StrandX(c), MutationTree.Twist(c) * side * MutationTree.StrandHeight);
                };
            }
            if (tree.Germ == SpeciesCatalog.Bacterium)
            {
                if (OnRing(p, MutationTree.RingAt, MutationTree.RingSize) && OnRing(q, MutationTree.RingAt, MutationTree.RingSize)) return Arc(p, q, MutationTree.RingAt, MutationTree.RingSize);
                foreach (Vector2 at in new[] { MutationTree.PlasmidA, MutationTree.PlasmidB })
                    if (OnRing(p, at, MutationTree.PlasmidSize) && OnRing(q, at, MutationTree.PlasmidSize)) return t => at + new Vector2(-Mathf.Cos(t * Mathf.PI) * MutationTree.PlasmidSize.x, -Mathf.Sin(t * Mathf.PI) * MutationTree.PlasmidSize.y);
                float t0 = TailT(p.x), t1 = TailT(q.x);
                return t => MutationTree.Tail(Mathf.Lerp(t0, t1, t));
            }
            return t => Vector2.Lerp(p, q, t);
        }

        /// <summary>The piece of road into a mutation that's open from the start.</summary>
        private static Func<float, Vector2> Stub(GermTree tree, TreeNode n)
        {
            Vector2 p = n.At;
            switch (tree.Germ)
            {
                case SpeciesCatalog.ShapeShifter:
                    float side = Mathf.Sign(p.y * MutationTree.Twist(0f));
                    return t => { float c = Mathf.Lerp(-0.95f, 0f, t); return new Vector2(MutationTree.StrandX(c), MutationTree.Twist(c) * side * MutationTree.StrandHeight); };
                case SpeciesCatalog.Bacterium:
                    if (OnRing(p, MutationTree.RingAt, MutationTree.RingSize)) return Arc(MutationTree.RingAt - new Vector2(MutationTree.RingSize.x, 0f), p, MutationTree.RingAt, MutationTree.RingSize);
                    if (Mathf.Abs(p.y) > 40f) return null;
                    float to = TailT(p.x);
                    return t => MutationTree.Tail(Mathf.Lerp(0f, to, t));
                default:
                    return t => Vector2.Lerp(p.normalized * 38f, p, t);
            }
        }

        private static float Column(float x) => (x - MutationTree.StrandX(0f)) / (MutationTree.StrandX(1f) - MutationTree.StrandX(0f));
        private static float TailT(float x) => Mathf.InverseLerp(MutationTree.Tail(0f).x, MutationTree.Tail(1f).x, x);

        private static bool OnRing(Vector2 p, Vector2 c, Vector2 size)
        {
            float x = (p.x - c.x) / size.x, y = (p.y - c.y) / size.y;
            return Mathf.Abs(x * x + y * y - 1f) < 0.02f;
        }

        private static Func<float, Vector2> Arc(Vector2 p, Vector2 q, Vector2 c, Vector2 size)
        {
            float Angle(Vector2 v) => Mathf.Atan2((v.y - c.y) / size.y, (v.x - c.x) / size.x) * Mathf.Rad2Deg;
            float a = Angle(p), sweep = Mathf.DeltaAngle(a, Angle(q));
            return t => { float r = (a + sweep * t) * Mathf.Deg2Rad; return c + new Vector2(Mathf.Cos(r) * size.x, Mathf.Sin(r) * size.y); };
        }

        // ---- Dots

        private void Path(Func<float, Vector2> way, float wide, Color c)
        {
            float length = 0f;
            Vector2 last = way(0f);
            for (int i = 1; i <= 12; i++) { Vector2 p = way(i / 12f); length += (p - last).magnitude; last = p; }
            int steps = Mathf.Max(2, Mathf.CeilToInt(length * Mathf.Max(unitX, unitY) * 1.5f));
            for (int i = 0; i <= steps; i++) Blob(way(i / (float)steps), wide * 0.5f, c);
        }

        private void Taper(Vector2 a, Vector2 b, float wideA, float wideB, Color c)
        {
            int steps = Mathf.Max(2, Mathf.CeilToInt((b - a).magnitude * Mathf.Max(unitX, unitY) * 1.5f));
            for (int i = 0; i <= steps; i++) Blob(Vector2.Lerp(a, b, i / (float)steps), Mathf.Lerp(wideA, wideB, i / (float)steps) * 0.5f, c);
        }

        private void Blob(Vector2 at, float radius, Color c)
        {
            float x = w * 0.5f + at.x * unitX, y = h * 0.5f + at.y * unitY, r = Mathf.Max(0.5f, radius * unit);
            Color32 ink = c;
            for (int j = Mathf.Max(0, Mathf.FloorToInt(y - r)); j <= Mathf.Min(h - 1, Mathf.CeilToInt(y + r)); j++)
                for (int i = Mathf.Max(0, Mathf.FloorToInt(x - r)); i <= Mathf.Min(w - 1, Mathf.CeilToInt(x + r)); i++)
                    if ((i + 0.5f - x) * (i + 0.5f - x) + (j + 0.5f - y) * (j + 0.5f - y) <= r * r) dots[(h - 1 - j) * w + i] = ink;
        }

        private void Shape(Func<Vector2, bool> inside, Color c)
        {
            Color32 ink = c;
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                    if (inside(new Vector2((i + 0.5f - w * 0.5f) / unitX, (j + 0.5f - h * 0.5f) / unitY))) dots[(h - 1 - j) * w + i] = ink;
        }
    }
}
