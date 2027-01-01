using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>
    /// A sugar crystal hanging in a corner of the body (Phase 36). Swim into it and it's yours. Each one is found once,
    /// and that's saved.
    /// </summary>
    public sealed class SugarCrystal : MonoBehaviour
    {
        /// <summary>How near you have to come, m.</summary>
        public const float Reach = 1.7f;

        private static readonly List<SugarCrystal> all = new();
        private static Mesh shape;
        private static Material look;

        private Transform turning;
        private float phase;

        public static IReadOnlyList<SugarCrystal> All => all;
        /// <summary>You found one: its key (the place it hangs in).</summary>
        public static event Action<SugarCrystal> Taken;

        /// <summary>The chamber or vessel it hangs in, by its object's name.</summary>
        public string Place { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            all.Clear();
            Taken = null;
            shape = null;
            look = null;
        }

        /// <summary>Hang one at <paramref name="at"/>, under <paramref name="place"/> so it goes when its zone does.</summary>
        public static SugarCrystal Create(Transform place, Vector3 at)
        {
            if (shape == null)
                shape = Lathe.Make("Sugar Crystal", new[] { new Vector2(0f, -0.34f), new Vector2(0.15f, -0.16f), new Vector2(0.15f, 0.12f), new Vector2(0f, 0.34f) }, 6, facets: true);
            if (look == null)
            {
                look = new Material(Species.AccessoryShapes.Paint(new Color(0.93f, 0.97f, 1f))) { name = "Sugar", hideFlags = HideFlags.DontSave };
                look.SetColor("_EmissionColor", new Color(0.75f, 0.9f, 1f) * 0.45f);
                look.SetFloat("_Smoothness", 0.85f);
                look.SetFloat("_WetStrength", 1.2f);
            }
            var go = new GameObject("Sugar");
            go.transform.SetParent(place, true);
            go.transform.position = at;
            var c = go.AddComponent<SugarCrystal>();
            c.Place = place.name;
            c.phase = Mathf.Abs(at.x * 1.7f + at.z) % 6.28f;
            c.turning = new GameObject("Cluster").transform;
            c.turning.SetParent(go.transform, false);
            Piece(c.turning, Vector3.zero, Quaternion.identity, 1f);
            Piece(c.turning, new Vector3(0.17f, -0.12f, 0.03f), Quaternion.Euler(0f, 20f, -32f), 0.62f);
            Piece(c.turning, new Vector3(-0.15f, -0.14f, -0.06f), Quaternion.Euler(14f, 0f, 36f), 0.5f);
            // The place may be scaled; the crystal isn't.
            Vector3 s = go.transform.lossyScale;
            go.transform.localScale = new Vector3(1f / Mathf.Max(0.01f, s.x), 1f / Mathf.Max(0.01f, s.y), 1f / Mathf.Max(0.01f, s.z));
            return c;
        }

        private static void Piece(Transform parent, Vector3 at, Quaternion turn, float size)
        {
            var g = new GameObject("Crystal");
            g.transform.SetParent(parent, false);
            g.transform.SetLocalPositionAndRotation(at, turn);
            g.transform.localScale = Vector3.one * size;
            g.AddComponent<MeshFilter>().sharedMesh = shape;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = look;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private void OnEnable() => all.Add(this);
        private void OnDisable() => all.Remove(this);

        private void Update()
        {
            if (turning != null)
            {
                turning.localRotation = Quaternion.Euler(0f, Time.time * 40f + phase * 57f, 0f);
                turning.localPosition = Vector3.up * (0.1f * Mathf.Sin(Time.time * 1.6f + phase));
            }
            Immune.ImmuneTarget you = Immune.ImmuneTarget.Current;
            if (you == null || you.IsSwallowed || (you.transform.position - transform.position).sqrMagnitude > Reach * Reach) return;
            Take();
        }

        /// <summary>Yours: it goes, and says so.</summary>
        public void Take()
        {
            if (!isActiveAndEnabled) return;
            gameObject.SetActive(false);
            Progression.Wallet.AddSugar();
            Taken?.Invoke(this);
            Destroy(gameObject);
        }
    }
}
