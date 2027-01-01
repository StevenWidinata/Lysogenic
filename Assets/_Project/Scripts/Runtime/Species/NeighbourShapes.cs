using System.Collections.Generic;
using Lysogenic.Progression;
using Lysogenic.World;
using UnityEngine;
using static Lysogenic.Species.AccessoryShapes;

namespace Lysogenic.Species
{
    /// <summary>
    /// The neighbours with a favour to ask, and the things they've lost (Phase 39), built in code like the accessories. Each
    /// looks like the real thing it is, with a face. A neighbour is about a metre tall, centred on its origin, facing +Z.
    /// </summary>
    public static class NeighbourShapes
    {
        private static readonly Color Ink = new(0.2f, 0.13f, 0.27f), White = new(0.98f, 0.97f, 0.94f), Gold = new(1f, 0.78f, 0.2f), Coral = new(1f, 0.42f, 0.35f);

        /// <summary>Everything that can be lost.</summary>
        public static readonly string[] Things = { "bubble", "drumstick", "umbrella", "vitamin", "store", "salt", "memory" };

        /// <summary>The neighbour <paramref name="id"/> (a favour's id) under <paramref name="parent"/>. Null if there's no such one.</summary>
        public static Transform Body(string id, Transform parent)
        {
            var root = new GameObject("Body").transform;
            root.SetParent(parent, false);
            switch (id)
            {
                case "puff":
                {
                    // A lung cell of the second type: a plump block with a brush of tiny fingers on top, blowing soap.
                    Color pink = new(0.99f, 0.7f, 0.72f);
                    Turned(root, "Puff", pink, P(0f, -0.48f), P(0.3f, -0.47f), P(0.45f, -0.36f), P(0.5f, -0.1f), P(0.48f, 0.2f), P(0.38f, 0.38f), P(0.2f, 0.44f), P(0f, 0.45f));
                    for (int i = 0; i < 11; i++)
                    {
                        float a = i * 2.4f, r = 0.08f + 0.025f * i;
                        Ball(root, new Vector3(Mathf.Cos(a) * r, 0.46f - r * 0.25f, Mathf.Sin(a) * r), new Vector3(0.09f, 0.2f, 0.09f), new Color(1f, 0.82f, 0.82f));
                    }
                    Bubble(root, new Vector3(0.62f, 0.2f, 0.1f), 0.26f);
                    Bubble(root, new Vector3(0.72f, 0.48f, 0f), 0.15f);
                    Bubble(root, new Vector3(-0.64f, 0.05f, 0.14f), 0.19f);
                    Face(root, new Vector3(0f, 0.06f, 0.49f), 1f);
                    break;
                }
                case "bump":
                {
                    // Heart muscle: a striped barrel that forks at the ends, where it joins its neighbours.
                    Color red = new(0.87f, 0.25f, 0.28f), dark = new(0.62f, 0.12f, 0.2f);
                    Turned(root, "Bump", red, P(0f, -0.56f), P(0.28f, -0.54f), P(0.38f, -0.4f), P(0.43f, -0.1f), P(0.43f, 0.14f), P(0.37f, 0.42f), P(0.27f, 0.54f), P(0f, 0.57f));
                    foreach ((float y, float r) in new[] { (-0.42f, 0.375f), (-0.27f, 0.41f), (0.3f, 0.405f), (0.43f, 0.365f) })
                        Place(root, Get($"Bump Stripe {y}", () => Lathe.Ring($"Bump Stripe {y}", r, 0.05f)), dark, new Vector3(0f, y, 0f), Quaternion.identity, Vector3.one);
                    foreach (float side in new[] { 1f, -1f })
                    {
                        Ball(root, new Vector3(0.24f * side, 0.58f, 0f), new Vector3(0.24f, 0.36f, 0.26f), red, Quaternion.Euler(0f, 0f, -24f * side));
                        Ball(root, new Vector3(0.22f * side, -0.58f, 0f), new Vector3(0.24f, 0.3f, 0.26f), red, Quaternion.Euler(0f, 0f, 24f * side));
                    }
                    Face(root, new Vector3(0f, 0.04f, 0.43f), 1f);
                    break;
                }
                case "yog":
                {
                    // A rod from yoghurt, about to be two.
                    Color cream = new(1f, 0.93f, 0.76f);
                    Turned(root, "Yog", cream, P(0f, -0.66f), P(0.18f, -0.62f), P(0.3f, -0.48f), P(0.33f, -0.3f), P(0.33f, 0.2f), P(0.28f, 0.3f), P(0.33f, 0.4f), P(0.32f, 0.54f), P(0.24f, 0.66f), P(0.12f, 0.72f), P(0f, 0.73f));
                    // A bit of the yoghurt it came in, and a berry.
                    Turned(root, "Yoghurt", White, P(0.33f, -0.42f), P(0.37f, -0.48f), P(0.33f, -0.58f), P(0.2f, -0.68f), P(0f, -0.72f));
                    Ball(root, new Vector3(0.24f, 0.62f, 0.14f), Vector3.one * 0.2f, new Color(0.42f, 0.34f, 0.74f));
                    Face(root, new Vector3(0f, 0.02f, 0.335f), 0.86f);
                    break;
                }
                case "colin":
                {
                    // E. coli: a rod in a coat of short hairs, with a few long tails, and a bow tie for the occasion.
                    Color lilac = new(0.72f, 0.62f, 0.95f), hair = new(0.55f, 0.44f, 0.82f);
                    Turned(root, "Colin", lilac, P(0f, -0.6f), P(0.2f, -0.55f), P(0.33f, -0.4f), P(0.37f, -0.18f), P(0.37f, 0.2f), P(0.33f, 0.4f), P(0.2f, 0.55f), P(0f, 0.6f));
                    for (int i = 0; i < 26; i++)
                    {
                        float y = -0.42f + 0.86f * i / 25f, a = i * 2.4f;
                        var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        if (dir.z > 0.45f) continue;
                        Ball(root, dir * 0.4f + Vector3.up * y, new Vector3(0.045f, 0.16f, 0.045f), hair, Quaternion.FromToRotation(Vector3.up, dir));
                    }
                    for (int k = 0; k < 3; k++)
                        for (int i = 0; i < 7; i++)
                            Ball(root, new Vector3((k - 1) * 0.16f + Mathf.Sin(i * 1.1f + k) * 0.07f, -0.5f - i * 0.1f, -0.14f - i * 0.05f), Vector3.one * (0.1f - i * 0.008f), hair);
                    Transform tie = Build(Wardrobe.BowTie, root);
                    tie.localPosition = new Vector3(0f, -0.3f, 0.36f);
                    tie.localScale = Vector3.one * 1.1f;
                    Face(root, new Vector3(0f, 0.12f, 0.37f), 0.9f);
                    break;
                }
                case "olive":
                {
                    // A liver cell: a six-sided block with two middles, so two faces.
                    Color olive = new(0.66f, 0.68f, 0.3f);
                    Place(root, Get("Olive", () => Lathe.Make("Olive", new[] { P(0f, -0.46f), P(0.44f, -0.46f), P(0.6f, -0.3f), P(0.6f, 0.28f), P(0.44f, 0.44f), P(0f, 0.44f) }, 6, facets: true)), olive,
                        Vector3.zero, Quaternion.Euler(0f, 30f, 0f), new Vector3(1.15f, 1f, 0.9f));
                    foreach (float side in new[] { 1f, -1f })
                    {
                        Ball(root, new Vector3(0.3f * side, 0.05f, 0.4f), new Vector3(0.5f, 0.54f, 0.24f), side > 0f ? new Color(0.8f, 0.8f, 0.42f) : new Color(0.84f, 0.74f, 0.4f));
                        Face(root, new Vector3(0.3f * side, 0.06f, 0.52f), 0.62f, smile: side > 0f);
                    }
                    break;
                }
                case "pebble":
                {
                    // A kidney crystal: two pyramids base to base, and very small.
                    Color amber = new(1f, 0.82f, 0.48f);
                    Place(root, Get("Pebble", () => Lathe.Make("Pebble", new[] { P(0f, -0.4f), P(0.36f, -0.02f), P(0.36f, 0.06f), P(0f, 0.42f) }, 4, facets: true)), amber, Vector3.zero, Quaternion.identity, new Vector3(1.1f, 1f, 1.1f));
                    Place(root, Get("Pebble", null), new Color(1f, 0.9f, 0.66f), new Vector3(0.27f, -0.18f, -0.06f), Quaternion.Euler(0f, 20f, -34f), Vector3.one * 0.5f);
                    Face(root, new Vector3(0f, 0.05f, 0.31f), 0.62f);
                    break;
                }
                case "astrid":
                {
                    // An astrocyte: a star, with a foot on the end of each arm.
                    Color sun = new(1f, 0.8f, 0.38f), tip = new(1f, 0.62f, 0.34f);
                    Ball(root, Vector3.zero, Vector3.one * 0.68f, sun);
                    Mesh arm = Get("Astrid Arm", () => Lathe.Make("Astrid Arm", new[] { P(0f, 0f), P(0.13f, 0f), P(0.07f, 0.2f), P(0.035f, 0.42f), P(0f, 0.44f) }, 12));
                    for (int i = 0; i < 14; i++)
                    {
                        float y = 1f - 2f * (i + 0.5f) / 14f, r = Mathf.Sqrt(1f - y * y), a = i * 2.39996f + 0.6f;
                        var dir = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                        // None over its face.
                        if (dir.z > 0.55f) continue;
                        Place(root, arm, sun, dir * 0.26f, Quaternion.FromToRotation(Vector3.up, dir), Vector3.one);
                        Ball(root, dir * 0.69f, Vector3.one * 0.11f, tip);
                    }
                    Face(root, new Vector3(0f, 0.03f, 0.33f), 0.82f);
                    break;
                }
                default:
                    Object.DestroyImmediate(root.gameObject);
                    return null;
            }
            return root;
        }

