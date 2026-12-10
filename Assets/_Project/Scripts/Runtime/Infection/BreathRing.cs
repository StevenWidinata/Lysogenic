using UnityEngine;

namespace Lysogenic.Infection
{
    /// <summary>
    /// A lung cell's receptor ring (Phase 18.1, GDD 6.12): a band round the socket that opens wide and glows on every
    /// breath in, and shrinks back dim on the breath out. While it's open, docking is easier, faster and quieter
    /// (<see cref="InhaleMath"/>). It changes size as well as colour, so it reads without colour. Hidden once the cell
    /// is no longer healthy. Its mesh is made here, so the builder only adds the component and a material.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class BreathRing : MonoBehaviour
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static Mesh ringMesh;

        [SerializeField] private float shutScale = 0.95f;
        [SerializeField] private float openScale = 1.45f;
        [SerializeField] private Color shut = new(0.55f, 0.42f, 0.5f, 0.55f);
        [SerializeField] private Color open = new(1f, 0.93f, 0.62f, 0.95f);

        private Renderer view;
        private HostCell cell;
        private MaterialPropertyBlock block;

        /// <summary>0 shut, 1 wide open.</summary>
        public float Openness { get; private set; }
        public bool IsOpen => InhaleMath.IsOpen(Openness);

        private void Awake()
        {
            view = GetComponent<Renderer>();
            cell = GetComponentInParent<HostCell>();
            block = new MaterialPropertyBlock();
            GetComponent<MeshFilter>().sharedMesh = RingMesh();
        }

        private void LateUpdate()
        {
            Openness = InhaleMath.CurrentOpenness();
            bool show = cell == null || cell.State == HostCell.CellState.Healthy || cell.State == HostCell.CellState.Shielded;
            view.enabled = show;
            if (!show) return;
            transform.localScale = Vector3.one * Mathf.Lerp(shutScale, openScale, Openness);
            block.SetColor(BaseColor, Color.Lerp(shut, open, Openness));
            view.SetPropertyBlock(block);
        }

        /// <summary>A flat band 0.62 to 0.8 across in the XY plane, facing +Z (out of the cell), both faces.</summary>
        private static Mesh RingMesh()
        {
            if (ringMesh != null) return ringMesh;
            const int sides = 40;
            const float inner = 0.62f, outer = 0.8f, z = 0.04f;
            var v = new Vector3[(sides + 1) * 2];
            for (int i = 0; i <= sides; i++)
            {
                float a = i / (float)sides * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                v[i * 2] = d * inner + Vector3.forward * z;
                v[i * 2 + 1] = d * outer + Vector3.forward * z;
            }
            var t = new int[sides * 12];
            for (int i = 0; i < sides; i++)
            {
                int a = i * 2, b = a + 1, c = a + 2, d = a + 3, k = i * 12;
                t[k] = a; t[k + 1] = c; t[k + 2] = b;
                t[k + 3] = b; t[k + 4] = c; t[k + 5] = d;
                t[k + 6] = a; t[k + 7] = b; t[k + 8] = c;
                t[k + 9] = b; t[k + 10] = d; t[k + 11] = c;
            }
            ringMesh = new Mesh { name = "Breath Ring", vertices = v, triangles = t };
            ringMesh.RecalculateNormals();
            ringMesh.RecalculateBounds();
            return ringMesh;
        }
    }
}
