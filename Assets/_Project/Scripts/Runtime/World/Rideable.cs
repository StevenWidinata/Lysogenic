using System.Collections.Generic;
using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>Something the virus can grab and hitch a ride on, like a red blood cell.</summary>
    public sealed class Rideable : MonoBehaviour
    {
        private static readonly List<Rideable> All = new();

        [Tooltip("Where the virus clings, in this object's local space.")]
        [SerializeField] private Vector3 latchOffset = new(0f, 0.5f, 0f);

        private Vector3 lastPosition;

        public Vector3 LatchPoint => transform.TransformPoint(latchOffset);
        /// <summary>Cling somewhere else on it, in its local space.</summary>
        public void SetLatch(Vector3 local) => latchOffset = local;
        public Vector3 Velocity { get; private set; }
        public bool Occupied { get; set; }
        /// <summary>It's about to run out of path (the end of an open vessel): it can't be grabbed, and lets you go.</summary>
        public bool Ending { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => All.Clear();

        private void OnEnable()
        {
            All.Add(this);
            lastPosition = transform.position;
        }

        private void OnDisable() => All.Remove(this);

        private void FixedUpdate()
        {
            Velocity = (transform.position - lastPosition) / Time.fixedDeltaTime;
            lastPosition = transform.position;
        }

        public static Rideable FindNearest(Vector3 position, float reach)
        {
            Rideable best = null;
            float bestSq = reach * reach;
            foreach (Rideable r in All)
            {
                if (r.Occupied || r.Ending) continue;
                float sq = (r.LatchPoint - position).sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; best = r; }
            }
            return best;
        }
    }
}
