using System;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Movement;
using Lysogenic.Progression;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lysogenic.World
{
    /// <summary>
    /// A blob of mucus on an airway wall, creeping up towards the throat the way the lungs clear themselves. Touch it
    /// and you're stuck: it holds you and carries you up with it, and immune cells spot you more easily. Tap the move
    /// keys to wriggle free; copies of you following nearby tug you out faster. When it reaches the top of its airway
    /// it lets go and a fresh blob gathers back where it started.
    /// <para>
    /// A blob can also sit still on a wall with no airway (<see cref="ConfigureFixed"/>): the dust keeper's air sac
    /// grows them in its later stages (17.3). It holds you the same way.
    /// </para>
    /// </summary>
    [RequireComponent(typeof(SphereCollider))]
    public sealed class MucusPatch : MonoBehaviour, IScannable
    {
        public string ScanName => "Mucus";
        public EncyclopediaEntry Entry => NotebookCatalog.EntryFor(NotebookCatalog.Mucus);

        [SerializeField] private ProceduralTube airway;
        [Tooltip("Where along the airway it gathers, in metres from the airway's start.")]
        [SerializeField] private float homeDistance = 20f;
        [Tooltip("It lets go and starts again once it has crept up to here.")]
        [SerializeField] private float topDistance = 3f;
        [SerializeField] private float angle;
        [Tooltip("How far out from the centre line, as a fraction of the airway's radius.")]
        [SerializeField, Range(0f, 0.95f)] private float radialOffset = 0.68f;
        [Tooltip("Creep speed towards the throat, m/s.")]
        [SerializeField] private float creepSpeed = 0.35f;
        [SerializeField] private Transform blob;
        [SerializeField] private float pushOut = 3f;

        /// <summary>Seconds after wriggling free before any mucus can grab you again.</summary>
        private const float RegrabGrace = 1.5f;

        private static float freeUntil;

        private float distance;
        private Transform anchor;
        private SwimController held;
        private ImmuneTarget heldTarget;
        private SwarmController heldSwarm;
        private WriggleMeter wriggle = new();
        private InputAction move;
        private Vector3 blobScale;

        /// <summary>The patch holding the player right now, if any.</summary>
        public static MucusPatch Holding { get; private set; }
        /// <summary>Times the player has wriggled free (or been let go at the top).</summary>
        public static int Escapes { get; private set; }
        public static event Action<MucusPatch> Grabbed;

        /// <summary>No mucus grabs you for a while: you've only just arrived.</summary>
        public static void LetBe(float seconds) => freeUntil = Mathf.Max(freeUntil, Time.time + seconds);

        /// <summary>Is there room for you at <paramref name="at"/>, clear of every blob?</summary>
        public static bool ClearAt(Vector3 at, float room)
        {
            foreach (MucusPatch m in FindObjectsByType<MucusPatch>(FindObjectsSortMode.None))
                if (m.TryGetComponent(out SphereCollider c) && (c.bounds.center - at).magnitude < c.bounds.extents.x + room) return false;
            return true;
        }

        /// <summary>Will any blob creep by within <paramref name="room"/> of <paramref name="at"/> on its way up its airway?</summary>
        public static bool CreepsBy(Vector3 at, float room)
        {
            foreach (MucusPatch m in FindObjectsByType<MucusPatch>(FindObjectsSortMode.None))
            {
                if (m.IsFixed || m.airway.Path == null || !m.TryGetComponent(out SphereCollider c)) continue;
                float near = c.bounds.extents.x + Vector3.Distance(c.bounds.center, m.transform.position) + room;
                for (float d = m.topDistance; d <= m.homeDistance; d += 1f)
                    if ((m.At(d, out _, out _) - at).sqrMagnitude < near * near) return true;
            }
            return false;
        }

        public float Progress => wriggle.Progress;
        public float Distance => distance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Holding = null;
            Escapes = 0;
            Grabbed = null;
            freeUntil = 0f;
        }

        public void Configure(ProceduralTube tube, float home, float top, float angleDegrees, float offset, float speed, Transform look)
        {
            airway = tube;
            homeDistance = home;
            topDistance = top;
            angle = angleDegrees;
            radialOffset = offset;
            creepSpeed = speed;
            blob = look;
            distance = home;
            Place();
        }

        /// <summary>A blob that stays put on a wall at <paramref name="point"/>, its face towards <paramref name="inward"/>.</summary>
        public void ConfigureFixed(Vector3 point, Vector3 inward, Transform look)
        {
            airway = null;
            creepSpeed = 0f;
            blob = look;
            Vector3 up = inward.sqrMagnitude > 1e-6f ? inward.normalized : Vector3.up;
            Vector3 forward = Vector3.Cross(up, Mathf.Abs(up.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            transform.SetPositionAndRotation(point, Quaternion.LookRotation(forward, up));
        }

        /// <summary>It sits still on a wall rather than creeping up an airway.</summary>
        public bool IsFixed => airway == null;

        private void Awake()
        {
            GetComponent<SphereCollider>().isTrigger = true;
            move = InputSystem.actions.FindAction("Player/Move", true);
            anchor = new GameObject("Hold Point").transform;
            anchor.SetParent(transform, false);
            distance = homeDistance;
            if (blob != null) blobScale = blob.localScale;
        }

        private void OnDisable()
        {
            if (held != null) Let(Vector3.zero);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (!IsFixed)
            {
                distance -= creepSpeed * dt;
                if (distance <= topDistance)
                {
                    if (held != null) Let(Vector3.zero);
                    distance = homeDistance; // a fresh blob gathers back down the airway
                }
                Place();
            }

            if (held == null) return;
            // Something else took the body (a teleport, a catch, docking): we no longer hold it.
            if (held.HeldBy != anchor)
            {
                Drop();
                return;
            }
            int helpers = heldSwarm != null ? heldSwarm.FollowingCount : 0;
            wriggle.Feed(move.ReadValue<Vector2>(), dt, helpers);
            if (blob != null)
            {
                float shake = 1f + 0.08f * Mathf.Sin(Time.time * 30f) * wriggle.Progress;
                blob.localScale = blobScale * shake;
            }
            if (wriggle.Free) Escape();
        }

        private void Place()
        {
            if (airway == null || airway.Path == null) return;
            Vector3 at = At(distance, out Vector3 tangent, out Vector3 side);
            transform.SetPositionAndRotation(at, Quaternion.LookRotation(tangent, -side));
        }

        /// <summary>Where it is once it's <paramref name="along"/> metres along its airway, and which way that is.</summary>
        private Vector3 At(float along, out Vector3 tangent, out Vector3 side)
        {
            TubePath.Sample s = airway.Path.Evaluate(along);
            float a = angle * Mathf.Deg2Rad;
            tangent = s.Tangent;
            side = s.Normal * Mathf.Cos(a) + s.Binormal * Mathf.Sin(a);
            return s.Position + side * (s.Radius * radialOffset);
        }

        private void OnTriggerEnter(Collider other) => TryGrab(other);

        private void OnTriggerStay(Collider other) => TryGrab(other);

        private void TryGrab(Collider other)
        {
            if (held != null || Holding != null || Time.time < freeUntil) return;
            Rigidbody body = other.attachedRigidbody;
            if (body == null || !body.CompareTag("Player")) return;
            var swim = body.GetComponent<SwimController>();
            if (swim == null || swim.IsHeld || swim.Riding != null) return;
            var target = body.GetComponent<ImmuneTarget>();
            if (target != null && target.IsHidden) return;

            held = swim;
            heldTarget = target;
            heldSwarm = body.GetComponent<SwarmController>();
            Holding = this;
            wriggle = new WriggleMeter(Genome.MucusWriggles);
            anchor.position = body.position;
            swim.HoldAt(anchor);
            if (heldTarget != null) heldTarget.InMucus = true;
            Grabbed?.Invoke(this);
        }

        /// <summary>One wriggle, as if from a fresh key tap.</summary>
        public void Struggle()
        {
            if (held == null) return;
            wriggle.Wriggle();
            if (wriggle.Free) Escape();
        }

        private void Escape()
        {
            Vector3 away = (anchor.position - transform.position).normalized;
            if (away.sqrMagnitude < 0.01f) away = transform.up;
            // Out of the blob and away from the wall it sits on (the patch's up faces into the airway).
            Let(away * pushOut * 0.5f + transform.up * pushOut);
        }

        private void Let(Vector3 velocity)
        {
            SwimController swim = held;
            Drop();
            if (swim != null && swim.HeldBy == anchor) swim.ReleaseHold(velocity);
            Escapes++;
            freeUntil = Time.time + RegrabGrace;
        }

        private void Drop()
        {
            if (heldTarget != null) heldTarget.InMucus = false;
            held = null;
            heldTarget = null;
            heldSwarm = null;
            if (Holding == this) Holding = null;
            if (blob != null) blob.localScale = blobScale;
        }
    }
}
