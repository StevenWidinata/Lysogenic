using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lysogenic.World
{
    /// <summary>
    /// Many strands as one mesh (Phase 25.5): the heart's wiring, the strings that hold its valves, and the stomach's folds (26.5). The scene
    /// keeps only the points; the mesh is made when it loads. uv.x is the strand's time, for the wiring's shader.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class StrandMesh : MonoBehaviour
    {
        [Serializable]
        public struct Strand
        {
            public Vector3[] points;
            [Tooltip("Thickness at each end, m.")]
            public float startRadius, endRadius;
            [Tooltip("When the signal reaches each end, as a share of a beat after it starts.")]
            public float startTime, endTime;
        }

        [SerializeField] private Strand[] strands = Array.Empty<Strand>();
        [Tooltip("Sides round each strand: 6 is plenty for a wire, a thick fold wants more.")]
        [SerializeField, Range(3, 16)] private int sides = 6;
        [Tooltip("Swell in the middle and run out to nothing at both ends, like a fold in a wall.")]
        [SerializeField] private bool folds;

        private Mesh mesh;

        public IReadOnlyList<Strand> Strands => strands;

        public void Configure(Strand[] all, int sidesAround = 6, bool asFolds = false)
        {
            sides = sidesAround;
            folds = asFolds;
            strands = all ?? Array.Empty<Strand>();
            Build();
        }

        private void OnEnable() => Build();

        private void OnDisable()
        {
            if (mesh == null) return;
            if (Application.isPlaying) Destroy(mesh);
            else DestroyImmediate(mesh);
            mesh = null;
        }

        private void Build()
        {
            if (mesh == null) mesh = new Mesh { name = "Strands", hideFlags = HideFlags.HideAndDontSave };
            mesh.Clear();
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            int around = Mathf.Max(3, sides);
            foreach (Strand s in strands)
            {
                Vector3[] p = s.points;
                if (p == null || p.Length < 2) continue;
                float length = StrandMath.Length(p), gone = 0f;
                Vector3 side = Vector3.zero;
                int first = verts.Count;
                for (int i = 0; i < p.Length; i++)
                {
                    if (i > 0) gone += Vector3.Distance(p[i - 1], p[i]);
                    float t = length > 0f ? gone / length : 0f;
                    Vector3 along = (p[Mathf.Min(i + 1, p.Length - 1)] - p[Mathf.Max(i - 1, 0)]).normalized;
                    if (side == Vector3.zero) side = Vector3.Cross(along, Mathf.Abs(along.y) < 0.9f ? Vector3.up : Vector3.right);
                    // Carried along rather than worked out afresh, so the strand never twists.
                    side = Vector3.ProjectOnPlane(side, along).normalized;
                    Vector3 up = Vector3.Cross(along, side);
                    float radius = Mathf.Lerp(s.startRadius, s.endRadius, t), time = Mathf.Lerp(s.startTime, s.endTime, t);
                    if (folds) radius *= StrandMath.FoldShape(t);
                    for (int k = 0; k <= around; k++)
                    {
                        float a = k * Mathf.PI * 2f / around;
                        Vector3 n = side * Mathf.Cos(a) + up * Mathf.Sin(a);
                        verts.Add(p[i] + n * radius);
                        normals.Add(n);
                        uvs.Add(new Vector2(time, k / (float)around));
                    }
                }
                int row = around + 1;
                for (int i = 0; i < p.Length - 1; i++)
                    for (int k = 0; k < around; k++)
                    {
                        int v = first + i * row + k;
                        tris.Add(v); tris.Add(v + 1); tris.Add(v + row);
                        tris.Add(v + 1); tris.Add(v + row + 1); tris.Add(v + row);
                    }
            }
            mesh.indexFormat = verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }
    }
}
