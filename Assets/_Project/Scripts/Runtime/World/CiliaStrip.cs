using Lysogenic.Infection;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lysogenic.World
{
    /// <summary>
    /// A stripe of ciliated lining along an airway wall. Its hairs beat in waves that travel up towards the throat,
    /// sweeping anything near the wall back the way it came: swimmers feel it as a current close to the stripe, and
    /// anything crawling over it is dragged along (see <see cref="SweepAt"/>). The middle of the airway is clear.
    /// Draws its own ribbon on the wall, with stripes that run with the waves.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class CiliaStrip : MonoBehaviour, IFlowSource, IScanRegion
    {
        private static readonly List<CiliaStrip> All = new();
        private static readonly int BaseMapSt = Shader.PropertyToID("_BaseMap_ST");

        [SerializeField] private ProceduralTube airway;
        [Tooltip("The stripe runs between these distances along the airway.")]
        [SerializeField] private float fromDistance = 4f;
        [SerializeField] private float toDistance = 30f;
        [Tooltip("Centre of the stripe round the wall, in degrees (same frame as cells placed on the airway).")]
        [SerializeField] private float angle;
        [Tooltip("How far round the wall the stripe reaches, in degrees.")]
        [SerializeField] private float width = 70f;
        [Tooltip("Sweep at the top of a wave, m/s.")]
        [SerializeField] private float speed = 3.5f;
        [SerializeField] private float waveLength = 6f;
        [Tooltip("Waves per second passing a point.")]
        [SerializeField] private float waveRate = 0.7f;
        [Tooltip("Only this close to the wall (fraction of the radius from the centre line) feels it.")]
        [SerializeField, Range(0f, 1f)] private float reachFromWall = 0.55f;

        private Mesh mesh;
        private MaterialPropertyBlock block;

        public void Configure(ProceduralTube tube, float from, float to, float angleDegrees, float widthDegrees, float sweepSpeed)
        {
            airway = tube;
            fromDistance = from;
            toDistance = to;
            angle = angleDegrees;
            width = widthDegrees;
            speed = sweepSpeed;
            Build();
        }

        /// <summary>
        /// How strong the sweep is at a point along the airway, 0..1: a steady floor plus a crest that travels towards
        /// the start of the airway (the throat end) as time goes on.
        /// </summary>
        public static float Wave(float distance, float time, float waveLength, float waveRate)
        {
            float phase = distance / Mathf.Max(0.1f, waveLength) + time * waveRate;
            return 0.35f + 0.65f * Mathf.Max(0f, Mathf.Sin(phase * Mathf.PI * 2f));
        }

        /// <summary>Whether a point at this angle round the wall and this far out from the centre is on the stripe.</summary>
        public static bool OnStripe(float pointAngle, float radialFraction, float stripeAngle, float stripeWidth, float reach) =>
            radialFraction >= reach && Mathf.Abs(Mathf.DeltaAngle(pointAngle, stripeAngle)) <= stripeWidth * 0.5f;

        /// <summary>Total sweep from every stripe at a point, for crawlers (they grip the wall, so ordinary currents don't move them).</summary>
        public static Vector3 SweepAt(Vector3 position)
        {
            Vector3 sum = Vector3.zero;
            foreach (CiliaStrip c in All)
                if (c.TrySample(position, out Vector3 v)) sum += v;
            return sum;
        }

        public bool TrySample(Vector3 position, out Vector3 flow)
        {
            flow = Vector3.zero;
            if (airway == null || airway.Path == null) return false;
            TubePath.Sample s = airway.Path.Nearest(position);
            if (s.Distance < fromDistance || s.Distance > toDistance) return false;
            Vector3 off = position - s.Position;
            float radial = off.magnitude / s.Radius;
            if (radial > 1.25f) return false;
            float pointAngle = Mathf.Atan2(Vector3.Dot(off, s.Binormal), Vector3.Dot(off, s.Normal)) * Mathf.Rad2Deg;
            if (!OnStripe(pointAngle, radial, angle, width, reachFromWall)) return false;
            // Back towards the start of the airway, which is always the throat end.
            flow = -s.Tangent * (speed * Wave(s.Distance, Time.time, waveLength, waveRate));
            return true;
        }

        public string ScanName => "Cilia";
        public EncyclopediaEntry Entry => NotebookCatalog.EntryFor(NotebookCatalog.Cilia);

        /// <summary>A point on the wall in the middle of the stripe, <paramref name="along01"/> of the way along it.</summary>
        public Vector3 WallPoint(float along01)
        {
            TubePath.Sample s = airway.Path.Evaluate(Mathf.Lerp(fromDistance, toDistance, along01));
            float a = angle * Mathf.Deg2Rad;
            return s.Position + (s.Normal * Mathf.Cos(a) + s.Binormal * Mathf.Sin(a)) * s.Radius;
        }

        /// <summary>Whether a point on (or near) the airway wall is on this stripe, for scanning it.</summary>
        public bool Covers(Vector3 point)
        {
            if (airway == null || airway.Path == null) return false;
            TubePath.Sample s = airway.Path.Nearest(point);
            if (s.Distance < fromDistance || s.Distance > toDistance) return false;
            Vector3 off = point - s.Position;
            float radial = off.magnitude / s.Radius;
            if (radial < 0.75f || radial > 1.25f) return false;
            float pointAngle = Mathf.Atan2(Vector3.Dot(off, s.Binormal), Vector3.Dot(off, s.Normal)) * Mathf.Rad2Deg;
            return Mathf.Abs(Mathf.DeltaAngle(pointAngle, angle)) <= width * 0.5f;
        }

        private void OnEnable()
        {
            All.Add(this);
            NotebookScanTarget.AddRegion(this);
            FlowField.Register(this);
            Build();
        }

        private void OnDisable()
        {
            All.Remove(this);
            NotebookScanTarget.RemoveRegion(this);
            FlowField.Unregister(this);
        }

        private void OnDestroy()
        {
            if (mesh == null) return;
            if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh);
        }

        private void Update()
        {
            // Run the ribbon's stripes up the airway in time with the waves.
            if (!Application.isPlaying) return;
            block ??= new MaterialPropertyBlock();
            var mr = GetComponent<MeshRenderer>();
            mr.GetPropertyBlock(block);
            float repeats = Mathf.Max(1f, (toDistance - fromDistance) / waveLength);
            block.SetVector(BaseMapSt, new Vector4(1f, repeats, 0f, Time.time * waveRate));
            mr.SetPropertyBlock(block);
        }

        public void Build()
        {
            if (airway == null) return;
            if (airway.Path == null) airway.Build();
            if (airway.Path == null) return;
            if (mesh == null) mesh = new Mesh { name = "Cilia (generated)", hideFlags = HideFlags.DontSave };

            const int across = 8;
            int along = Mathf.Max(2, Mathf.CeilToInt((toDistance - fromDistance) / 0.75f));
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var norms = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i <= along; i++)
            {
                float d = Mathf.Lerp(fromDistance, toDistance, i / (float)along);
                TubePath.Sample s = airway.Path.Evaluate(d);
                for (int k = 0; k <= across; k++)
                {
                    float a = (angle + (k / (float)across - 0.5f) * width) * Mathf.Deg2Rad;
                    Vector3 dir = s.Normal * Mathf.Cos(a) + s.Binormal * Mathf.Sin(a);
                    // Just off the wall, on the inside, so it never fights the wall for the same pixels.
                    verts.Add(transform.InverseTransformPoint(s.Position + dir * (s.Radius - 0.05f)));
                    norms.Add(transform.InverseTransformDirection(-dir));
                    uvs.Add(new Vector2(k / (float)across, (d - fromDistance) / Mathf.Max(0.1f, toDistance - fromDistance)));
                }
            }
            int stride = across + 1;
            for (int i = 0; i < along; i++)
            for (int k = 0; k < across; k++)
            {
                int a = i * stride + k, b = a + 1, c = a + stride, d = c + 1;
                // Same winding as the airway: faces point inward, at the swimmer.
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(b); tris.Add(c); tris.Add(d);
            }
            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            GetComponent<MeshFilter>().sharedMesh = mesh;
            GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
