using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>
    /// The fast lane: an invisible loop that red blood cells ride through several vessels and the junctions between
    /// them (or an open run down one vessel, 25.1). Riders go with whatever the blood is doing there (so they surge on the heartbeat and slow in the
    /// junctions), but never slower than a floor, and a bit faster than the fluid itself: hitching a ride should beat
    /// swimming.
    /// </summary>
    public sealed class RideLane : MonoBehaviour, IRidePath
    {
        [SerializeField] private Vector3[] points = { new(0, 0, 0), new(20, 0, 0), new(20, 0, 20) };
        [SerializeField] private float[] radii = { 3, 3, 3 };
        [Tooltip("Riders go this many times the speed of the blood around them.")]
        [SerializeField] private float boost = 1.8f;
        [Tooltip("Never slower than this, m/s (in a junction the blood barely moves).")]
        [SerializeField] private float minSpeed = 3f;

        [Tooltip("A loop, or an open run whose riders start again from the beginning.")]
        [SerializeField] private bool loop = true;

        public TubePath Path { get; private set; }

        public void Configure(Vector3[] worldPoints, float[] laneRadii, float speedBoost, float floor, bool closed = true)
        {
            points = worldPoints;
            radii = laneRadii;
            boost = speedBoost;
            minSpeed = floor;
            loop = closed;
            Build();
        }

        private void Awake() => Build();

        private void Build()
        {
            if (points == null || radii == null || points.Length < 3 || radii.Length != points.Length) return;
            Path = new TubePath(points, radii, 16, loop);
        }

        public float RideSpeed(TubePath.Sample at, float radialOffset)
        {
            float along = Vector3.Dot(FlowField.Sample(at.Position), at.Tangent);
            return Mathf.Max(minSpeed, along) * boost * (1f - 0.3f * radialOffset * radialOffset);
        }

        private void OnDrawGizmosSelected()
        {
            if (Path == null) Build();
            if (Path == null) return;
            Gizmos.color = new Color(1f, 0.4f, 0.4f);
            for (int i = 0; i + 1 < Path.Samples.Count; i += 2)
                Gizmos.DrawLine(Path.Samples[i].Position, Path.Samples[i + 1].Position);
        }
    }
}
