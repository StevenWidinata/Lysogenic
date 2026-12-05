using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>A box of moving fluid: a jet, a vent, later a cough blast. Pushes along its forward axis.</summary>
    public sealed class CurrentVolume : MonoBehaviour, IFlowSource, IScalableFlow
    {
        [SerializeField] private Vector3 size = new(4, 4, 8);
        [SerializeField] private float speed = 4f;
        [Tooltip("Fraction of each half-size over which the push fades out at the edges.")]
        [SerializeField, Range(0.01f, 1f)] private float edgeSoftness = 0.35f;

        public float FlowMultiplier { get; set; } = 1f;

        public void Configure(Vector3 newSize, float newSpeed)
        {
            size = newSize;
            speed = newSpeed;
        }

        private void OnEnable() => FlowField.Register(this);
        private void OnDisable() => FlowField.Unregister(this);

        public bool TrySample(Vector3 position, out Vector3 flow)
        {
            flow = Vector3.zero;
            Vector3 local = transform.InverseTransformPoint(position);
            Vector3 half = size * 0.5f;
            float w = 1f;
            for (int i = 0; i < 3; i++)
            {
                float d = Mathf.Abs(local[i]) / half[i];
                if (d >= 1f) return false;
                w *= Mathf.SmoothStep(0f, 1f, (1f - d) / edgeSoftness);
            }
            flow = transform.forward * (speed * FlowMultiplier * w);
            return true;
        }

        private void OnDrawGizmos()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.6f);
            Gizmos.DrawWireCube(Vector3.zero, size);
            Gizmos.DrawLine(Vector3.zero, Vector3.forward * size.z * 0.5f);
        }
    }
}
