using System.Collections.Generic;
using Lysogenic.Immune;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lysogenic.Combat
{
    /// <summary>
    /// Soft lock aiming: your attacks snap to the best immune cell in front of you (near the middle of the view, then
    /// close). Switch Target moves the lock to the next one to the right, and the lock holds on a cell you picked
    /// while it stays in sight. Works the same with a mouse or a gamepad.
    /// </summary>
    public sealed class SoftLock : MonoBehaviour
    {
        [SerializeField] private Transform cameraTransform;
        [Tooltip("How far away a cell can be locked, m.")]
        [SerializeField] private float range = 14f;
        [Tooltip("How far from the middle of the view a cell can be locked on its own, degrees.")]
        [SerializeField] private float autoHalfAngle = 35f;
        [Tooltip("A cell you switched to (or are already locked on) stays locked within this angle, degrees.")]
        [SerializeField] private float keepHalfAngle = 70f;
        [Tooltip("A locked cell is kept until another one scores this much better.")]
        [SerializeField, Range(0.3f, 1f)] private float stickiness = 0.75f;

        private readonly List<ImmuneAgent> candidates = new();
        private readonly RaycastHit[] hits = new RaycastHit[16];
        private float[] sides = new float[8];
        private InputAction switchTarget;
        private Rigidbody body;
        private bool picked;

        public ImmuneAgent Target { get; private set; }
        /// <summary>The player chose this target with Switch Target (rather than it being picked for them).</summary>
        public bool IsPicked => picked && Target != null;
        public float Range => range;

        public void Configure(Transform cam) => cameraTransform = cam;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            switchTarget = InputSystem.actions.FindAction("Player/SwitchTarget", false);
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        }

        private void Update()
        {
            if (switchTarget != null && switchTarget.WasPressedThisFrame()) SwitchTarget();
            Refresh();
        }

        /// <summary>Re-pick the target now (tests call this; Update does every frame).</summary>
        public void Refresh()
        {
            View(out Vector3 eye, out Vector3 fwd, out _);
            if (Target != null && !Keeps(Target, eye, fwd))
            {
                Target = null;
                picked = false;
            }
            if (picked) return;

            ImmuneAgent best = null;
            float bestScore = float.MaxValue;
            foreach (ImmuneAgent a in ImmuneAgent.All)
            {
                if (!Lockable(a)) continue;
                float s = CombatMath.LockScore(eye, fwd, a.transform.position, range, autoHalfAngle);
                if (s < 0f || s >= bestScore || !Visible(a)) continue;
                best = a;
                bestScore = s;
            }
            if (Target == null || best == null) { Target = best; return; }
            if (best == Target) return;
            float current = CombatMath.LockScore(eye, fwd, Target.transform.position, range, keepHalfAngle);
            float currentInAuto = CombatMath.LockScore(eye, fwd, Target.transform.position, range, autoHalfAngle);
            // Stay on the current one unless it drifted out of the middle or the other is clearly better.
            if (currentInAuto < 0f || bestScore < current * stickiness) Target = best;
        }

        /// <summary>Lock onto the next cell to the right (wrapping to the leftmost). Returns false if there's nothing else.</summary>
        public bool SwitchTarget()
        {
            View(out Vector3 eye, out Vector3 fwd, out Vector3 right);
            candidates.Clear();
            foreach (ImmuneAgent a in ImmuneAgent.All)
                if (Lockable(a) && CombatMath.LockScore(eye, fwd, a.transform.position, range, keepHalfAngle) >= 0f && Visible(a))
                    candidates.Add(a);
            if (candidates.Count == 0) return false;
            if (sides.Length < candidates.Count) sides = new float[candidates.Count * 2];
            for (int i = 0; i < candidates.Count; i++) sides[i] = CombatMath.SideAngle(eye, fwd, right, candidates[i].transform.position);
            int current = Target != null ? candidates.IndexOf(Target) : -1;
            int next = CombatMath.NextToTheRight(sides, candidates.Count, current);
            if (next < 0 || next == current) return false;
            Target = candidates[next];
            picked = true;
            return true;
        }

        /// <summary>Drop the lock (it picks again next frame).</summary>
        public void Clear()
        {
            Target = null;
            picked = false;
        }

        private bool Keeps(ImmuneAgent a, Vector3 eye, Vector3 fwd) =>
            Lockable(a) && CombatMath.LockScore(eye, fwd, a.transform.position, range * 1.25f, keepHalfAngle) >= 0f && Visible(a);

        private static bool Lockable(ImmuneAgent a) => a != null && a.CanBeHit;

        private void View(out Vector3 eye, out Vector3 fwd, out Vector3 right)
        {
            Transform cam = cameraTransform != null ? cameraTransform : transform;
            eye = transform.position;
            fwd = cam.forward;
            right = cam.right;
        }

        /// <summary>A clear line from you to the cell (nothing solid in between).</summary>
        private bool Visible(ImmuneAgent a)
        {
            Vector3 from = transform.position, to = a.transform.position;
            Vector3 d = to - from;
            float len = d.magnitude;
            if (len < 1e-3f) return true;
            int n = Physics.RaycastNonAlloc(from, d / len, hits, len, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Collider c = hits[i].collider;
                if (body != null && hits[i].rigidbody == body) continue;
                if (c.transform.IsChildOf(a.transform)) continue;
                if (c.GetComponentInParent<ImmuneAgent>() != null) continue; // another cell in the way doesn't hide it
                return false;
            }
            return true;
        }
    }
}
