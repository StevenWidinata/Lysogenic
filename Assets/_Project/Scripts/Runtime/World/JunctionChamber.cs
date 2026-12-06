using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lysogenic.World
{
    /// <summary>
    /// A round chamber where vessels meet: an inward-facing sphere you can crawl on, with an opening for each vessel
    /// (or gate stub) plugged into it. Inside, the blood drifts from the openings it comes in by to the ones it
    /// leaves by, slower than in the vessels, so a junction is a place to catch your breath and pick a way.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
    public sealed class JunctionChamber : MonoBehaviour, IFlowSource, IScalableFlow
    {
        public enum PortFlow { None, In, Out }

        [Serializable]
        public struct Port
        {
            [Tooltip("Direction from the centre, in local space.")]
            public Vector3 direction;
            [Tooltip("Radius of the vessel plugged in here.")]
            public float vesselRadius;
            public PortFlow flow;
        }

        [SerializeField] private float radius = 12f;
        [SerializeField] private Port[] ports = Array.Empty<Port>();
        [SerializeField, Range(16, 160)] private int longitudeSteps = 96;
        [SerializeField, Range(8, 120)] private int latitudeSteps = 64;
        [Tooltip("Drift speed inside the chamber, m/s.")]
        [SerializeField] private float driftSpeed = 1.6f;

        private Mesh mesh;

        public float Radius => radius * transform.lossyScale.x;
        public float FlowMultiplier { get; set; } = 1f;
        public IReadOnlyList<Port> Ports => ports;

        public void Configure(float chamberRadius, Port[] chamberPorts, float drift)
        {
            radius = chamberRadius;
            ports = chamberPorts ?? Array.Empty<Port>();
            driftSpeed = drift;
            Build();
        }

        /// <summary>
        /// Where a vessel of this radius should end so its wall pierces the sphere all the way round, leaving no gap
        /// between the vessel and the edge of the opening.
        /// </summary>
        public static float MouthDistance(float chamberRadius, float vesselRadius) =>
            Mathf.Sqrt(Mathf.Max(0f, chamberRadius * chamberRadius - vesselRadius * vesselRadius)) - 0.6f;

        /// <summary>The world point at the middle of a port's opening, on the sphere.</summary>
        public Vector3 PortPoint(int index) => transform.position + transform.TransformDirection(ports[index].direction.normalized) * Radius;

        public bool TrySample(Vector3 position, out Vector3 flow)
        {
            flow = Vector3.zero;
            Vector3 c = transform.position;
            float r = Radius;
            if ((position - c).sqrMagnitude > r * r) return false;
            for (int i = 0; i < ports.Length; i++)
            {
                if (ports[i].flow == PortFlow.None) continue;
                Vector3 at = PortPoint(i);
                Vector3 to = at - position;
                float d = to.magnitude;
                if (d < 1e-3f) continue;
                // Near an opening its pull (or push) dominates; across the middle they blend.
                float w = 1f / (1f + d * d / (r * r * 0.35f));
                Vector3 dir = to / d;
                flow += (ports[i].flow == PortFlow.Out ? dir : -dir) * w;
            }
            if (flow.sqrMagnitude > 1f) flow.Normalize();
            flow *= driftSpeed * FlowMultiplier;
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

        public void Build()
        {
            if (mesh == null)
            {
                mesh = new Mesh { name = "Junction (generated)", hideFlags = HideFlags.DontSave };
                mesh.indexFormat = IndexFormat.UInt32;
            }
            BuildMesh(mesh, radius, ports, longitudeSteps, latitudeSteps);
            GetComponent<MeshFilter>().sharedMesh = mesh;
            var col = GetComponent<MeshCollider>();
            col.sharedMesh = null;
            col.sharedMesh = mesh;
            GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>
        /// A UV sphere facing inward. A triangle is left out only when all three corners sit inside a port's vessel,
        /// so what's left of the edge is a small lip inside the vessel rather than a gap beside it.
        /// </summary>
        public static void BuildMesh(Mesh m, float r, IReadOnlyList<Port> ports, int lon, int lat)
        {
            int stride = lon + 1;
            var verts = new Vector3[(lat + 1) * stride];
            var norms = new Vector3[verts.Length];
            var uvs = new Vector2[verts.Length];
            for (int y = 0; y <= lat; y++)
            {
                float v = y / (float)lat;
                float theta = v * Mathf.PI;
                for (int x = 0; x <= lon; x++)
                {
                    float u = x / (float)lon;
                    float phi = u * Mathf.PI * 2f;
                    var dir = new Vector3(Mathf.Sin(theta) * Mathf.Cos(phi), Mathf.Cos(theta), Mathf.Sin(theta) * Mathf.Sin(phi));
                    int i = y * stride + x;
                    verts[i] = dir * r;
                    norms[i] = -dir;
                    uvs[i] = new Vector2(u * 6f, v * 3f);
                }
            }

            var inside = new bool[verts.Length];
            for (int i = 0; i < verts.Length; i++) inside[i] = InPort(verts[i], ports);

            var tris = new List<int>(lon * lat * 6);
            for (int y = 0; y < lat; y++)
            for (int x = 0; x < lon; x++)
            {
                int a = y * stride + x, b = a + 1, c = a + stride, d = c + 1;
                // Along x is east, along y is south, and east x south points outward; Unity's front face is the one
                // whose Cross(second - first, third - first) faces the viewer, so (a, c, b) faces the centre.
                if (!(inside[a] && inside[b] && inside[c])) { tris.Add(a); tris.Add(c); tris.Add(b); }
                if (!(inside[b] && inside[d] && inside[c])) { tris.Add(b); tris.Add(c); tris.Add(d); }
            }

            m.Clear();
            m.vertices = verts;
            m.normals = norms;
            m.uv = uvs;
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
        }

        /// <summary>Inside the cylinder of some port's vessel, on the port's side of the sphere.</summary>
        public static bool InPort(Vector3 localPoint, IReadOnlyList<Port> ports)
        {
            for (int i = 0; i < ports.Count; i++)
            {
                Vector3 axis = ports[i].direction.normalized;
                float along = Vector3.Dot(localPoint, axis);
                if (along <= 0f) continue;
                float side = (localPoint - axis * along).magnitude;
                if (side < ports[i].vesselRadius * 0.97f) return true;
            }
            return false;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            for (int i = 0; i < ports.Length; i++)
                Gizmos.DrawWireSphere(PortPoint(i), ports[i].vesselRadius * transform.lossyScale.x);
        }
    }
}
