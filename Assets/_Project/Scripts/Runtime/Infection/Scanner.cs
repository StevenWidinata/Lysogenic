using Lysogenic.Audio;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lysogenic.Infection
{
    /// <summary>
    /// Hold Scan with something in the middle of the screen to learn what it is: a cell's receptor shape and its
    /// encyclopedia entry. Walls in the way block the scan.
    /// </summary>
    public sealed class Scanner : MonoBehaviour
    {
        [SerializeField] private Transform cameraTransform;
        [Tooltip("How far beyond the camera you can scan, m.")]
        [SerializeField] private float range = 18f;
        [SerializeField] private float scanTime = 1.1f;
        [SerializeField] private float aimRadius = 0.35f;

        /// <summary>Anything bigger than this across its half is scanned a patch at a time, as far as the eye can tell, m.</summary>
        private const float BiggestWhole = 4f;

        private InputAction scan;
        private Rigidbody ownBody;
        private DockingController docker;
        private readonly RaycastHit[] hits = new RaycastHit[16];
        private IScannable last;

        /// <summary>What's under the reticle right now, or null.</summary>
        public IScannable Target { get; private set; }
        public float Progress { get; private set; }
        /// <summary>The middle of what's under the reticle and how big it is (a patch of it, for walls and other big things).</summary>
        public Vector3 TargetCentre { get; private set; }
        public float TargetRadius { get; private set; }
        /// <summary>A scan finished and taught you something: what, its middle, its size.</summary>
        public event System.Action<IScannable, Vector3, float> Scanned;

        public void Configure(Transform cam) => cameraTransform = cam;

        private void Awake()
        {
            scan = InputSystem.actions.FindAction("Player/Scan", true);
            ownBody = GetComponent<Rigidbody>();
            docker = GetComponent<DockingController>();
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        }

        private void Update()
        {
            bool busy = docker != null && docker.State != DockingController.Phase.None;
            Target = busy || cameraTransform == null ? null : FindTarget();

            if (Target == null || Target != last || !scan.IsPressed() || Encyclopedia.IsKnown(Target.Entry))
                Progress = 0f;
            last = Target;
            if (Target == null || !scan.IsPressed() || Encyclopedia.IsKnown(Target.Entry)) return;

            Progress += Time.deltaTime / scanTime;
            if (Progress >= 1f)
            {
                Progress = 0f;
                if (!Encyclopedia.Learn(Target.Entry)) return;
                PlaceholderSfx.Play(Sfx.Scanned, 0.5f);
                Scanned?.Invoke(Target, TargetCentre, TargetRadius);
            }
        }

        private IScannable FindTarget()
        {
            Vector3 origin = cameraTransform.position;
            Vector3 dir = cameraTransform.forward;
            // Triggers count only if they're scannable (a blob of mucus): zones and currents never block a scan.
            int n = Physics.SphereCastNonAlloc(origin, aimRadius, dir, hits, range, ~0, QueryTriggerInteraction.Collide);
            float best = float.MaxValue;
            Collider nearest = null;
            Vector3 point = default;
            for (int i = 0; i < n; i++)
            {
                if (hits[i].rigidbody == ownBody && ownBody != null) continue;
                if (hits[i].distance <= 0f || hits[i].distance >= best) continue;
                if (hits[i].collider.isTrigger && hits[i].collider.GetComponentInParent<IScannable>() == null) continue;
                best = hits[i].distance;
                nearest = hits[i].collider;
                point = hits[i].point;
            }
            if (nearest == null) return null;
            Bounds b = nearest.bounds;
            float size = Mathf.Max(b.extents.x, Mathf.Max(b.extents.y, b.extents.z));
            bool whole = size <= BiggestWhole;
            TargetCentre = whole ? b.center : point;
            TargetRadius = whole ? size : 0.8f;
            return NotebookScanTarget.Resolve(nearest.GetComponentInParent<IScannable>(), point);
        }
    }
}
