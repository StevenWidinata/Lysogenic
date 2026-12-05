using UnityEngine;
using UnityEngine.InputSystem;

namespace Lysogenic.Cameras
{
    /// <summary>
    /// Orbit camera for tight, curved spaces: sphere-casts back from the player and pulls in before
    /// it can clip through a wall, then eases back out. Click to capture the mouse, Esc to free it.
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
        private readonly RaycastHit[] hits = new RaycastHit[16];

        public void Configure(Transform follow, Rigidbody body)
        {
            target = follow;
            targetBody = body;
        }

        private void Awake()
        {
            look = InputSystem.actions.FindAction("Player/Look", true);
            pause = InputSystem.actions.FindAction("Player/Pause", true);
            currentDistance = distance;
            if (target != null)
            {
                yaw = target.eulerAngles.y;
                pivot = target.position + Vector3.up * pivotHeight;
            }
        }

        private void LateUpdate()
        {
            if (target == null) return;
            float dt = Time.deltaTime;

            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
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
            float ySign = invertY ? 1f : -1f;
            if (fromPointer)
            {
                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    yaw += d.x * mouseSensitivity;
                    pitch += d.y * mouseSensitivity * ySign;
                }
            }
            else
            {
                yaw += d.x * stickDegreesPerSecond * dt;
                pitch += d.y * stickDegreesPerSecond * dt * ySign;
            }
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

            Vector3 wantPivot = target.position + Vector3.up * pivotHeight;
            pivot = Vector3.Lerp(pivot, wantPivot, 1f - Mathf.Exp(-followSharpness * dt));

            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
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
        }
    }
}
