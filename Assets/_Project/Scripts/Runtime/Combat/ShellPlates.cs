using System;
using Lysogenic.Infection;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Combat
{
    /// <summary>
    /// The player's health: plates on the capsid. Each hit knocks some off, with a short moment after it when nothing
    /// else can. They slowly grow back while you rest inside an infected cell, and a resting cell refills them all.
    /// With none left you're popped (see ImmuneTarget.Respawn).
    /// </summary>
    public sealed class ShellPlates : MonoBehaviour
    {
        [SerializeField] private int maxPlates = PlateMath.StartingPlates;
        [Tooltip("Plates grown back per second while inside an infected cell (0.17 = one every 6 s).")]
        [SerializeField] private float regrowPerSecond = 1f / 6f;
        [Tooltip("Seconds after a hit when no other hit lands.")]
        [SerializeField] private float hitGrace = 0.8f;

        private DockingController docker;
        private float safeUntil = -1f;

        public int Max => maxPlates;
        public int Current { get; private set; }
        /// <summary>How much of the next plate has grown back (0..1).</summary>
        public float RegrowProgress { get; private set; }
        public bool IsRegrowing => Current < maxPlates && InInfectedCell;
        public float LastHitAt { get; private set; } = -100f;
        public int LastHitPlates { get; private set; }
        public string LastHitBy { get; private set; }
        public float RegrowPerSecond => regrowPerSecond;
        private bool InInfectedCell => docker != null && docker.IsInside && docker.Cell != null;

        /// <summary>The number of plates changed.</summary>
        public event Action Changed;
        /// <summary>Plates were knocked off: how many.</summary>
        public event Action<int> Hit;
        /// <summary>The last plate came off.</summary>
        public event Action Popped;

        private void Awake()
        {
            docker = GetComponent<DockingController>();
            Current = maxPlates;
            if (docker != null) docker.EnteredRestingCell += OnRested;
        }

        private void OnDestroy()
        {
            if (docker != null) docker.EnteredRestingCell -= OnRested;
        }

        private void OnRested(RestingCell cell) => RefillAll();

        /// <summary>Tuning and tests: how many plates, how fast they regrow.</summary>
        public void Configure(int plates, float perSecond)
        {
            maxPlates = Mathf.Max(1, plates);
            regrowPerSecond = perSecond;
            Current = maxPlates;
            RegrowProgress = 0f;
        }

        /// <summary>
        /// Knock off <paramref name="plates"/>. Ignored just after another hit. Returns true if it landed; fires
        /// <see cref="Popped"/> when it takes the last plate.
        /// </summary>
        public bool TakeHit(int plates, string source)
        {
            if (plates <= 0 || Current <= 0 || Time.time < safeUntil) return false;
            Current = PlateMath.AfterHit(Current, plates);
            RegrowProgress = 0f;
            safeUntil = Time.time + hitGrace;
            LastHitAt = Time.time;
            LastHitPlates = plates;
            LastHitBy = source;
            Hit?.Invoke(plates);
            Changed?.Invoke();
            if (PlateMath.IsPopped(Current)) Popped?.Invoke();
            return true;
        }

        /// <summary>No hit lands for the next <paramref name="seconds"/>.</summary>
        public void SafeFor(float seconds) => safeUntil = Mathf.Max(safeUntil, Time.time + seconds);

        public void RefillAll()
        {
            RegrowProgress = 0f;
            if (Current == maxPlates) return;
            Current = maxPlates;
            Changed?.Invoke();
        }

        private void Update()
        {
            if (!IsRegrowing)
            {
                RegrowProgress = 0f;
                return;
            }
            int was = Current;
            (Current, RegrowProgress) = PlateMath.Regrow(Current, maxPlates, RegrowProgress, regrowPerSecond, Time.deltaTime);
            if (Current != was) Changed?.Invoke();
        }
    }
}
