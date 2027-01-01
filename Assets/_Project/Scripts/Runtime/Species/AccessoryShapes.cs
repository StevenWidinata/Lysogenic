using System.Collections.Generic;
using Lysogenic.Progression;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Species
{
    /// <summary>
    /// The accessories themselves, built in code from turned shapes and balls in the game's own toon look, so they add
    /// nothing to the download. Each one stands on its origin, facing +Z, for a head about 0.9 across.
    /// </summary>
    public static class AccessoryShapes
    {
        private static readonly Color Red = new(0.86f, 0.16f, 0.2f), White = new(0.97f, 0.96f, 0.93f), Gold = new(1f, 0.76f, 0.16f),
            Ink = new(0.2f, 0.13f, 0.27f), Mint = new(0.2f, 0.82f, 0.62f), Coral = new(1f, 0.42f, 0.35f), Sky = new(0.36f, 0.6f, 0.95f);

        private static readonly Dictionary<string, Mesh> meshes = new();
        private static readonly Dictionary<Color, Material> paints = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            meshes.Clear();
            paints.Clear();
        }

        /// <summary>Make <paramref name="id"/> under <paramref name="parent"/>. Null if there's no such thing.</summary>
        public static Transform Build(string id, Transform parent)
        {
            if (Wardrobe.Find(id) == null) return null;
            var root = new GameObject(id).transform;
            root.SetParent(parent, false);
            switch (id)
            {
                case Wardrobe.Flower:
                    for (int i = 0; i < 6; i++)
                    {
                        Quaternion turn = Quaternion.Euler(0f, i * 60f, 0f);
                        Ball(root, turn * new Vector3(0f, 0.03f, 0.115f), new Vector3(0.12f, 0.05f, 0.15f), i % 2 == 0 ? Coral : new Color(1f, 0.6f, 0.52f), turn);
                    }
                    Ball(root, new Vector3(0f, 0.055f, 0f), new Vector3(0.13f, 0.08f, 0.13f), Gold);
                    break;
                case Wardrobe.PartyHat:
                    Turned(root, "Party Cone", Coral, P(0f, 0f), P(0.2f, 0f), P(0f, 0.46f));
                    // Two stripes, just proud of the cone.
                    Turned(root, "Party Stripe 1", Mint, P(0.183f, 0.06f), P(0.153f, 0.13f));
                    Turned(root, "Party Stripe 2", Gold, P(0.13f, 0.18f), P(0.1f, 0.25f));
                    Ball(root, new Vector3(0f, 0.46f, 0f), Vector3.one * 0.12f, White);
                    break;
                case Wardrobe.BowTie:
                    foreach (float side in new[] { 1f, -1f })
                        Place(root, Get("Bow Wing", () => Lathe.Make("Bow Wing", new[] { P(0f, 0f), P(0.035f, 0f), P(0.13f, 0.2f), P(0f, 0.17f) }, 16)), Coral,
                            Vector3.zero, Quaternion.Euler(0f, 0f, -90f * side), new Vector3(1f, 1f, 0.55f));
                    Ball(root, Vector3.zero, new Vector3(0.1f, 0.1f, 0.09f), Red);
                    break;
                case Wardrobe.ChefHat:
                    Turned(root, "Chef Band", White, P(0f, 0f), P(0.17f, 0f), P(0.18f, 0.17f), P(0f, 0.17f));
                    for (int i = 0; i < 6; i++)
                        Ball(root, Quaternion.Euler(0f, i * 60f, 0f) * new Vector3(0f, 0.24f, 0.13f), new Vector3(0.2f, 0.19f, 0.2f), White);
                    Ball(root, new Vector3(0f, 0.3f, 0f), new Vector3(0.28f, 0.2f, 0.28f), White);
                    break;
                case Wardrobe.SantaHat:
                    Turned(root, "Santa Cone", Red, P(0f, 0f), P(0.2f, 0.02f), P(0.165f, 0.16f), P(0.095f, 0.29f), P(0f, 0.33f));
                    Place(root, Get("Santa Fur", () => Lathe.Ring("Santa Fur", 0.2f, 0.1f)), White, new Vector3(0f, 0.03f, 0f), Quaternion.identity, Vector3.one);
                    // The tip flops over to one side.
                    Place(root, Get("Santa Tip", () => Lathe.Make("Santa Tip", new[] { P(0f, -0.03f), P(0.095f, 0f), P(0.07f, 0.1f), P(0.03f, 0.2f), P(0f, 0.21f) })), Red,
                        new Vector3(-0.01f, 0.27f, 0f), Quaternion.Euler(0f, 0f, 78f), Vector3.one);
                    Ball(root, new Vector3(-0.22f, 0.29f, 0f), Vector3.one * 0.13f, White);
                    break;
                case Wardrobe.TopHat:
                    Turned(root, "Top Hat", Ink, P(0f, 0f), P(0.29f, 0f), P(0.29f, 0.03f), P(0.175f, 0.03f), P(0.19f, 0.32f), P(0f, 0.32f));
                    Turned(root, "Top Hat Band", Mint, P(0.183f, 0.045f), P(0.187f, 0.11f));
                    break;
                case Wardrobe.Crown:
                    Turned(root, "Crown Band", Gold, P(0.17f, 0f), P(0.2f, 0f), P(0.215f, 0.12f), P(0.185f, 0.12f), P(0.17f, 0f));
                    for (int i = 0; i < 6; i++)
                    {
                        Quaternion turn = Quaternion.Euler(0f, i * 60f, 0f);
                        Place(root, Get("Crown Point", () => Lathe.Make("Crown Point", new[] { P(0f, 0f), P(0.062f, 0f), P(0f, 0.15f) }, 12)), Gold,
                            turn * new Vector3(0f, 0.11f, 0.2f), turn * Quaternion.Euler(8f, 0f, 0f), new Vector3(1f, 1f, 0.5f));
                        Ball(root, turn * new Vector3(0f, 0.27f, 0.222f), Vector3.one * 0.05f, i % 2 == 0 ? Coral : Sky);
                    }
                    break;
                case Wardrobe.Halo:
                    Transform halo = Place(root, Get("Halo Ring", () => Lathe.Ring("Halo Ring", 0.23f, 0.055f)), Gold, new Vector3(0f, 0.3f, 0f), Quaternion.Euler(-6f, 0f, 0f), Vector3.one);
                    halo.GetComponent<Renderer>().sharedMaterial = Paint(Gold, glow: 0.7f);
                    break;
                // ---- Given to you for a favour (Phase 39) ----
                case Wardrobe.Bubbles:
                    foreach ((Vector3 at, float size) in new[] { (new Vector3(0f, 0.12f, 0f), 0.3f), (new Vector3(0.17f, 0.09f, 0.05f), 0.2f), (new Vector3(-0.17f, 0.1f, 0.02f), 0.22f), (new Vector3(0.05f, 0.08f, 0.18f), 0.19f),
                                 (new Vector3(-0.06f, 0.1f, -0.17f), 0.21f), (new Vector3(0.08f, 0.32f, 0.02f), 0.19f), (new Vector3(-0.07f, 0.34f, 0.03f), 0.14f), (new Vector3(0.01f, 0.47f, 0f), 0.1f) })
                        Bubble(root, at, size);
                    break;
                case Wardrobe.Headphones:
                    // A band over the top from ear to ear: the origin is the top of the head.
                    for (int i = 0; i <= 12; i++)
                    {
                        float a = Mathf.PI * i / 12f;
                        Ball(root, new Vector3(Mathf.Cos(a) * 0.5f, Mathf.Sin(a) * 0.46f - 0.4f, 0f), new Vector3(0.09f, 0.15f, 0.11f), Ink, Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg));
                    }
                    foreach (float side in new[] { 1f, -1f })
                    {
                        Quaternion turn = Quaternion.Euler(0f, 0f, -90f * side);
                        Place(root, Get("Ear Cup", () => Lathe.Make("Ear Cup", new[] { P(0f, -0.06f), P(0.13f, -0.06f), P(0.17f, 0f), P(0.15f, 0.07f), P(0f, 0.09f) })), Coral, new Vector3(0.49f * side, -0.42f, 0f), turn, Vector3.one);
                        Place(root, Get("Ear Pad", () => Lathe.Ring("Ear Pad", 0.11f, 0.08f)), Ink, new Vector3(0.43f * side, -0.42f, 0f), turn, Vector3.one);
                    }
                    break;
                case Wardrobe.Umbrella:
                    Turned(root, "Umbrella Stick", Gold, P(0f, 0f), P(0.022f, 0f), P(0.022f, 0.46f), P(0f, 0.46f));
                    Turned(root, "Umbrella Top", Coral, P(0.43f, 0.2f), P(0.38f, 0.29f), P(0.27f, 0.37f), P(0.13f, 0.42f), P(0f, 0.44f));
                    Turned(root, "Umbrella Inside", White, P(0f, 0.42f), P(0.13f, 0.4f), P(0.27f, 0.35f), P(0.38f, 0.27f), P(0.43f, 0.2f));
                    // The scallops round its edge, every other one white.
                    for (int i = 0; i < 8; i++)
                        Ball(root, Quaternion.Euler(0f, i * 45f, 0f) * new Vector3(0f, 0.22f, 0.38f), new Vector3(0.26f, 0.07f, 0.12f), i % 2 == 0 ? White : Coral, Quaternion.Euler(0f, i * 45f, 0f));
                    Ball(root, new Vector3(0f, 0.47f, 0f), Vector3.one * 0.06f, Gold);
                    break;
                case Wardrobe.Moustache:
                    foreach (float side in new[] { 1f, -1f })
                    {
                        Ball(root, new Vector3(0.075f * side, 0f, 0f), new Vector3(0.18f, 0.1f, 0.09f), Ink, Quaternion.Euler(0f, 0f, -12f * side));
                        Ball(root, new Vector3(0.17f * side, -0.005f, -0.01f), new Vector3(0.14f, 0.07f, 0.07f), Ink, Quaternion.Euler(0f, 0f, 18f * side));
                        Ball(root, new Vector3(0.235f * side, 0.035f, -0.02f), new Vector3(0.09f, 0.045f, 0.05f), Ink, Quaternion.Euler(0f, 0f, 55f * side));
                    }
                    break;
                case Wardrobe.JesterHat:
                    Turned(root, "Jester Band", Gold, P(0f, 0f), P(0.215f, 0f), P(0.225f, 0.07f), P(0f, 0.07f));
                    foreach (float side in new[] { 1f, -1f })
                    {
                        Color half = side > 0f ? Red : Sky;
                        Ball(root, new Vector3(0.09f * side, 0.12f, 0f), new Vector3(0.24f, 0.24f, 0.36f), half);
                        Place(root, Get("Jester Point", () => Lathe.Make("Jester Point", new[] { P(0f, -0.05f), P(0.12f, 0f), P(0.09f, 0.14f), P(0.045f, 0.27f), P(0f, 0.32f) })), half,
                            new Vector3(0.12f * side, 0.17f, 0f), Quaternion.Euler(0f, 0f, -62f * side), Vector3.one);
                        Ball(root, new Vector3(0.42f * side, 0.3f, 0f), Vector3.one * 0.1f, Gold);
                    }
                    break;
                case Wardrobe.HardHat:
                    Turned(root, "Hard Hat", Gold, P(0f, 0f), P(0.29f, 0f), P(0.29f, 0.03f), P(0.225f, 0.045f), P(0.215f, 0.14f), P(0.165f, 0.215f), P(0.09f, 0.25f), P(0f, 0.26f));
                    Ball(root, new Vector3(0f, 0.02f, 0.2f), new Vector3(0.34f, 0.045f, 0.3f), Gold);
                    Ball(root, new Vector3(0f, 0.13f, 0f), new Vector3(0.075f, 0.3f, 0.48f), White);
                    break;
                case Wardrobe.GraduationCap:
                    Turned(root, "Cap Band", Ink, P(0f, 0f), P(0.2f, 0f), P(0.19f, 0.13f), P(0f, 0.13f));
                    // A turned shape with four sides is a square board.
                    Place(root, Get("Cap Board", () => Lathe.Make("Cap Board", new[] { P(0f, 0f), P(0.36f, 0f), P(0.36f, 0.035f), P(0f, 0.035f) }, 4, facets: true)), Ink, new Vector3(0f, 0.13f, 0f), Quaternion.Euler(0f, 45f, 0f), Vector3.one);
                    Ball(root, new Vector3(0f, 0.17f, 0f), new Vector3(0.06f, 0.03f, 0.06f), Gold);
                    Place(root, Get("Tassel Cord", () => Lathe.Make("Tassel Cord", new[] { P(0f, 0f), P(0.012f, 0f), P(0.012f, 0.25f), P(0f, 0.25f) }, 8)), Gold, new Vector3(0f, 0.172f, 0f), Quaternion.Euler(90f, 62f, 0f), Vector3.one);
                    Place(root, Get("Tassel", () => Lathe.Make("Tassel", new[] { P(0f, -0.2f), P(0.035f, -0.2f), P(0.018f, -0.05f), P(0.02f, 0f), P(0f, 0f) }, 10)), Gold, new Vector3(0.22f, 0.17f, 0.117f), Quaternion.identity, Vector3.one);
                    break;
            }
            return root;
        }

        /// <summary>A soap bubble: pale, with a shine on it.</summary>
        internal static void Bubble(Transform root, Vector3 at, float size)
        {
            Ball(root, at, Vector3.one * size, Color.white).GetComponent<Renderer>().sharedMaterial = Paint(new Color(0.7f, 0.9f, 1f), glow: 0.22f);
            Ball(root, at + new Vector3(-0.2f, 0.26f, 0.32f) * size, new Vector3(0.24f, 0.17f, 0.12f) * size, White);
        }

        internal static Vector2 P(float radius, float height) => new(radius, height);

        /// <summary>A coin lying flat, 0.28 across: what cells drop, and the sign over a trader.</summary>
        public static Mesh Coin => Get("Coin", () => Lathe.Make("Coin", new[] { P(0f, -0.03f), P(0.09f, -0.03f), P(0.1f, -0.045f), P(0.14f, -0.045f), P(0.14f, 0.045f), P(0.1f, 0.045f), P(0.09f, 0.03f), P(0f, 0.03f) }, 18));
        public static Material CoinPaint => Paint(new Color(1f, 0.74f, 0.2f), glow: 0.25f);

        internal static Mesh Get(string key, System.Func<Mesh> make)
        {
            if (!meshes.TryGetValue(key, out Mesh m) || m == null) meshes[key] = m = make();
            return m;
        }

        internal static void Turned(Transform root, string name, Color c, params Vector2[] profile) =>
            Place(root, Get(name, () => Lathe.Make(name, profile, 24)), c, Vector3.zero, Quaternion.identity, Vector3.one);

        internal static Transform Place(Transform root, Mesh mesh, Color c, Vector3 at, Quaternion turn, Vector3 size)
        {
            var g = new GameObject(mesh.name);
            g.transform.SetParent(root, false);
            g.transform.SetLocalPositionAndRotation(at, turn);
            g.transform.localScale = size;
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = Paint(c);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g.transform;
        }

        internal static Transform Ball(Transform root, Vector3 at, Vector3 size, Color c, Quaternion? turn = null)
        {
            Mesh ball = Get("Ball", () => Lathe.Make("Ball", Arc(0.5f, 12), 20));
            return Place(root, ball, c, at, turn ?? Quaternion.identity, size);
        }

        private static Vector2[] Arc(float radius, int steps)
        {
            var p = new Vector2[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float a = -Mathf.PI * 0.5f + Mathf.PI * i / steps;
                p[i] = new Vector2(i == 0 || i == steps ? 0f : Mathf.Cos(a) * radius, Mathf.Sin(a) * radius);
            }
            return p;
        }

        /// <summary>The game's toon look in a plain colour.</summary>
        public static Material Paint(Color c, float glow = 0f)
        {
            var key = new Color(c.r, c.g, c.b, 1f + glow);
            if (paints.TryGetValue(key, out Material m) && m != null) return m;
            Shader toon = Shader.Find("Lysogenic/Toon");
            if (toon == null) return null;
            m = new Material(toon) { name = "Accessory Paint", hideFlags = HideFlags.DontSave };
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", 0.4f);
            m.SetFloat("_WetStrength", 0.35f);
            m.SetFloat("_Backlight", 0.25f);
            m.SetFloat("_OutlineWidth", 2.2f);
            if (glow > 0f) m.SetColor("_EmissionColor", c * glow);
            paints[key] = m;
            return m;
        }
    }
}
