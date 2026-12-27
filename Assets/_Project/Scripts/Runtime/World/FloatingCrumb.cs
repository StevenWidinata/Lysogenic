using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>
    /// A crumb of the host's last meal, floating on the acid (Phase 26.1): it lies on the bottom while the acid is low and
    /// goes up with it, along a path through the chambers. Hold on to it (<see cref="Rideable"/>) and it carries you up
    /// dry.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class FloatingCrumb : MonoBehaviour
    {
        [Tooltip("Where it can float, from the bottom up, in the world. Each point is higher than the last.")]
        [SerializeField] private Vector3[] path;
        [SerializeField] private float bob = 0.12f;

        private Rigidbody rb;
        private float seed;

        public void Configure(Vector3[] climb)
        {
            path = climb;
            transform.position = climb[0];
        }

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            seed = path != null && path.Length > 0 ? path[0].x : 0f;
        }

        private void FixedUpdate()
        {
            AcidTide acid = AcidTide.Current;
            if (acid == null || path == null || path.Length == 0) return;
            float t = Time.time;
            bool afloat = acid.Level > path[0].y;
            float y = acid.Level + (afloat ? Mathf.Sin(t * 1.7f + seed) * bob : 0f);
            rb.MovePosition(AcidMath.AtHeight(path, y));
            if (afloat) rb.MoveRotation(Quaternion.Euler(Mathf.Sin(t * 0.9f + seed) * 5f, seed * 40f + t * 4f, Mathf.Cos(t * 1.1f + seed) * 5f));
        }
    }
}
