using UnityEngine;
using UnityEngine.Rendering;

namespace Lysogenic.World
{
    /// <summary>
    /// A blood vessel (or any tube) built from a path, closed into a loop or open at both ends (a vessel that runs
    /// between two junction chambers): inward-facing mesh, matching collider, and the main current along it. Flow speeds up where the tube narrows (same volume, smaller pipe),
    /// and is slower near the wall than in the middle, like real blood flow.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
    public sealed class ProceduralTube : MonoBehaviour, IFlowSource, IScalableFlow, IRidePath
    {
        [SerializeField] private Vector3[] points =
        {
            new(0, 0, 0), new(20, 0, 0), new(20, 0, 20), new(0, 0, 20)
        };
        [SerializeField] private float[] radii = { 4, 4, 4, 4 };
        [Tooltip("A loop, or open at both ends so it can plug into a junction chamber.")]
        [SerializeField] private bool closed = true;
        [SerializeField, Range(4, 48)] private int stepsPerSegment = 20;
        [SerializeField, Range(8, 64)] private int ringSides = 32;

        [Header("Current")]
        [Tooltip("Flow speed in m/s where the radius equals Reference Radius.")]
        [SerializeField] private float baseFlowSpeed = 2.5f;
        [SerializeField] private float referenceRadius = 4f;
        [SerializeField] private float maxFlowSpeed = 7f;
        [Tooltip("How much slower the fluid is at the wall than on the centre line (0 = same, 1 = still at the wall).")]
        [SerializeField, Range(0f, 1f)] private float wallSlowdown = 0.6f;
        [Tooltip("How fast the current carries things in from the wall towards the middle, m/s: keeps a drifting swimmer off the outside of a bend.")]
        [SerializeField] private float centring;

        private Mesh mesh;

        public TubePath Path { get; private set; }
        public float FlowMultiplier { get; set; } = 1f;

        public void Configure(Vector3[] newPoints, float[] newRadii, bool loop = true)
        {
            points = newPoints;
            radii = newRadii;
            closed = loop;
            Build();
        }

        /// <summary>Settings for the current; the defaults suit a medium vessel.</summary>
        public void ConfigureFlow(float baseSpeed, float maxSpeed, float inward = 0f)
        {
            baseFlowSpeed = baseSpeed;
            maxFlowSpeed = maxSpeed;
            centring = inward;
        }

        /// <summary>A red blood cell this far out from the centre line drifts this fast (slower near the wall).</summary>
        public float RideSpeed(TubePath.Sample at, float radialOffset) =>
            FlowSpeedAt(at.Radius) * (1f - 0.6f * radialOffset * radialOffset) * FlowMultiplier;

        /// <summary>Speed on the centre line for a given tube radius.</summary>
        public float FlowSpeedAt(float radius)
        {
            float r = Mathf.Max(0.1f, radius);
            return Mathf.Min(maxFlowSpeed, baseFlowSpeed * (referenceRadius * referenceRadius) / (r * r));
        }

        public bool TrySample(Vector3 position, out Vector3 flow)
        {
            flow = Vector3.zero;
            if (Path == null) return false;
            TubePath.Sample s = Path.Nearest(position);
            float off = Vector3.Distance(position, s.Position) / s.Radius;
            if (off > 1.25f) return false;
            // Out of an open vessel's mouth: the junction it opens into decides what the fluid does there.
            if (Path.BeyondEnds(position, s) > 0.25f) return false;
            float profile = 1f - wallSlowdown * Mathf.Clamp01(off * off);
            flow = s.Tangent * (FlowSpeedAt(s.Radius) * profile * FlowMultiplier);
            if (centring > 0f) flow += (s.Position - position) / s.Radius * centring;
            return true;
        }

        private void OnEnable()
        {
            Build();
            FlowField.Register(this);
        }

        private void OnDisable() => FlowField.Unregister(this);

        private void OnDestroy()
        {
            if (mesh == null) return;
            if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh);
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            // Rebuilding inside OnValidate is not allowed to touch the collider, so defer it.
            UnityEditor.EditorApplication.delayCall += () => { if (this != null && isActiveAndEnabled) Build(); };
        }
#endif

        public void Build()
        {
            if (points == null || radii == null || points.Length < (closed ? 3 : 2) || radii.Length != points.Length) return;

            var world = new Vector3[points.Length];
            var worldR = new float[radii.Length];
            float scale = transform.lossyScale.x;
            for (int i = 0; i < points.Length; i++)
            {
                world[i] = transform.TransformPoint(points[i]);
                worldR[i] = radii[i] * scale;
            }
            Path = new TubePath(world, worldR, stepsPerSegment, closed);

            if (mesh == null)
            {
                mesh = new Mesh { name = "Tube (generated)", hideFlags = HideFlags.DontSave };
                mesh.indexFormat = IndexFormat.UInt32;
            }
            BuildMesh(mesh, Path, ringSides, transform);

            GetComponent<MeshFilter>().sharedMesh = mesh;
            var col = GetComponent<MeshCollider>();
            col.sharedMesh = null;
            col.sharedMesh = mesh;
            var mr = GetComponent<MeshRenderer>();
            mr.shadowCastingMode = ShadowCastingMode.Off; // let the light reach inside
        }

        private static void BuildMesh(Mesh m, TubePath path, int sides, Transform space)
        {
            int rings = path.Samples.Count;
            int stride = sides + 1;
            // A loop repeats its first ring at the end to close the seam; an open tube just stops at its last ring.
            int ringRows = path.Closed ? rings + 1 : rings;
            int quadRows = ringRows - 1;
            var verts = new Vector3[ringRows * stride];
            var norms = new Vector3[verts.Length];
            var uvs = new Vector2[verts.Length];
            var tris = new int[quadRows * sides * 6];

            for (int r = 0; r < ringRows; r++)
            {
                TubePath.Sample s = path.Samples[r % rings];
                float v = (r == rings ? path.Length : s.Distance) / (2f * Mathf.PI * 4f);
                for (int k = 0; k <= sides; k++)
                {
                    float a = k / (float)sides * Mathf.PI * 2f;
                    Vector3 dir = s.Normal * Mathf.Cos(a) + s.Binormal * Mathf.Sin(a);
                    int idx = r * stride + k;
                    verts[idx] = space.InverseTransformPoint(s.Position + dir * s.Radius);
                    norms[idx] = space.InverseTransformDirection(-dir);
                    uvs[idx] = new Vector2(k / (float)sides, v);
                }
            }

            int t = 0;
            for (int r = 0; r < quadRows; r++)
            for (int k = 0; k < sides; k++)
            {
                int a = r * stride + k, b = a + 1, c = a + stride, d = c + 1;
                // Unity's front face is the one whose Cross(b - a, c - a) faces the viewer.
                // Going round the ring is +binormal, along the path is +tangent, and binormal x tangent
                // points outward, so this order makes every face point inward, at the swimmer.
                tris[t++] = a; tris[t++] = c; tris[t++] = b;
                tris[t++] = b; tris[t++] = c; tris[t++] = d;
            }

            m.Clear();
            m.vertices = verts;
            m.normals = norms;
            m.uv = uvs;
            m.triangles = tris;
            m.RecalculateBounds();
        }

        private void OnDrawGizmosSelected()
        {
            if (Path == null) return;
            Gizmos.color = Color.cyan;
            for (int i = 0; i < Path.Samples.Count; i += 4)
            {
                var s = Path.Samples[i];
                Gizmos.DrawLine(s.Position, s.Position + s.Tangent * FlowSpeedAt(s.Radius));
            }
        }
    }
}
