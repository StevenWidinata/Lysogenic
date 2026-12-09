using System;
using System.Collections.Generic;
using Lysogenic.Progression;
using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>
    /// A way into another zone. Swim into it and the game takes you there (the session listens to
    /// <see cref="Entered"/>; in the sandbox nothing does, so gates there do nothing).
    /// A gate can need an organ finished first, and a minimum level (GDD 6.11): until both are met a solid barrier
    /// closes it and it shows its locked look.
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
        [Tooltip("Organ that must be finished before this opens, e.g. \"Lungs\". Empty: always open.")]
        [SerializeField] private string requiresOrgan;
        [Tooltip("Level you must have reached before this opens. 1 or less: any level.")]
        [SerializeField] private int requiresLevel;
        [Tooltip("Solid collider that blocks the way while locked.")]
        [SerializeField] private Collider barrier;
        [SerializeField] private Renderer membrane;
        [SerializeField] private Material openLook;
        [SerializeField] private Material lockedLook;

        private bool? shownOpen;

        public string TargetZone => targetZone;
        public string TargetEntrance => targetEntrance;
        public string Label => label;
        public string RequiresOrgan => requiresOrgan;
        public int RequiresLevel => requiresLevel;

        /// <summary>Answers "is this organ finished?". The game session sets it; with none (the sandbox), nothing is.</summary>
        public static Func<string, bool> OrganFinished;

        public bool IsOpen => GateRule.IsOpen(OrganDone, requiresLevel, Experience.Exp);

        private bool OrganDone => string.IsNullOrEmpty(requiresOrgan) || (OrganFinished != null && OrganFinished(requiresOrgan));

        /// <summary>
        /// Why it's shut, as a sentence for the prompt ("Closed. Take over the lungs and reach level 5 (...) to open
        /// the way to the heart."), or null if it's open.
        /// </summary>
        public string LockedReason
        {
            get
            {
                string missing = GateRule.Missing(requiresOrgan?.ToLowerInvariant(), OrganDone, requiresLevel, Experience.Exp);
                return missing == null ? null : $"Closed. {GateRule.Capitalised(missing)} to open the way to {label}.";
            }
        }

        /// <summary>The zone it leads to is in the build (later organs aren't, yet).</summary>
        public bool LeadsSomewhere => !string.IsNullOrEmpty(targetZone) && Application.CanStreamedLevelBeLoaded(targetZone);

        /// <summary>The player swam into a gate.</summary>
        public static event Action<ZoneGate> Entered;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            All.Clear();
            Entered = null;
            OrganFinished = null;
        }

        public void Configure(string zone, string entrance, string where)
        {
            targetZone = zone;
            targetEntrance = entrance;
            label = where;
        }

        public void ConfigureLock(string organ, int level, Collider block, Renderer look, Material open, Material locked)
        {
            requiresOrgan = organ;
            requiresLevel = level;
            barrier = block;
            membrane = look;
            openLook = open;
            lockedLook = locked;
            Refresh();
        }

        private void Update() => Refresh();

        private void Refresh()
        {
            bool open = IsOpen;
            if (shownOpen == open) return;
            shownOpen = open;
            if (barrier != null) barrier.enabled = !open;
            if (membrane != null && openLook != null && lockedLook != null) membrane.sharedMaterial = open ? openLook : lockedLook;
        }

        private void Awake() => GetComponent<Collider>().isTrigger = true;
        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        private void OnTriggerEnter(Collider other) => Pass(other);

        // Also while you stay in it, so a gate that opens with you already inside it still takes you.
        // The session ignores repeats while the next zone loads.
        private void OnTriggerStay(Collider other) => Pass(other);

        private void Pass(Collider other)
        {
            if (!IsOpen) return;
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
