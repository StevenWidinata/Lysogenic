using UnityEngine;
using UnityEngine.Serialization;

namespace Lysogenic.World
{
    /// <summary>A path something can be carried along: a vessel, or a lane that runs through several of them.</summary>
    public interface IRidePath
    {
        TubePath Path { get; }
        /// <summary>How fast a rider this far from the centre line (0 to 1 of the radius) moves at this point.</summary>
        float RideSpeed(TubePath.Sample at, float radialOffset);
    }

    /// <summary>Carries an object (a red blood cell) along a tube or a lane with the current, tumbling slowly.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class PathRider : MonoBehaviour
    {
        [Tooltip("A ProceduralTube or a RideLane.")]
        [SerializeField, FormerlySerializedAs("tube")] private MonoBehaviour route;
        [SerializeField] private float distance;
        [Tooltip("How far from the centre line, as a fraction of the tube radius.")]
        [SerializeField, Range(0f, 0.9f)] private float radialOffset = 0.35f;
        [SerializeField] private float angle;
        [SerializeField] private float speedScale = 0.9f;
        [SerializeField] private float tumbleSpeed = 25f;

        private Rigidbody rb;
        private float tumble;
        private IRidePath path;

        public void Configure(IRidePath onPath, float startDistance, float startAngle, float offset)
        {
            route = onPath as MonoBehaviour;
            path = onPath;
            distance = startDistance;
            angle = startAngle;
            radialOffset = offset;
        }

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            path = route as IRidePath;
        }

        private void FixedUpdate()
        {
            if (path == null || path.Path == null) return;
            float dt = Time.fixedDeltaTime;
            TubePath.Sample s = path.Path.Evaluate(distance);
            // Wider offset from the centre means slower fluid, same profile as the swimmer feels.
            float speed = path.RideSpeed(s, radialOffset) * speedScale;
            distance += speed * dt;
            if (!path.Path.Closed && distance > path.Path.Length) distance = 0f;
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
