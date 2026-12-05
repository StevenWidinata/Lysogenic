using UnityEngine;

namespace Lysogenic.Body
{
    /// <summary>Slides between a closed and an open local position: a door in a membrane, a gap that opens.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class RhythmSlide : RhythmReactor
    {
        [SerializeField] private Vector3 closedLocal;
        [SerializeField] private Vector3 openLocal;
        private Rigidbody rb;

        public void Configure(Vector3 closed, Vector3 open)
        {
            closedLocal = closed;
            openLocal = open;
        }

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
        }

        private void FixedUpdate()
        {
            Vector3 local = Vector3.LerpUnclamped(closedLocal, openLocal, Sample());
            rb.MovePosition(transform.parent != null ? transform.parent.TransformPoint(local) : local);
        }
    }
}
