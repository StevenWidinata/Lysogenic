using Lysogenic.Infection;
using Lysogenic.Progression;
using Lysogenic.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lysogenic.Movement
{
    /// <summary>
    /// Free 3D swimming. Steering is relative to the camera (forward is where you look),
    /// Vertical moves straight up or down. Velocity eases toward "the current plus what you're steering",
    /// so letting go means drifting with the fluid, not stopping dead.
    /// While a <see cref="CrawlController"/> has you stuck to a surface, it drives the body instead.
    /// Something can also hold the body in place (docking with a cell): see <see cref="HoldAt"/>.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class SwimController : MonoBehaviour
    {
        [SerializeField] private SwimSettings settings;
        [SerializeField] private Transform cameraTransform;

        private Rigidbody rb;
        private CrawlController crawler;
        private DockingController docker;
        private InputAction move, vertical, dock, resize;
        private float strokeTime;
        private Vector3 burstVelocity;
        private float burstUntil = -1f;

        public SwimSettings Settings => settings;
        /// <summary>Zero until Awake has run (the player starts switched off on the title screen).</summary>
        public Vector3 Velocity => Riding != null ? Riding.Velocity : rb != null ? rb.linearVelocity : Vector3.zero;
        public Vector3 Flow { get; private set; }
        /// <summary>Steering direction in world space, length 0 to 1.</summary>
        public Vector3 Intent { get; private set; }
        /// <summary>0..1 position in the current stroke, for the legs to animate.</summary>
        public float StrokePhase { get; private set; }
        public Rideable Riding { get; private set; }
        public Rideable NearbyRide { get; private set; }
        public bool IsCrawling => crawler != null && crawler.IsCrawling;
        /// <summary>The point the body is pinned to while docking, or null.</summary>
        public Transform HeldBy { get; private set; }
        public bool IsHeld => HeldBy != null;
        /// <summary>Scales top swimming and crawling speed (antibodies stuck to you slow you down).</summary>
        public float SpeedMultiplier { get; set; } = 1f;
        /// <summary>A ram or a dash is carrying you: steering and the current wait until it's over.</summary>
        public bool IsBursting => Time.time < burstUntil;
        /// <summary>Your swimming speed right now with nothing pushing you, m/s (mutations, level and species included).</summary>
        public float TopSpeed => (settings != null ? settings.maxSpeed : 5.5f) * SpeedMultiplier * Genome.SwimSpeed * Experience.SpeedFactor * PlayerSpecies.SpeedFactor;

        public void Configure(SwimSettings swimSettings, Transform cam)
        {
            settings = swimSettings;
            cameraTransform = cam;
        }

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            crawler = GetComponent<CrawlController>();
            docker = GetComponent<DockingController>();
            rb.useGravity = false;
            rb.linearDamping = 0f;
            rb.angularDamping = 0f;
            rb.constraints = RigidbodyConstraints.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            InputActionAsset actions = InputSystem.actions;
            move = actions.FindAction("Player/Move", true);
            vertical = actions.FindAction("Player/Vertical", true);
            dock = actions.FindAction("Player/Dock", true);
            resize = actions.FindAction("Player/SwapSpike", true);
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        }

        private void Update()
        {
            Vector2 m = move.ReadValue<Vector2>();
            float v = vertical.ReadValue<float>();
            Transform cam = cameraTransform != null ? cameraTransform : transform;
            Vector3 dir = cam.forward * m.y + cam.right * m.x + Vector3.up * v;
            Intent = Vector3.ClampMagnitude(dir, 1f);

            NearbyRide = Riding == null && !IsHeld ? Rideable.FindNearest(rb.position, settings.rideReach) : null;
            if (dock.WasPressedThisFrame())
            {
                // Docking with a cell takes priority over grabbing a ride.
                if (docker != null && docker.HandleDockPress()) { }
                else if (Riding != null) Release();
                else if (NearbyRide != null) Latch(NearbyRide);
            }

            // Out in the open the spike-swap control changes your size, where that's possible (29.1).
            if (resize.WasPressedThisFrame() && !IsHeld && BodySize.Change()) Lysogenic.Audio.Sound.Play(Lysogenic.Audio.Sfx.Fit, 0.45f);
            BodySize.Step(Time.deltaTime);

            float effort = Riding == null && !IsCrawling && !IsHeld ? Intent.magnitude : 0f;
            strokeTime += Time.deltaTime * settings.strokeFrequency * Mathf.Lerp(0.35f, 1f, effort);
            StrokePhase = strokeTime % 1f;
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            if (HeldBy != null)
            {
                rb.MovePosition(HeldBy.position);
                return;
            }
            if (Riding != null)
            {
                if (Riding.Ending)
                {
                    Release();
                    return;
                }
                rb.MovePosition(Riding.LatchPoint);
                return;
            }

            Flow = FlowField.Sample(rb.position) * BodySize.Flow;
            if (IsBursting)
            {
                rb.linearVelocity = burstVelocity;
                return;
            }
            if (IsCrawling) return; // gripping tissue: the current can't push you
            float effort = Intent.magnitude;
            // Each stroke surges forward a little, which is what makes swimming feel alive rather than gliding.
            float surge = 1f + settings.strokeAmount * Mathf.Sin(StrokePhase * Mathf.PI * 2f) * effort;
            Vector3 felt = Genome.Headwind(Flow, Intent, Genome.HeadwindShare);
            Vector3 target = felt + Intent * (settings.maxSpeed * surge * SpeedMultiplier * Genome.SwimSpeed * Experience.SpeedFactor * PlayerSpecies.SpeedFactor);
            float rate = effort > 0.05f ? settings.acceleration : settings.coastDrag;
            Vector3 change = (target - rb.linearVelocity) * (1f - Mathf.Exp(-rate * dt));
            rb.AddForce(change, ForceMode.VelocityChange);
        }

        /// <summary>
        /// Shoot off at <paramref name="velocity"/> for <paramref name="seconds"/> (a ram or a dash), letting go of the
        /// surface you're crawling on. Refused while docking, held or riding. Afterwards you ease back to swimming.
        /// </summary>
        public bool Burst(Vector3 velocity, float seconds)
        {
            if (rb == null || IsHeld || Riding != null || rb.isKinematic) return false;
            if (crawler != null && crawler.IsCrawling) crawler.ForceSwim();
            burstVelocity = velocity;
            burstUntil = Time.time + seconds;
            rb.linearVelocity = velocity;
            return true;
        }

        /// <summary>Stop a burst early, leaving you moving at <paramref name="velocity"/>.</summary>
        public void EndBurst(Vector3 velocity)
        {
            burstUntil = -1f;
            if (rb != null && !rb.isKinematic) rb.linearVelocity = velocity;
        }

        /// <summary>Dev and checkpoint use: drop whatever you're holding and appear somewhere else, standing still.</summary>
        public void Teleport(Vector3 position)
        {
            if (docker != null) docker.ForceEnd();
            if (HeldBy != null) ReleaseHold(Vector3.zero);
            if (Riding != null)
            {
                Riding.Occupied = false;
                Riding = null;
                rb.isKinematic = false;
            }
            if (crawler != null) crawler.ForceSwim();
            burstUntil = -1f;
            rb.position = position;
            transform.position = position;
            rb.linearVelocity = Vector3.zero;
        }

        /// <summary>Pin the body to <paramref name="anchor"/> (kinematic) until <see cref="ReleaseHold"/>.</summary>
        public void HoldAt(Transform anchor)
        {
            if (Riding != null)
            {
                Riding.Occupied = false;
                Riding = null;
            }
            if (crawler != null) crawler.ForceSwim();
            burstUntil = -1f;
            HeldBy = anchor;
            rb.isKinematic = true;
        }

        /// <summary>Let go of the hold with a push, optionally from somewhere else.</summary>
        public void ReleaseHold(Vector3 velocity, Vector3? at = null)
        {
            HeldBy = null;
            rb.isKinematic = false;
            if (at.HasValue)
            {
                rb.position = at.Value;
                transform.position = at.Value;
            }
            rb.linearVelocity = velocity;
        }

        private void Latch(Rideable ride)
        {
            Riding = ride;
            ride.Occupied = true;
            rb.isKinematic = true;
        }

        private void Release()
        {
            Rideable ride = Riding;
            Riding = null;
            ride.Occupied = false;
            rb.isKinematic = false;
            Transform cam = cameraTransform != null ? cameraTransform : transform;
            rb.linearVelocity = ride.Velocity + cam.forward * settings.releaseBoost;
        }
    }
}
