using System.Collections.Generic;
using Lysogenic.Species;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Progression
{
    /// <summary>
    /// What a germ's own powers look like on its body: one shape for each kind, in the colour that kind has on the tree. A
    /// red horn is attack, a blue ring your skill, a gold gem your ultimate, a pink cluster cells or colonies, a pale blue
    /// fin moving, a purple dome hiding and a green plate your shell. Made in code, sitting on the shell and pointing out.
    /// </summary>
    public static class MutationStuds
    {
        private static readonly Dictionary<Trait, Mesh> meshes = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => meshes.Clear();

        public static Color Colour(Trait t) => t switch
        {
            Trait.Attack => new Color(0.94f, 0.22f, 0.3f), Trait.Skill => new Color(0.25f, 0.58f, 1f), Trait.Ultimate => new Color(1f, 0.78f, 0.18f),
            Trait.Cells => new Color(1f, 0.5f, 0.74f), Trait.Moving => new Color(0.28f, 0.8f, 0.92f), Trait.Hiding => new Color(0.64f, 0.46f, 1f), _ => new Color(0.2f, 0.82f, 0.62f),
        };

        public static Transform Make(Trait t, Transform parent)
        {
            var root = new GameObject("Stud").transform;
            root.SetParent(parent, false);
            Material paint = AccessoryShapes.Paint(Colour(t));
            if (t == Trait.Cells)
            {
                Piece(root, t, paint, new Vector3(-0.035f, 0f, 0f), 0.8f);
                Piece(root, t, paint, new Vector3(0.04f, 0f, 0.02f), 0.65f);
                Piece(root, t, paint, new Vector3(0f, 0f, -0.045f), 0.55f);
            }
            else Piece(root, t, paint, Vector3.zero, 1f);
            return root;
        }

        private static void Piece(Transform root, Trait t, Material paint, Vector3 at, float size)
        {
            var go = new GameObject("Shape");
            go.transform.SetParent(root, false);
            go.transform.localPosition = at;
            go.transform.localScale = (t == Trait.Moving ? new Vector3(0.35f, 1f, 1.2f) : Vector3.one) * size;
            go.AddComponent<MeshFilter>().sharedMesh = Shape(t);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = paint;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static Mesh Shape(Trait t)
        {
            if (meshes.TryGetValue(t, out Mesh m) && m != null) return m;
            static Vector2 P(float r, float h) => new(r, h);
            m = t switch
            {
                Trait.Attack => Lathe.Make("Horn", new[] { P(0f, -0.02f), P(0.045f, -0.02f), P(0.042f, 0.02f), P(0.026f, 0.075f), P(0f, 0.13f) }, 12),
                Trait.Skill => Lathe.Ring("Loop", 0.045f, 0.018f, 18),
                Trait.Ultimate => Lathe.Make("Gem", new[] { P(0f, -0.02f), P(0.05f, 0.035f), P(0f, 0.11f) }, 6, facets: true),
                Trait.Moving => Lathe.Make("Fin", new[] { P(0f, -0.02f), P(0.06f, -0.02f), P(0.05f, 0.04f), P(0.02f, 0.1f), P(0f, 0.12f) }, 12),
                Trait.Hiding => Lathe.Make("Dome", new[] { P(0f, -0.02f), P(0.058f, -0.02f), P(0.055f, 0.012f), P(0.036f, 0.034f), P(0f, 0.042f) }, 14),
                Trait.Shell => Lathe.Make("Scale", new[] { P(0f, -0.02f), P(0.075f, -0.02f), P(0.072f, 0.014f), P(0.055f, 0.026f), P(0f, 0.026f) }, 6, facets: true),
                _ => Lathe.Make("Bead", new[] { P(0f, -0.04f), P(0.032f, -0.025f), P(0.045f, 0.005f), P(0.032f, 0.036f), P(0f, 0.05f) }, 12),
            };
            meshes[t] = m;
            return m;
        }
    }
}
