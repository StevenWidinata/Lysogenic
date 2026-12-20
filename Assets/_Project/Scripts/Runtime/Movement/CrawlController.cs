using Lysogenic.Cameras;
using Lysogenic.Progression;
using Lysogenic.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lysogenic.Movement
{
    /// <summary>
    /// Sticks the virus to any <see cref="CrawlSurface"/>: floors, walls, ceilings, the inside of a vessel.
    /// Swimming takes over again when you spring off (Space), let go (Ctrl) or walk off into open water.
    /// You grab on automatically by steering into a surface while swimming.
    ///
    /// Sphere casts give rounded normals at outside edges, so walking over an edge wraps you around it
    /// smoothly; a forward cast tips you up onto walls you walk into.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(SwimController))]
    public sealed class CrawlController : MonoBehaviour, ICameraUpSource
    {
        private const float ProbeRadiusShare = 0.8f;

        [SerializeField] private CrawlSettings settings;
        [SerializeField] private Transform cameraTransform;

        private Rigidbody rb;
        private SwimController swimmer;
        private InputAction move, vertical;
        private float bodyRadius, probeRadius;
        private float lastVertical;
        private bool springQueued, letGoQueued;
        private float regrabAt, lostFor, strideDistance;
        private Vector3 lastAlong = Vector3.forward;
        private readonly RaycastHit[] hits = new RaycastHit[16];

        public CrawlSettings Settings => settings;
        public bool IsCrawling { get; private set; }
        /// <summary>The (smoothed) up direction of the surface you're on.</summary>
        public Vector3 SurfaceNormal { get; private set; } = Vector3.up;
        /// <summary>Steering direction along the surface, length 0 to 1.</summary>
        public Vector3 MoveDirection { get; private set; }
        /// <summary>0..1 position in the walk cycle, for the legs.</summary>
        public float StridePhase => StrideCount % 1f;
        /// <summary>Walk cycles taken in all.</summary>
        public float StrideCount => settings != null ? strideDistance / settings.strideLength : 0f;
        public float SurfaceSpeed { get; private set; }

        public Vector3 CameraUp => IsCrawling ? SurfaceNormal : Vector3.up;
        public float CameraUpSharpness => settings == null ? 3f
            : IsCrawling ? settings.cameraTurnSharpness : settings.cameraReturnSharpness;

        public void Configure(CrawlSettings crawlSettings, Transform cam)
        {
            settings = crawlSettings;
            cameraTransform = cam;
        }

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            swimmer = GetComponent<SwimController>();
            var sphere = GetComponent<SphereCollider>();
            Vector3 s = transform.lossyScale;
            bodyRadius = sphere != null ? sphere.radius * Mathf.Max(s.x, Mathf.Max(s.y, s.z)) : 0.45f;
            probeRadius = bodyRadius * ProbeRadiusShare;

            InputActionAsset actions = InputSystem.actions;
            move = actions.FindAction("Player/Move", true);
            vertical = actions.FindAction("Player/Vertical", true);
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        }

        /// <summary>Drop straight back to swimming with no push, e.g. for a teleport or a cutscene.</summary>
        public void ForceSwim() => StopCrawling(0f);

        /// <summary>Tests and scripted moments: grip the surface under you, facing <paramref name="normal"/>, at once.</summary>
        public void Grip(Vector3 normal)
        {
            IsCrawling = true;
            SurfaceNormal = normal.sqrMagnitude > 1e-6f ? normal.normalized : Vector3.up;
            lostFor = 0f;
            springQueued = letGoQueued = false;
        }

        private void Update()
        {
            float v = vertical.ReadValue<float>();
            if (IsCrawling)
            {
                if (v > 0.5f && lastVertical <= 0.5f) springQueued = true;
                if (v < -0.5f && lastVertical >= -0.5f) letGoQueued = true;
                Transform cam = cameraTransform != null ? cameraTransform : transform;
                MoveDirection = SurfaceMath.MoveOnSurface(cam.forward, cam.up, SurfaceNormal, move.ReadValue<Vector2>());
            }
            else MoveDirection = Vector3.zero;
            lastVertical = v;
        }

        private void FixedUpdate()
        {
            if (swimmer.Riding != null || swimmer.IsHeld)
            {
                if (IsCrawling) StopCrawling(0f);
                return;
            }
            if (IsCrawling) Crawl(Time.fixedDeltaTime);
            else TryGrab();
        }

        private void TryGrab()
        {
            if (Time.time < regrabAt || swimmer.IsBursting) return;
            Vector3 intent = swimmer.Intent;
            if (intent.sqrMagnitude < 0.04f) return;
            float reach = bodyRadius - probeRadius + settings.grabReach;
            if (!Probe(rb.position, intent.normalized, reach, out RaycastHit hit)) return;
            if (!SurfaceMath.WantsToGrab(intent, hit.normal, settings.grabMinDot)) return;

            IsCrawling = true;
            SurfaceNormal = hit.normal;
            lostFor = 0f;
            springQueued = letGoQueued = false;
            // Keep the sideways part of your speed so grabbing on mid-swim doesn't stop you dead.
            rb.linearVelocity = Vector3.ProjectOnPlane(rb.linearVelocity, hit.normal);
        }

        private void Crawl(float dt)
        {
            Vector3 n = SurfaceNormal;
            Vector3 pos = rb.position;

            if (springQueued || letGoQueued)
            {
                Vector3 along = Vector3.ProjectOnPlane(rb.linearVelocity, n);
                float push = springQueued ? settings.springSpeed * Genome.SpringSpeed : settings.letGoSpeed;
                StopCrawling(settings.regrabDelay);
                rb.linearVelocity = along + n * push;
                return;
            }

            Vector3 moveDir = MoveDirection;
            if (moveDir.sqrMagnitude > 0.01f) lastAlong = moveDir.normalized;

            // Sample the surface three ways and blend the normals, so inside corners turn smoothly
            // instead of flipping between floor and wall from one frame to the next.
            float downReach = 0.1f + bodyRadius - probeRadius + settings.hover + settings.probeReach;
            bool hasDown = Probe(pos + n * 0.1f, -n, downReach, out RaycastHit down);
            bool hasAhead = false, hasDownAhead = false;
            RaycastHit ahead = default, downAhead = default;
            if (moveDir.sqrMagnitude > 0.01f)
            {
                Vector3 dir = moveDir.normalized;
                hasAhead = Probe(pos, dir, bodyRadius - probeRadius + 0.45f, out ahead)
                           && Vector3.Angle(ahead.normal, n) > 25f;
                hasDownAhead = Probe(pos, (dir - n).normalized, downReach + 0.2f, out downAhead);
            }

            Vector3 targetNormal = Vector3.zero;
            if (hasDown) targetNormal += down.normal;
            if (hasDownAhead) targetNormal += downAhead.normal;
            if (hasAhead) targetNormal += ahead.normal * 1.5f;

            bool hasSupport = hasDown || hasDownAhead;
            Vector3 supportPoint = hasDown ? down.point : downAhead.point;

            // Walked past an outside edge: look back under ourselves for the face we just went over.
            if (!hasSupport && !hasAhead)
            {
                Vector3 origin = pos - n * (bodyRadius + 0.35f) + lastAlong * 0.3f;
                if (Probe(origin, -lastAlong, 1.5f, out RaycastHit wrap))
                {
                    targetNormal = wrap.normal;
                    supportPoint = wrap.point;
                    hasSupport = true;
                }
            }

            if (!hasSupport && !hasAhead)
            {
                lostFor += dt;
                if (lostFor > settings.loseSurfaceGrace) StopCrawling(0.1f);
                return;
            }
            lostFor = 0f;

            if (targetNormal.sqrMagnitude > 1e-4f)
            {
                float t = 1f - Mathf.Exp(-settings.surfaceTurnSharpness * dt);
                n = SurfaceMath.StepToward(n, targetNormal.normalized, t, lastAlong);
                SurfaceNormal = n;
            }

            Vector3 velocity = rb.linearVelocity;
            Vector3 tangent = Vector3.ProjectOnPlane(velocity, n);
            Vector3 want = Vector3.ProjectOnPlane(moveDir, n) * settings.crawlSpeed * swimmer.SpeedMultiplier * Genome.CrawlSpeed * Experience.SpeedFactor * PlayerSpecies.SpeedFactor;
            // Cilia drag whatever crawls over them, gripping or not.
            want += Vector3.ProjectOnPlane(CiliaStrip.SweepAt(pos), n) * Genome.CiliaDrag;
            float rate = moveDir.sqrMagnitude > 0.01f || want.sqrMagnitude > 0.01f ? settings.acceleration : settings.braking;
            tangent = Vector3.Lerp(tangent, want, 1f - Mathf.Exp(-rate * dt));

            // Hold the body a fixed gap from the surface point we're standing on.
            Vector3 stick = Vector3.zero;
            if (hasSupport)
            {
                Vector3 fromSurface = pos - supportPoint;
                float dist = fromSurface.magnitude;
                if (dist > 1e-4f)
                {
                    float gap = dist - bodyRadius - settings.hover;
                    stick = -fromSurface / dist * Mathf.Clamp(gap * settings.stickSharpness, -settings.maxStickSpeed, settings.maxStickSpeed);
                }
            }
            else stick = -n * settings.maxStickSpeed * 0.5f;

            rb.linearVelocity = tangent + stick;
            SurfaceSpeed = tangent.magnitude;
            strideDistance += SurfaceSpeed * dt;
        }

        private void StopCrawling(float regrabDelay)
        {
            IsCrawling = false;
            springQueued = letGoQueued = false;
            MoveDirection = Vector3.zero;
            SurfaceSpeed = 0f;
            regrabAt = Time.time + regrabDelay;
        }

        /// <summary>Nearest crawlable surface along a sphere cast, ignoring the player and triggers.</summary>
        private bool Probe(Vector3 origin, Vector3 dir, float distance, out RaycastHit best)
        {
            best = default;
            int count = Physics.SphereCastNonAlloc(origin, probeRadius, dir, hits, distance, ~0, QueryTriggerInteraction.Ignore);
            float bestDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                RaycastHit h = hits[i];
                if (h.rigidbody == rb || h.distance <= 0f) continue; // distance 0 = started inside, normal is junk
                if (h.distance >= bestDistance || !CrawlSurface.IsCrawlable(h.collider)) continue;
                best = h;
                bestDistance = h.distance;
            }
            return bestDistance < float.MaxValue;
        }
    }
}
