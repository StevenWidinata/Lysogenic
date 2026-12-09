using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>
    /// The bacterium's safe room (GDD 3.3): a blob of biofilm it plants on a wall by holding E while crawling. It works
    /// like the virus's infected cells: slip in (E) to hide, regrow plates slowly and spend genetic material (G), and
    /// the last one you rested in is where you come back when popped (decided 2026-12-10). Colonies sit at least
    /// <see cref="MinSpacing"/> apart. Growing, spreading, counting towards control and being scraped off come in 16.4.
    /// </summary>
    public sealed class Colony : MonoBehaviour
    {
        /// <summary>Colonies can't be planted closer together than this, m.</summary>
        public const float MinSpacing = 6f;
        /// <summary>Seconds of holding E to plant one.</summary>
        public const float PlantTime = 2f;

        private static readonly List<Colony> AllColonies = new();

        [SerializeField] private Vector3 normal = Vector3.up;
        [SerializeField] private string key;

        public static IReadOnlyList<Colony> All => AllColonies;
        /// <summary>The colony you rested in most recently: where the bacterium comes back when popped.</summary>
        public static Colony Last { get; set; }
        /// <summary>You planted a new colony (not one loaded from a save).</summary>
        public static event Action<Colony> Planted;

        /// <summary>Out from the wall, the way you slip in and come back out.</summary>
        public Vector3 Normal => normal;
        /// <summary>Its id in the save (zone/colony-N), given by the game session; empty in tests.</summary>
        public string Key { get => key; set => key = value; }
        public Vector3 Door => transform.position + normal * 0.5f;
        public Vector3 ExitPoint => transform.position + normal * 1.6f;
        /// <summary>Where you sit while inside: just under the biofilm.</summary>
        public Vector3 Inside => transform.position + normal * 0.15f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            AllColonies.Clear();
            Last = null;
            Planted = null;
        }

        private void OnEnable() => AllColonies.Add(this);

        private void OnDisable()
        {
            AllColonies.Remove(this);
            if (Last == this) Last = null;
        }

        /// <summary>
        /// Grow a colony on the wall at <paramref name="point"/> facing out along <paramref name="wallNormal"/>, in the
        /// scene of the zone it's in (so it unloads with it). <paramref name="planted"/>: a new one (pays and saves),
        /// not one loaded from a save.
        /// </summary>
        public static Colony Create(Vector3 point, Vector3 wallNormal, Material look, bool planted, string saveKey = null)
        {
            Vector3 n = wallNormal.sqrMagnitude > 1e-6f ? wallNormal.normalized : Vector3.up;
            var go = new GameObject("Colony");
            go.transform.SetPositionAndRotation(point, Quaternion.FromToRotation(Vector3.up, n));
            Infection.Zone z = Infection.Zone.At(point);
            if (z != null && go.scene != z.gameObject.scene) UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, z.gameObject.scene);
            Colony c = go.AddComponent<Colony>();
            c.normal = n;
            c.key = saveKey;
            c.BuildLook(look);
            if (planted) Planted?.Invoke(c);
            return c;
        }

        /// <summary>Whether a new colony can go at <paramref name="point"/>: none of yours within <see cref="MinSpacing"/>.</summary>
        public static bool RoomFor(Vector3 point, out Colony tooClose)
        {
            tooClose = null;
            float best = MinSpacing * MinSpacing;
            foreach (Colony c in AllColonies)
            {
                float sq = (c.transform.position - point).sqrMagnitude;
                if (sq < best) { best = sq; tooClose = c; }
            }
            return tooClose == null;
        }

        /// <summary>The colony whose door is nearest <paramref name="position"/>, within <paramref name="reach"/>.</summary>
        public static Colony Nearest(Vector3 position, float reach, out float distance)
        {
            Colony best = null;
            float bestSq = reach * reach;
            foreach (Colony c in AllColonies)
            {
                float sq = (c.Door - position).sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; best = c; }
            }
            distance = best != null ? Mathf.Sqrt(bestSq) : float.MaxValue;
            return best;
        }

        /// <summary>Grey box: a flat slimy mound with a few lumps on it. The real art comes in Phase 19.</summary>
        private void BuildLook(Material look)
        {
            Lump(Vector3.zero, new Vector3(1.7f, 0.4f, 1.5f), look);
            Lump(new Vector3(0.45f, 0.14f, 0.2f), Vector3.one * 0.45f, look);
            Lump(new Vector3(-0.35f, 0.12f, -0.3f), Vector3.one * 0.38f, look);
            Lump(new Vector3(-0.1f, 0.16f, 0.42f), Vector3.one * 0.32f, look);
            Lump(new Vector3(0.2f, 0.1f, -0.5f), Vector3.one * 0.26f, look);
        }

        private void Lump(Vector3 at, Vector3 size, Material look)
        {
            var p = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            p.name = "Biofilm";
            Destroy(p.GetComponent<Collider>());
            p.transform.SetParent(transform, false);
            p.transform.localPosition = at;
            p.transform.localScale = size;
            Renderer r = p.GetComponent<Renderer>();
            if (look != null) r.sharedMaterial = look;
        }
    }
}