        /// <summary>Two eyes and a mouth on a body's front, in the game's own style.</summary>
        private static void Face(Transform root, Vector3 at, float size, bool smile = true)
        {
            var face = new GameObject("Face").transform;
            face.SetParent(root, false);
            face.localPosition = at;
            face.localScale = Vector3.one * size;
            foreach (float side in new[] { 1f, -1f })
            {
                Ball(face, new Vector3(0.17f * side, 0.06f, -0.03f), new Vector3(0.23f, 0.27f, 0.13f), White);
                Ball(face, new Vector3(0.15f * side, 0.05f, 0.03f), new Vector3(0.12f, 0.16f, 0.06f), Ink);
                Ball(face, new Vector3(0.15f * side + 0.025f, 0.09f, 0.056f), Vector3.one * 0.04f, White);
                Ball(face, new Vector3(0.29f * side, -0.07f, -0.05f), new Vector3(0.12f, 0.07f, 0.05f), new Color(1f, 0.55f, 0.55f));
            }
            for (int i = -3; i <= 3; i++)
                Ball(face, new Vector3(i * 0.026f, -0.13f + (smile ? 1f : -0.6f) * i * i * 0.005f, 0.015f), new Vector3(0.04f, 0.032f, 0.03f), Ink);
        }

        /// <summary>Something lost: about two thirds of a metre, with a glow so it shows in a dark corner. Null if there's no such thing.</summary>
        public static Transform Thing(string id, Transform parent)
        {
            var root = new GameObject("Lost Thing").transform;
            root.SetParent(parent, false);
            switch (id)
            {
                case "bubble":
                    Bubble(root, Vector3.zero, 0.62f);
                    break;
                case "drumstick":
                    Place(root, Get("Drumstick", () => Lathe.Make("Drumstick", new[] { P(0f, -0.42f), P(0.05f, -0.4f), P(0.06f, 0.1f), P(0.035f, 0.34f), P(0f, 0.34f) }, 14)), Gold, Vector3.zero, Quaternion.Euler(0f, 0f, 28f), Vector3.one).GetComponent<Renderer>().sharedMaterial = Paint(new Color(1f, 0.72f, 0.36f), glow: 0.3f);
                    Ball(root, Quaternion.Euler(0f, 0f, 28f) * new Vector3(0f, 0.39f, 0f), new Vector3(0.14f, 0.18f, 0.14f), White, Quaternion.Euler(0f, 0f, 28f));
                    break;
                case "umbrella":
                    Transform small = Build(Wardrobe.Umbrella, root);
                    small.localPosition = new Vector3(0f, -0.24f, 0f);
                    small.localRotation = Quaternion.Euler(0f, 0f, 18f);
                    break;
                case "vitamin":
                    Transform pill = new GameObject("Pill").transform;
                    pill.SetParent(root, false);
                    pill.localRotation = Quaternion.Euler(0f, 0f, 35f);
                    Mesh end = Get("Pill End", () => Lathe.Make("Pill End", new[] { P(0.15f, 0f), P(0.15f, 0.15f), P(0.12f, 0.25f), P(0.06f, 0.3f), P(0f, 0.31f) }));
                    Place(pill, end, White, Vector3.zero, Quaternion.identity, Vector3.one);
                    Place(pill, end, Gold, Vector3.zero, Quaternion.Euler(180f, 0f, 0f), Vector3.one).GetComponent<Renderer>().sharedMaterial = Paint(new Color(1f, 0.74f, 0.16f), glow: 0.35f);
                    break;
                case "store":
                    // Glycogen: sugar packed in a round branching ball.
                    for (int i = 0; i < 15; i++)
                    {
                        float y = 1f - 2f * (i + 0.5f) / 15f, r = Mathf.Sqrt(1f - y * y), a = i * 2.39996f;
                        Ball(root, new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r) * 0.2f, Vector3.one * 0.19f, White).GetComponent<Renderer>().sharedMaterial =
                            Paint(i % 3 == 0 ? new Color(1f, 0.86f, 0.62f) : new Color(1f, 0.96f, 0.88f), glow: 0.25f);
                    }
                    break;
                case "salt":
                    Mesh cube = Get("Salt", () => Lathe.Make("Salt", new[] { P(0f, -0.2f), P(0.28f, -0.2f), P(0.28f, 0.2f), P(0f, 0.2f) }, 4, facets: true));
                    Place(root, cube, White, Vector3.zero, Quaternion.Euler(18f, 20f, 14f), Vector3.one).GetComponent<Renderer>().sharedMaterial = Paint(new Color(0.9f, 0.97f, 1f), glow: 0.35f);
                    Place(root, cube, White, new Vector3(0.24f, -0.17f, 0.06f), Quaternion.Euler(-12f, 50f, 8f), Vector3.one * 0.45f).GetComponent<Renderer>().sharedMaterial = Paint(new Color(0.9f, 0.97f, 1f), glow: 0.35f);
                    break;
                case "memory":
                    Ball(root, Vector3.zero, Vector3.one * 0.36f, White).GetComponent<Renderer>().sharedMaterial = Paint(new Color(1f, 0.66f, 0.86f), glow: 0.6f);
                    foreach (float tilt in new[] { 28f, -42f })
                        Place(root, Get("Memory Ring", () => Lathe.Ring("Memory Ring", 0.31f, 0.035f)), Coral, Vector3.zero, Quaternion.Euler(tilt, 0f, tilt * 0.7f), Vector3.one).GetComponent<Renderer>().sharedMaterial = Paint(new Color(1f, 0.85f, 0.4f), glow: 0.5f);
                    break;
                default:
                    Object.DestroyImmediate(root.gameObject);
                    return null;
            }
            return root;
        }

        /// <summary>The mark over somebody who wants a word with you.</summary>
        public static Transform Mark(Transform parent)
        {
            var root = new GameObject("Mark").transform;
            root.SetParent(parent, false);
            Material glow = Paint(new Color(1f, 0.82f, 0.18f), glow: 0.45f);
            Place(root, Get("Mark", () => Lathe.Make("Mark", new[] { P(0f, 0f), P(0.05f, 0.01f), P(0.11f, 0.34f), P(0.08f, 0.42f), P(0f, 0.45f) }, 16)), Gold, Vector3.zero, Quaternion.identity, Vector3.one).GetComponent<Renderer>().sharedMaterial = glow;
            Ball(root, new Vector3(0f, -0.12f, 0f), Vector3.one * 0.14f, Gold).GetComponent<Renderer>().sharedMaterial = glow;
            return root;
        }
    }
}
