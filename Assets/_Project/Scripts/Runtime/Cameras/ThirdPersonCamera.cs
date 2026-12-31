using Lysogenic.Core;
using Lysogenic.Movement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lysogenic.Cameras
{
    /// <summary>
    /// Orbit camera for tight, curved spaces: sphere-casts back from the player and pulls in before
    /// it can clip through a wall, then eases back out. Click to capture the mouse, Esc to free it.
    /// If the target has an <see cref="ICameraUpSource"/> (crawling on walls and ceilings), the whole orbit
    /// rolls to match its up direction using the smallest turn, so the view never spins.
    /// </summary>
    public sealed class ThirdPersonCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Rigidbody targetBody;
        [SerializeField] private float distance = 4.5f;
        [SerializeField] private float minDistance = 0.8f;
        [SerializeField] private float pivotHeight = 0.5f;
        [SerializeField] private float mouseSensitivity = 0.12f;
        [SerializeField] private float stickDegreesPerSecond = 150f;
        [SerializeField] private float minPitch = -80f, maxPitch = 80f;
        [SerializeField] private float collisionRadius = 0.35f;
        [SerializeField] private float followSharpness = 14f;
        [SerializeField] private float returnSharpness = 3f;
        [SerializeField] private bool invertY;

        private InputAction look, pause;
        private float yaw, pitch = 12f, currentDistance;
        private Vector3 pivot;
        private ICameraUpSource upSource;
        private Vector3 frameUp = Vector3.up;
        private Quaternion frame = Quaternion.identity;
        private Vector3 lookRequest;
        private int lookRequestFrame = -10;
        private readonly RaycastHit[] hits = new RaycastHit[16];

        public void Configure(Transform follow, Rigidbody body)
        {
            target = follow;
            targetBody = body;
            upSource = follow != null ? follow.GetComponent<ICameraUpSource>() : null;
        }

        /// <summary>
        /// Ease the view toward looking along <paramref name="worldDirection"/>. Call it every frame you want it
        /// (docking calls it to face the receptor); the mouse still works on top.
        /// </summary>
        public void RequestLook(Vector3 worldDirection)
        {
            if (worldDirection.sqrMagnitude < 1e-6f) return;
            lookRequest = worldDirection.normalized;
            lookRequestFrame = Time.frameCount;
        }

        private void Awake()
        {
            look = InputSystem.actions.FindAction("Player/Look", true);
            pause = InputSystem.actions.FindAction("Player/Pause", true);
            currentDistance = distance;
            if (target != null)
            {
                upSource ??= target.GetComponent<ICameraUpSource>();
                yaw = target.eulerAngles.y;
                pivot = target.position + Vector3.up * pivotHeight;
            }
        }

        private void LateUpdate()
        {
            if (target == null) return;
            float dt = Time.deltaTime;

            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked && !PointerGate.UiWantsPointer)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            if (pause.WasPressedThisFrame())
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            Vector2 d = look.ReadValue<Vector2>();
            bool fromPointer = look.activeControl != null && look.activeControl.device is Pointer;
            float ySign = invertY != GameSettings.InvertLook ? 1f : -1f;
            float speed = GameSettings.LookScale;
            if (fromPointer)
            {
                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    yaw += d.x * mouseSensitivity * speed;
                    pitch += d.y * mouseSensitivity * speed * ySign;
                }
            }
            else
            {
                yaw += d.x * stickDegreesPerSecond * speed * dt;
                pitch += d.y * stickDegreesPerSecond * speed * dt * ySign;
            }
            if (Time.frameCount - lookRequestFrame <= 1)
            {
                Vector3 local = Quaternion.Inverse(frame) * lookRequest;
                float wantYaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
                float wantPitch = -Mathf.Asin(Mathf.Clamp(local.y, -1f, 1f)) * Mathf.Rad2Deg;
                float t = 1f - Mathf.Exp(-5f * dt);
                yaw = Mathf.LerpAngle(yaw, wantYaw, t);
                pitch = Mathf.LerpAngle(pitch, wantPitch, t);
            }
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

            // Roll the orbit's frame toward the target's up by the smallest rotation (parallel transport):
            // walking from floor onto a wall tips the view up the wall instead of spinning it.
            if (upSource != null)
            {
                float t = 1f - Mathf.Exp(-upSource.CameraUpSharpness * dt);
                Vector3 next = SurfaceMath.StepToward(frameUp, upSource.CameraUp, t, frame * Vector3.forward);
                frame = Quaternion.Normalize(Quaternion.FromToRotation(frameUp, next) * frame);
                frameUp = next;
            }

            Vector3 wantPivot = target.position + frameUp * pivotHeight;
            // A teleport: jump there instead of sweeping through the walls.
            pivot = (wantPivot - pivot).sqrMagnitude > 100f
                ? wantPivot
                : Vector3.Lerp(pivot, wantPivot, 1f - Mathf.Exp(-followSharpness * dt));

            Quaternion rot = frame * Quaternion.Euler(pitch, yaw, 0f);
            Vector3 back = rot * Vector3.back;
            float allowed = distance;
            int n = Physics.SphereCastNonAlloc(pivot, collisionRadius, back, hits, distance, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                if (targetBody != null && hits[i].rigidbody == targetBody) continue;
                if (hits[i].distance <= 0f) continue; // started inside something: ignore rather than snap to zero
                allowed = Mathf.Min(allowed, hits[i].distance);
            }
            allowed = Mathf.Max(minDistance, allowed - 0.05f);
            // Pull in instantly so we never see through a wall; ease back out so it doesn't pump.
            currentDistance = allowed < currentDistance
                ? allowed
                : Mathf.Lerp(currentDistance, allowed, 1f - Mathf.Exp(-returnSharpness * dt));

            transform.SetPositionAndRotation(pivot + back * currentDistance, rot);
            ApplyShake();
            Lysogenic.Immune.ImmuneAgent.KeepClearOf(transform.position);
        }

        /// <summary>A small jitter on top of the final pose, while something shakes the body (a cough).</summary>
        private void ApplyShake()
        {
            // Reduce motion: none at all.
            float a = GameSettings.ReduceMotion ? 0f : Mathf.Max(CameraShake.Amount, CameraShake.Kicked);
            if (a <= 0.001f) return;
            float t = Time.time * 22f;
            var jitter = new Vector3(Mathf.PerlinNoise(t, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, t) - 0.5f, 0f);
            transform.position += transform.rotation * jitter * (0.25f * a);
            transform.rotation *= Quaternion.Euler(0f, 0f, (Mathf.PerlinNoise(t, 4.1f) - 0.5f) * 3f * a);
        }
    }

    /// <summary>How hard the camera shakes right now, 0..1. Whoever starts a shake clears it.</summary>
    public static class CameraShake
    {
        public static float Amount { get; set; }

        private const float KickSeconds = 0.22f;
        private static float kick, kickedAt = -100f;
        /// <summary>What's left of the last kick, dying away in a fifth of a second.</summary>
        public static float Kicked => kick * Mathf.Clamp01(1f - (Time.unscaledTime - kickedAt) / KickSeconds);

        /// <summary>One short jolt (a finisher landing). It ends by itself.</summary>
        public static void Kick(float amount)
        {
            kick = Mathf.Max(Kicked, amount);
            kickedAt = Time.unscaledTime;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Amount = kick = 0f;
            kickedAt = -100f;
        }
    }
}
