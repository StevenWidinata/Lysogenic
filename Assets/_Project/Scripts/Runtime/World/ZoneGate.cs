using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>
    /// A way into another zone. Swim into it and the game takes you there (the session listens to
    /// <see cref="Entered"/>; in the sandbox nothing does, so gates there do nothing).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class ZoneGate : MonoBehaviour
    {
        private static readonly List<ZoneGate> All = new();

        [Tooltip("Scene name of the zone this leads to.")]
        [SerializeField] private string targetZone;
        [SerializeField] private string targetEntrance;
        [Tooltip("Where it leads, for the prompt, e.g. \"the lungs\".")]
        [SerializeField] private string label;

        public string TargetZone => targetZone;
        public string TargetEntrance => targetEntrance;
        public string Label => label;

        /// <summary>The player swam into a gate.</summary>
        public static event Action<ZoneGate> Entered;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            All.Clear();
            Entered = null;
        }

        public void Configure(string zone, string entrance, string where)
        {
            targetZone = zone;
            targetEntrance = entrance;
            label = where;
        }

        private void Awake() => GetComponent<Collider>().isTrigger = true;
        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        private void OnTriggerEnter(Collider other)
        {
            if (other.attachedRigidbody != null && other.attachedRigidbody.CompareTag("Player")) Entered?.Invoke(this);
        }

        /// <summary>The nearest gate within <paramref name="range"/>, for a prompt.</summary>
        public static ZoneGate Nearest(Vector3 position, float range)
        {
            ZoneGate best = null;
            float bd = range * range;
            foreach (ZoneGate g in All)
            {
                float d = (g.transform.position - position).sqrMagnitude;
                if (d < bd) { bd = d; best = g; }
            }
            return best;
        }
    }
}
