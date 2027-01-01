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
            }
            return root;
        }

        private static Vector2 P(float radius, float height) => new(radius, height);

        /// <summary>A coin lying flat, 0.28 across: what cells drop, and the sign over a trader.</summary>
        public static Mesh Coin => Get("Coin", () => Lathe.Make("Coin", new[] { P(0f, -0.03f), P(0.09f, -0.03f), P(0.1f, -0.045f), P(0.14f, -0.045f), P(0.14f, 0.045f), P(0.1f, 0.045f), P(0.09f, 0.03f), P(0f, 0.03f) }, 18));
        public static Material CoinPaint => Paint(new Color(1f, 0.74f, 0.2f), glow: 0.25f);

        private static Mesh Get(string key, System.Func<Mesh> make)
        {
            if (!meshes.TryGetValue(key, out Mesh m) || m == null) meshes[key] = m = make();
            return m;
        }

        private static void Turned(Transform root, string name, Color c, params Vector2[] profile) =>
            Place(root, Get(name, () => Lathe.Make(name, profile, 24)), c, Vector3.zero, Quaternion.identity, Vector3.one);

        private static Transform Place(Transform root, Mesh mesh, Color c, Vector3 at, Quaternion turn, Vector3 size)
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

        private static void Ball(Transform root, Vector3 at, Vector3 size, Color c, Quaternion? turn = null)
        {
            Mesh ball = Get("Ball", () => Lathe.Make("Ball", Arc(0.5f, 12), 20));
            Place(root, ball, c, at, turn ?? Quaternion.identity, size);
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
