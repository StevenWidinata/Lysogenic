using System;
using System.Collections.Generic;
using Lysogenic.Body;
using Lysogenic.Movement;
using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>
    /// One of the heart's four valves (Phase 25.1): leaflets across a vessel that open on the beat, and a rhythm puzzle.
    /// Open, the blood goes through and takes you with it. Shut, it's solid and its backwash holds you off, so you wait
    /// close by and go as it opens. Come at it too late and it throws you back; be halfway through and it carries you on.
    /// The two into the ventricles pull hard, so swimming with the blood is enough. The two out of them hold you off
    /// about as far as a dash reaches, and are shut again before anyone could swim it: those need the dash, on the beat. The current only goes one way, but gripping the wall beats
    /// it, as everywhere else: a patient crawler can step through in either direction.
    /// A ring of light grows from the middle to the rim while it's shut and gets there as it opens, so the beat can be
    /// seen as well as heard. The blood flows along this object's forward axis.
    /// </summary>
    [ExecuteAlways]
    public sealed class HeartValve : MonoBehaviour, IFlowSource
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly List<HeartValve> Valves = new();
        private static readonly Dictionary<int, Mesh> LeafletMeshes = new();
        private static Mesh ringMesh;

        [SerializeField] private ValveKind kind;
        [Tooltip("Radius of the vessel it closes, m.")]
        [SerializeField] private float radius = 4f;
        [Tooltip("The solid disc that blocks the way while it's shut.")]
        [SerializeField] private Collider door;
        [SerializeField] private Transform[] leaflets = Array.Empty<Transform>();
        [SerializeField] private Renderer ring;

        [Header("The blood")]
        [Tooltip("Speed it pulls you through at while open, m/s.")]
        [SerializeField] private float pull = 3f;
        [Tooltip("How far on either side of it that reaches, m.")]
        [SerializeField] private float pullReach = 6.5f;
        [Tooltip("Speed it pushes you off at while shut, right at the valve, m/s.")]
        [SerializeField] private float push = 20f;
        [Tooltip("How far in front of it that reaches, m. Short and strong: you can lean on it to wait in the right place.")]
        [SerializeField] private float pushReach = 3f;

        [Header("Too late")]
        [Tooltip("Closer than this as it shuts, you're thrown back, m.")]
        [SerializeField] private float throwReach = 1.5f;
        [Tooltip("Rushing at it as it shuts, you're thrown back from this far off, m.")]
        [SerializeField] private float rushReach = 3.5f;
        [Tooltip("What counts as rushing, m/s towards it: more than the blood gives someone just waiting.")]
        [SerializeField] private float rushSpeed = 6f;
        [SerializeField] private float throwSpeed = 9f;
        [Tooltip("Caught in the opening as it shuts and at least this far through, you're carried on instead, m.")]
        [SerializeField] private float carryFrom = 0.1f;
        [Tooltip("The same in a dash: anywhere in the opening will do, m.")]
        [SerializeField] private float carryDashFrom = -0.75f;
        [SerializeField] private float carrySpeed = 12f;

        [Header("Look")]
        [SerializeField] private float openAngle = 74f;
        [SerializeField] private Color waiting = new(1f, 0.6f, 0.22f, 0.7f);
        [SerializeField] private Color go = new(1f, 0.88f, 0.42f, 1f);

        private const float DoorHalf = 0.2f, BodyRadius = 0.45f;
        /// <summary>A level 1 virus's top speed, m/s.</summary>
        private const float PlainSpeed = 5.5f;

        private MaterialPropertyBlock block;
        private SwimController swimmer;
        private bool wasOpen, shutting;
        private float shutAt, lastAlong;
        private bool near;
        private float held = -1f;
        /// <summary>How much harder and farther it holds you off than it would a plain virus.</summary>
        private float firmer = 1f, farther = 1f;

        /// <summary>Every valve in the zone that's loaded.</summary>
        public static IReadOnlyList<HeartValve> All => Valves;
        /// <summary>Times you've gone through a valve (with the blood), and through an outlet, since the zone loaded.</summary>
        public static int Passed { get; private set; }
        public static int PassedOutlets { get; private set; }
        /// <summary>Times a valve has thrown you back since the zone loaded.</summary>
        public static int Missed { get; private set; }

        public ValveKind Kind => kind;
        public float Radius => radius;
        /// <summary>0 shut, 1 wide open.</summary>
        public float Openness { get; private set; }
        /// <summary>0 just shut, 1 about to open or open.</summary>
        public float Wait { get; private set; }
        public bool IsOpen => Openness > 0f;
        /// <summary>The finale has it shut until its count is up (25.4), whatever the beat says.</summary>
        public bool IsHeld => held >= 0f;
        /// <summary>The disc is solid right now.</summary>
        public bool IsSolid => door != null && door.enabled;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Valves.Clear();
            ResetCounts();
        }

        /// <summary>A fresh visit: forget the passes and misses.</summary>
        public static void ResetCounts() => Passed = PassedOutlets = Missed = 0;

        public void Configure(ValveKind valveKind, float vesselRadius, Collider solid, Transform[] flaps, Renderer light)
        {
            kind = valveKind;
            if (kind == ValveKind.Inlet)
            {
                // The forgiving ones: swim with the blood and you're through.
                pull = 18f;
                push = 10f;
                pushReach = 6.5f;
                throwReach = rushReach = 1f;
                carryFrom = -0.6f;
            }
            radius = vesselRadius;
            door = solid;
            leaflets = flaps;
            ring = light;
            Shapes();
        }

        private void OnEnable()
        {
            Shapes();
            if (!Application.isPlaying) return;
            Valves.Add(this);
            FlowField.Register(this);
            Read();
            wasOpen = IsOpen;
            if (door != null) door.enabled = !wasOpen;
            Pose();
        }

        private void OnDisable()
        {
            Valves.Remove(this);
            FlowField.Unregister(this);
        }

        /// <summary>Metres past the valve along the blood's way: negative in front of it.</summary>
        public float Along(Vector3 position) => Vector3.Dot(position - transform.position, transform.forward);

        /// <summary>Metres out from the vessel's middle.</summary>
        public float Aside(Vector3 position)
        {
            Vector3 off = position - transform.position;
            return (off - transform.forward * Vector3.Dot(off, transform.forward)).magnitude;
        }

        /// <summary>Keep it shut; the ring of light shows <paramref name="progress"/> (0 to 1) of the count instead of the beat.</summary>
        public void Hold(float progress)
        {
            held = Mathf.Clamp01(progress);
            // At once, even halfway through an opening.
            Openness = 0f;
        }

        /// <summary>Back to opening on the beat.</summary>
        public void LetOpen() => held = -1f;

        // ---- The blood ----

        public bool TrySample(Vector3 position, out Vector3 flow)
        {
            flow = Vector3.zero;
            float along = Along(position);
            if (Mathf.Abs(along) > pullReach) return false;
            // In front of it the reach widens into the chamber, so you're caught on the way in.
            float wide = radius + Mathf.Max(0f, -along - 3f) * 0.6f;
            float aside = Aside(position) / wide;
            if (aside > 1f) return false;
            float across = 1f - 0.3f * aside * aside;
            float speed = IsOpen
                ? pull * Openness * ValveMath.Pull(along, pullReach)
                // Past a shut valve the blood drifts on, so you don't hang behind it.
                : along < 0f ? -push * firmer * ValveMath.Backwash(-along, pushReach * farther) : 3f * ValveMath.Backwash(along, pullReach);
            flow = transform.forward * (speed * across);
            return true;
        }

        private void Read()
        {
            if (IsHeld)
            {
                Openness = 0f;
                Wait = held;
                return;
            }
            BodyRhythm body = BodyRhythm.Current;
            if (body == null || body.Still)
            {
                Openness = 0f;
                Wait = 0f;
                return;
            }
            Openness = ValveMath.Openness(kind, body.HeartPhaseNow, body.DubAt, body.HeartRate);
            Wait = ValveMath.Wait(kind, body.HeartPhaseNow, body.DubAt, body.HeartRate);
        }

        private void FixedUpdate()
        {
            if (!Application.isPlaying) return;
            Read();
            SwimController you = You();
            if (you != null)
            {
                Watch(you);
                // The faster you swim, the firmer it holds you off: a quick germ has to time it like any other.
                float fast = kind == ValveKind.Outlet ? Mathf.Max(1f, you.TopSpeed / PlainSpeed) : 1f;
                firmer = fast;
                farther = 1f + 0.2f * (fast - 1f);
            }
            else near = false;

            bool open = IsOpen;
            if (open && !wasOpen)
            {
                shutting = false;
                if (door != null) door.enabled = false;
            }
            else if (!open && wasOpen) Shut(you);
            wasOpen = open;
            if (shutting) CloseDoor(you);
        }

        private SwimController You()
        {
            if (swimmer == null)
            {
                GameObject p = GameObject.FindWithTag("Player");
                if (p != null) swimmer = p.GetComponent<SwimController>();
            }
            return swimmer != null && swimmer.isActiveAndEnabled ? swimmer : null;
        }

        /// <summary>Count you through as you cross the middle.</summary>
        private void Watch(SwimController you)
        {
            Vector3 at = you.transform.position;
            float along = Along(at);
            bool here = Mathf.Abs(along) < pullReach && Aside(at) < radius * 1.1f;
            if (here && near && lastAlong < 0f && along >= 0f)
            {
                Passed++;
                if (kind == ValveKind.Outlet) PassedOutlets++;
            }
            near = here;
            lastAlong = along;
        }

        /// <summary>It shuts: whoever's in the way goes one way or the other.</summary>
        private void Shut(SwimController you)
        {
            shutting = true;
            shutAt = Time.time;
            if (you == null || you.IsHeld || you.Riding != null) return;
            Vector3 at = you.transform.position;
            if (Aside(at) > radius) return;
            float along = Along(at);
            if (InDoorway(along))
            {
                float going = Vector3.Dot(you.Velocity, transform.forward);
                // Gripping the wall, you go on the way you were crawling, against the blood too.
                if (you.IsCrawling && Mathf.Abs(going) > 0.5f) you.Burst(transform.forward * (Mathf.Sign(going) * carrySpeed), 0.12f);
                else if (along >= (you.IsBursting ? carryDashFrom : carryFrom)) you.Burst(transform.forward * carrySpeed, 0.15f);
                else ThrowBack(you);
            }
            // A crawler's grip holds; a swimmer right in front of it, or rushing at it too late, gets the slap.
            else if (along < 0f && !you.IsCrawling)
            {
                bool rushing = Vector3.Dot(you.Velocity, transform.forward) > rushSpeed;
                if (-along < (rushing ? rushReach : throwReach)) ThrowBack(you);
            }
        }

        private void ThrowBack(SwimController you)
        {
            if (you.Burst(-transform.forward * throwSpeed, 0.12f)) Missed++;
        }

        private static bool InDoorway(float along) => Mathf.Abs(along) < DoorHalf + BodyRadius + 0.05f;

        /// <summary>Make it solid once nobody is in the opening (or they've had long enough to leave).</summary>
        private void CloseDoor(SwimController you)
        {
            bool blocked = you != null && Aside(you.transform.position) < radius && InDoorway(Along(you.transform.position));
            if (blocked && Time.time - shutAt < 0.25f) return;
            shutting = false;
            if (door != null) door.enabled = true;
        }

        // ---- How it looks ----

        private void Update()
        {
            if (Application.isPlaying) Pose();
        }

        private void Pose()
        {
            foreach (Transform leaf in leaflets)
            {
                if (leaf == null) continue;
                Vector3 outward = Vector3.ProjectOnPlane(leaf.localPosition, Vector3.forward).normalized;
                leaf.localRotation = Quaternion.LookRotation(Vector3.forward, -outward) * Quaternion.Euler(openAngle * Openness, 0f, 0f);
            }
            if (ring == null) return;
            ring.transform.localScale = Vector3.one * (radius * Mathf.Lerp(0.12f, 0.94f, Wait));
            block ??= new MaterialPropertyBlock();
            block.SetColor(BaseColor, IsOpen ? go : Color.Lerp(waiting, go, Wait * Wait * 0.6f));
            ring.SetPropertyBlock(block);
        }

        /// <summary>Give the leaflets and the ring their meshes (made here, so nothing is saved in the scene).</summary>
        private void Shapes()
        {
            foreach (Transform leaf in leaflets)
                if (leaf != null) leaf.GetComponent<MeshFilter>().sharedMesh = LeafletMesh(leaflets.Length);
            if (ring != null) ring.GetComponent<MeshFilter>().sharedMesh = RingMesh();
        }

        /// <summary>
        /// One slice of a round valve of radius 1, cut in <paramref name="count"/>: hinged at the middle of its rim
        /// (the origin), +Y towards the valve's middle, bellying back against the blood it holds. Both faces. The second
        /// submesh is its two free edges, which get a pale material so the seams between the leaflets show.
        /// </summary>
        public static Mesh LeafletMesh(int count)
        {
            count = Mathf.Max(2, count);
            if (LeafletMeshes.TryGetValue(count, out Mesh made) && made != null) return made;
            const int around = 12, inward = 5;
            const float edge = 0.09f;
            const float belly = 0.13f;
            float half = Mathf.PI / count;
            int side = (around + 1) * (inward + 1);
            var v = new Vector3[side * 2];
            for (int i = 0; i <= inward; i++)
            for (int a = 0; a <= around; a++)
            {
                float r = 1f - i / (float)inward;
                // The first and last columns are the free edges: narrow, and next to each other when it's shut.
                float across = a == 0 ? -1f : a == around ? 1f : Mathf.Lerp(-1f + edge, 1f - edge, (a - 1) / (float)(around - 2));
                float phi = half * across;
                float sag = -belly * Mathf.Sin(Mathf.PI * r) * Mathf.Cos(phi / half * Mathf.PI * 0.5f);
                int at = i * (around + 1) + a;
                v[at] = v[at + side] = new Vector3(r * Mathf.Sin(phi), 1f - r * Mathf.Cos(phi), sag);
            }
            var sheet = new List<int>(around * inward * 12);
            var edges = new List<int>(inward * 24);
            for (int i = 0; i < inward; i++)
            for (int a = 0; a < around; a++)
            {
                int p = i * (around + 1) + a, q = p + 1, s = p + around + 1, u = s + 1;
                List<int> t = a == 0 || a == around - 1 ? edges : sheet;
                t.AddRange(new[] { p, s, q, q, s, u });
                t.AddRange(new[] { p + side, q + side, s + side, q + side, u + side, s + side });
            }
            var m = new Mesh { name = $"Valve Leaflet 1/{count}", hideFlags = HideFlags.DontSave, vertices = v, subMeshCount = 2 };
            m.SetTriangles(sheet, 0);
            m.SetTriangles(edges, 1);
            m.RecalculateNormals();
            m.RecalculateBounds();
            LeafletMeshes[count] = m;
            return m;
        }

        /// <summary>A flat band just inside radius 1, both faces.</summary>
        private static Mesh RingMesh()
        {
            if (ringMesh != null) return ringMesh;
            const int sides = 48;
            const float inner = 0.87f;
            var v = new Vector3[(sides + 1) * 2];
            var t = new int[sides * 12];
            for (int i = 0; i <= sides; i++)
            {
                float a = i / (float)sides * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                v[i * 2] = d * inner;
                v[i * 2 + 1] = d;
                if (i == sides) break;
                int p = i * 2, k = i * 12;
                t[k] = p; t[k + 1] = p + 2; t[k + 2] = p + 1;
                t[k + 3] = p + 1; t[k + 4] = p + 2; t[k + 5] = p + 3;
                t[k + 6] = p; t[k + 7] = p + 1; t[k + 8] = p + 2;
                t[k + 9] = p + 1; t[k + 10] = p + 3; t[k + 11] = p + 2;
            }
            ringMesh = new Mesh { name = "Valve Ring", hideFlags = HideFlags.DontSave, vertices = v, triangles = t };
            ringMesh.RecalculateNormals();
            ringMesh.RecalculateBounds();
            return ringMesh;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(transform.position - transform.forward * pushReach, transform.position + transform.forward * pullReach);
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
