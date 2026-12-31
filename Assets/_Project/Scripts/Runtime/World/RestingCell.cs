using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>
    /// A checkpoint: a glowing cell you can always slip into (E, no receptor to fit). The first time, it lights up
    /// mint and becomes the place you come back to when you're popped. Every time, it refills your shell plates and
    /// hides you until you leave. It isn't a host cell: it never counts towards an organ, can't be burst, cleared or
    /// taken by your copies.
    /// </summary>
    public sealed class RestingCell : MonoBehaviour
    {
        private static readonly List<RestingCell> AllCells = new();

        [SerializeField] private string displayName = "Resting cell";
        [Tooltip("On the surface, facing out: where you slip in and come back out.")]
        [SerializeField] private Transform door;
        [SerializeField] private Renderer body;
        [SerializeField] private Material unlitMaterial;
        [SerializeField] private Material litMaterial;
        [Tooltip("A soft shell around it, shown while lit.")]
        [SerializeField] private GameObject glow;

        public static IReadOnlyList<RestingCell> All => AllCells;
        /// <summary>The checkpoint: the resting cell you most recently rested in, in the zone that's loaded.</summary>
        public static RestingCell Last { get; set; }
        /// <summary>A resting cell lit up for the first time.</summary>
        public static event Action<RestingCell> Lit;

        public string DisplayName => displayName;
        public Material UnlitMaterial => unlitMaterial;
        public Material LitMaterial => litMaterial;
        public Material GlowMaterial => glow != null && glow.TryGetComponent(out Renderer r) ? r.sharedMaterial : litMaterial;
        public bool IsLit { get; private set; }
        public Transform Door => door;
        public Vector3 ExitPoint => door.position + door.forward * 1.6f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            AllCells.Clear();
            Last = null;
            Lit = null;
        }

        public void Configure(string label, Transform doorPoint, Renderer bodyRenderer, Material unlit, Material lit, GameObject glowShell)
        {
            glow = glowShell;
            displayName = label;
            door = doorPoint;
            body = bodyRenderer;
            unlitMaterial = unlit;
            litMaterial = lit;
        }

        private void Awake() => Show();

        private void OnEnable() => AllCells.Add(this);

        private void OnDisable()
        {
            AllCells.Remove(this);
            if (Last == this) Last = null;
        }

        /// <summary>You rested here: it lights up (the first time) and becomes the checkpoint.</summary>
        public void Rest()
        {
            Last = this;
            if (IsLit) return;
            IsLit = true;
            Show();
            Lit?.Invoke(this);
        }

        /// <summary>Loading a save: lit or not, without any fuss.</summary>
        public void SetLit(bool lit)
        {
            IsLit = lit;
            Show();
        }

        /// <summary>The resting cell whose door is nearest <paramref name="position"/>, within <paramref name="reach"/>.</summary>
        public static RestingCell Nearest(Vector3 position, float reach, out float distance)
        {
            RestingCell best = null;
            float bestSq = reach * reach;
            foreach (RestingCell c in AllCells)
            {
                if (c.door == null) continue;
                float sq = (c.door.position - position).sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; best = c; }
            }
            distance = best != null ? Mathf.Sqrt(bestSq) : float.MaxValue;
            return best;
        }

        private void Show()
        {
            if (glow != null) glow.SetActive(IsLit);
            if (body == null) return;
            Material m = IsLit ? litMaterial : unlitMaterial;
            if (m != null) body.sharedMaterial = m;
        }
    }
}
