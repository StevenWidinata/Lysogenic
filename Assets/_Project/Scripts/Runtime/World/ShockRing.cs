using System;
using System.Collections.Generic;
using Lysogenic.Immune;
using Lysogenic.Movement;
using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>
    /// The dust keeper's slam (Phase 17.3, decided 2026-12-10, GDD 6.12): a shock ring that runs along a round room's
    /// wall from where it was hit to the far side. Before the hit, the wall glows where it'll land. Anyone crawling in
    /// the ring's band loses a plate (swimmers are safe: swim off the wall in time), and every colony it passes shrinks
    /// a size (a seedling is wiped out). Each is hit once a slam. Drawn as a band on the wall, rebuilt each frame.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class ShockRing : MonoBehaviour
    {
        private const int Segments = 64;
        /// <summary>How far the ring and the glow sit in from the wall, m (so they don't flicker against it).</summary>
        private const float Inset = 0.35f;
        /// <summary>The glow where it'll hit, in degrees of wall.</summary>
        private const float MarkAngle = 9f;

        [SerializeField] private Vector3 centre;
        [SerializeField] private float radius = 18f;
        [SerializeField] private float push = 3f;

        private Mesh mesh;
        private MeshRenderer view;
        private Vector3 from = Vector3.up;
        private string by = "the slam";
        private float runFor = -1f, warnFor = -1f;
        private readonly HashSet<UnityEngine.Object> hit = new();
        private readonly List<Colony> inBand = new();
        private readonly List<Vector3> verts = new();
        private readonly List<int> tris = new();

        /// <summary>A slam's ring is running.</summary>
        public bool Running => runFor >= 0f;
        /// <summary>The wall is glowing where a slam is about to land.</summary>
        public bool Warning => warnFor >= 0f;
        /// <summary>Degrees from where it hit to the ring's front (0 to 180).</summary>
        public float Front => Running ? DustKeeperMath.RingFront(runFor) : 0f;
        /// <summary>Where on the wall it hit (or will), as a direction from the room's centre.</summary>
        public Vector3 From => from;
        public Vector3 Centre => centre;
        public float Radius => radius;

        /// <summary>The ring knocked plates off the player.</summary>
        public static event Action<ShockRing> HitPlayer;

        public void Configure(Vector3 roomCentre, float roomRadius)
        {
            centre = roomCentre;
            radius = roomRadius;
        }

        private void Awake()
        {
            view = GetComponent<MeshRenderer>();
            mesh = new Mesh { name = "Shock Ring" };
            mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = mesh;
            view.enabled = false;
        }

        private void OnDisable() => Stop();

        /// <summary>The wall glows where a slam will land, in <paramref name="direction"/> from the centre.</summary>
        public void Warn(Vector3 direction)
        {
            from = Dir(direction);
            runFor = -1f;
            warnFor = 0f;
        }

        /// <summary>The slam lands: the ring starts where it hit and runs across the room.</summary>
        public void Run(Vector3 direction, string source)
        {
            from = Dir(direction);
            by = source;
            warnFor = -1f;
            runFor = 0f;
            hit.Clear();
            Sweep();
        }

        public void Stop()
        {
            runFor = warnFor = -1f;
            if (view != null) view.enabled = false;
        }

        /// <summary>Degrees around the wall from where it hit to <paramref name="at"/>.</summary>
        public float AngleTo(Vector3 at)
        {
            Vector3 d = at - centre;
            return d.sqrMagnitude < 1e-6f ? 0f : Vector3.Angle(from, d);
        }

        private Vector3 Dir(Vector3 d) => d.sqrMagnitude > 1e-6f ? d.normalized : Vector3.up;

        private void Update()
        {
            float dt = Time.deltaTime;
            if (Running)
            {
                runFor += dt;
                Sweep();
                if (runFor >= DustKeeperMath.RingTime) { Stop(); return; }
                Draw(Mathf.Max(0f, Front - DustKeeperMath.RingBand), Front);
            }
            else if (Warning)
            {
                warnFor += dt;
                // A glow that swells as the hit gets closer.
                float k = Mathf.Clamp01(warnFor / DustKeeperMath.SlamWarn);
                Draw(0f, MarkAngle * (0.5f + 0.5f * k));
            }
            else if (view.enabled) view.enabled = false;
        }

        /// <summary>Hit whatever is in the band now and hasn't been hit this slam.</summary>
        private void Sweep()
        {
            float front = Front;
            ImmuneTarget player = ImmuneTarget.Current;
            if (player != null && !hit.Contains(player) && Crawling(player) && InRoom(player.transform.position)
                && DustKeeperMath.InRing(AngleTo(player.transform.position), front))
            {
                hit.Add(player);
                Vector3 wall = centre + (player.transform.position - centre).normalized * (radius + 2f);
                if (player.Strike(DustKeeperMath.SlamPlates, by, wall, push)) HitPlayer?.Invoke(this);
            }

            inBand.Clear();
            foreach (Colony c in Colony.All)
                if (c != null && !hit.Contains(c) && InRoom(c.transform.position) && DustKeeperMath.InRing(AngleTo(c.transform.position), front))
                    inBand.Add(c);
            // Shrinking can remove a colony, so not while going through the list.
            foreach (Colony c in inBand)
            {
                hit.Add(c);
                c.ScrapeDown(by);
            }
        }

        private bool InRoom(Vector3 at) => (at - centre).sqrMagnitude <= (radius + 1.5f) * (radius + 1.5f);

        private static bool Crawling(ImmuneTarget player)
        {
            var swim = player.GetComponent<SwimController>();
            return swim != null && swim.IsCrawling && !player.IsHidden && !player.IsSwallowed;
        }

        /// <summary>A band on the wall from <paramref name="a0"/> to <paramref name="a1"/> degrees from where it hit, both faces.</summary>
        private void Draw(float a0, float a1)
        {
            view.enabled = true;
            verts.Clear();
            tris.Clear();
            Vector3 n = from;
            Vector3 u = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            Vector3 v = Vector3.Cross(n, u);
            float r = radius - Inset;
            float t0 = a0 * Mathf.Deg2Rad, t1 = Mathf.Max(a0 + 0.5f, a1) * Mathf.Deg2Rad;
            for (int i = 0; i <= Segments; i++)
            {
                float b = i / (float)Segments * Mathf.PI * 2f;
                Vector3 around = u * Mathf.Cos(b) + v * Mathf.Sin(b);
                verts.Add(transform.InverseTransformPoint(centre + (n * Mathf.Cos(t0) + around * Mathf.Sin(t0)) * r));
                verts.Add(transform.InverseTransformPoint(centre + (n * Mathf.Cos(t1) + around * Mathf.Sin(t1)) * r));
            }
            for (int i = 0; i < Segments; i++)
            {
                int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
                tris.Add(a); tris.Add(b); tris.Add(c);
                tris.Add(c); tris.Add(b); tris.Add(d);
                // The back face, so it shows from either side.
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(c); tris.Add(d); tris.Add(b);
            }
            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
        }
    }
}
