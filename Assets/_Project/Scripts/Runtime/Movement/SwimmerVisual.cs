using UnityEngine;

namespace Lysogenic.Movement
{
    /// <summary>
    /// Grey-box body language: turn to face where you're going, stretch with speed,
    /// and flick the four legs on each stroke. The collider never rotates; only this visual does.
    /// </summary>
    public sealed class SwimmerVisual : MonoBehaviour
    {
        [SerializeField] private SwimController controller;
        [SerializeField] private Transform[] legs = new Transform[0];
        [SerializeField] private float turnSharpness = 7f;
        [SerializeField] private float stretchAtFullSpeed = 0.18f;
        [SerializeField] private float legTrailAngle = 150f;
        [SerializeField] private float legFlapAngle = 22f;

        private Vector3 facing = Vector3.forward;

        private void Awake()
        {
            if (transform.parent != null) facing = transform.parent.forward;
        }

        public void Configure(SwimController swimController, Transform[] legPivots)
        {
            controller = swimController;
            legs = legPivots;
        }

        private void LateUpdate()
        {
            if (controller == null) return;
            float dt = Time.deltaTime;

            // Face the steering direction if there is one, otherwise the way you're drifting relative to the fluid.
            Vector3 want = controller.Intent.sqrMagnitude > 0.01f ? controller.Intent : controller.Velocity - controller.Flow;
            if (controller.Riding != null) want = controller.Riding.Velocity;
            if (want.sqrMagnitude > 0.04f)
                facing = Vector3.Slerp(facing, want.normalized, 1f - Mathf.Exp(-turnSharpness * dt));
            Vector3 up = Mathf.Abs(Vector3.Dot(facing, Vector3.up)) > 0.95f ? transform.parent.forward : Vector3.up;
            transform.rotation = Quaternion.LookRotation(facing, up);

            float speed01 = Mathf.Clamp01((controller.Velocity - controller.Flow).magnitude / controller.Settings.maxSpeed);
            float pulse = Mathf.Sin(controller.StrokePhase * Mathf.PI * 2f);
            float stretch = 1f + stretchAtFullSpeed * speed01 + 0.05f * pulse * speed01;
            float thin = 1f / Mathf.Sqrt(stretch);
            transform.localScale = new Vector3(thin, thin, stretch);

            bool riding = controller.Riding != null;
            for (int i = 0; i < legs.Length; i++)
            {
                if (legs[i] == null) continue;
                float side = i % 2 == 0 ? 1f : -1f;
                float spread = riding ? 55f : Mathf.Lerp(18f, 10f, speed01);
                float flap = riding ? 0f : pulse * legFlapAngle * Mathf.Lerp(0.4f, 1f, speed01);
                float trail = riding ? 100f : legTrailAngle;
                legs[i].localRotation = Quaternion.Euler(trail + flap, side * spread, 0f);
            }
        }
    }
}
