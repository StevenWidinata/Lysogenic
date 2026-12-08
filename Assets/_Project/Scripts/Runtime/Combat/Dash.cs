using System;
using Lysogenic.Audio;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Movement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lysogenic.Combat
{
    /// <summary>
    /// A quick burst in the direction you're steering (straight ahead if you aren't), untouchable for a split
    /// second, then a short cooldown. The perfect dodge (time slows if you dash right as an attack's warning
    /// flashes) comes with the neutrophil fight in 14.3.
    /// </summary>
    [RequireComponent(typeof(SwimController))]
    public sealed class Dash : MonoBehaviour
    {
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private float speed = 15f;
        [SerializeField] private float duration = 0.18f;
        [Tooltip("Seconds you can't be hit or caught from the start of a dash.")]
        [SerializeField] private float untouchable = 0.3f;
        [Tooltip("Seconds after a dash before the next.")]
        [SerializeField] private float cooldown = 0.8f;

        private SwimController swimmer;
        private DockingController docker;
        private ImmuneTarget target;
        private InputAction dash;
        private float readyAt;

        public bool IsReady => Time.time >= readyAt;
        public float ReadyAt => readyAt;
        public float Cooldown => cooldown;
        public float LastDashAt { get; private set; } = -100f;
        public bool IsUntouchable => Time.time < LastDashAt + untouchable;
        public event Action<Vector3> Dashed;

        public void Configure(Transform cam) => cameraTransform = cam;

        private void Awake()
        {
            swimmer = GetComponent<SwimController>();
            docker = GetComponent<DockingController>();
            target = GetComponent<ImmuneTarget>();
            dash = InputSystem.actions.FindAction("Player/Dash", false);
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        }

        private void Update()
        {
            if (dash != null && dash.WasPressedThisFrame()) TryDash();
        }

        /// <summary>Dash where you're steering, or along <paramref name="direction"/> if given. Returns true if it started.</summary>
        public bool TryDash(Vector3? direction = null)
        {
            if (!IsReady || swimmer.IsBursting || swimmer.IsHeld || swimmer.Riding != null) return false;
            if (docker != null && (docker.State != DockingController.Phase.None || docker.IsResting)) return false;
            Transform cam = cameraTransform != null ? cameraTransform : transform;
            Vector3 dir = direction ?? (swimmer.Intent.sqrMagnitude > 0.01f ? swimmer.Intent : cam.forward);
            dir = dir.sqrMagnitude > 1e-6f ? dir.normalized : transform.forward;
            if (!swimmer.Burst(dir * speed, duration)) return false;
            LastDashAt = Time.time;
            readyAt = Time.time + duration + cooldown;
            if (target != null) target.SafeFor(untouchable);
            PlaceholderSfx.Play(Sfx.Dash, 0.5f);
            Dashed?.Invoke(dir);
            return true;
        }
    }
}
