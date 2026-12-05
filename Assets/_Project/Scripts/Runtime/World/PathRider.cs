using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>Carries an object (a red blood cell) along a tube with the current, tumbling slowly.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class PathRider : MonoBehaviour
    {
        [SerializeField] private ProceduralTube tube;
        [SerializeField] private float distance;
        [Tooltip("How far from the centre line, as a fraction of the tube radius.")]
        [SerializeField, Range(0f, 0.9f)] private float radialOffset = 0.35f;
        [SerializeField] private float angle;
        [SerializeField] private float speedScale = 0.9f;
        [SerializeField] private float tumbleSpeed = 25f;

        private Rigidbody rb;
        private float tumble;

        public void Configure(ProceduralTube onTube, float startDistance, float startAngle, float offset)
        {
            tube = onTube;
            distance = startDistance;
            angle = startAngle;
            radialOffset = offset;
        }

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
        }

        private void FixedUpdate()
        {
            if (tube == null || tube.Path == null) return;
            float dt = Time.fixedDeltaTime;
            TubePath.Sample s = tube.Path.Evaluate(distance);
            // Wider offset from the centre means slower fluid, same profile as the swimmer feels.
            float speed = tube.FlowSpeedAt(s.Radius) * (1f - 0.6f * radialOffset * radialOffset) * speedScale;
            distance += speed * dt;
            angle += 6f * dt;
            tumble += tumbleSpeed * dt;

            float a = angle * Mathf.Deg2Rad;
            Vector3 side = s.Normal * Mathf.Cos(a) + s.Binormal * Mathf.Sin(a);
            Vector3 pos = s.Position + side * (s.Radius * radialOffset);
            Quaternion rot = Quaternion.LookRotation(s.Tangent, -side) * Quaternion.Euler(tumble * 0.3f, 0f, Mathf.Sin(tumble * 0.05f) * 12f);
            rb.MovePosition(pos);
            rb.MoveRotation(rot);
        }
    }
}
