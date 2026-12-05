using UnityEngine;

namespace Lysogenic.Body
{
    /// <summary>Swings around its local Y axis: a valve flap. Put the hinge at this object's origin.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class RhythmHinge : RhythmReactor
    {
        [SerializeField] private float closedAngle;
        [SerializeField] private float openAngle = 80f;
        private Rigidbody rb;
        private Quaternion baseLocal;

        public void Configure(float closed, float open)
        {
            closedAngle = closed;
            openAngle = open;
        }

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            baseLocal = transform.localRotation;
        }

        private void FixedUpdate()
        {
            Quaternion local = baseLocal * Quaternion.Euler(0f, Mathf.LerpUnclamped(closedAngle, openAngle, Sample()), 0f);
            rb.MoveRotation(transform.parent != null ? transform.parent.rotation * local : local);
        }
    }
}
