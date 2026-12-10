using System;
using System.Collections.Generic;
using Lysogenic.Infection;
using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>
    /// The bacterium's jackpot (Phase 18.3, decided 2026-12-10, GDD 6.12): a golden patch of wall beside each jackpot
    /// cell, with three breathing rings. Planting on it works like a jackpot cell's lock: it only takes on breaths in,
    /// a ring a held breath in, three in a row (a missed one puts them out). The colony it grows starts full-grown,
    /// and it pays like a jackpot. Once used it goes plain, and the save remembers it.
    /// </summary>
    public sealed class GoldenPatch : MonoBehaviour, IRingHolder
    {
        private static readonly List<GoldenPatch> AllPatches = new();

        [Tooltip("How close to its middle you must be crawling to plant on it, m.")]
        [SerializeField] private float reach = 2f;
        [SerializeField] private Renderer disc;

        public static IReadOnlyList<GoldenPatch> All => AllPatches;
        /// <summary>A colony took on this patch.</summary>
        public static event Action<GoldenPatch> Used;

        public bool IsUsed { get; private set; }
        public int RingsLit { get; set; }
        public float RingProgress { get; set; }
        public bool ShowsRings => !IsUsed;
        /// <summary>Where on the wall it is.</summary>
        public Vector3 Point => transform.position;
        /// <summary>Out of the wall, into the open.</summary>
        public Vector3 Normal => transform.forward;
        public float Reach => reach;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            AllPatches.Clear();
            Used = null;
        }

        public void Configure(Renderer look, float plantReach)
        {
            disc = look;
            reach = plantReach;
        }

        private void OnEnable() => AllPatches.Add(this);
        private void OnDisable() => AllPatches.Remove(this);

        /// <summary>The unused patch whose middle is within its reach of <paramref name="at"/>, or null.</summary>
        public static GoldenPatch At(Vector3 at)
        {
            GoldenPatch best = null;
            float bd = float.MaxValue;
            foreach (GoldenPatch p in AllPatches)
            {
                if (p == null || p.IsUsed) continue;
                float d = (p.Point - at).sqrMagnitude;
                if (d <= p.reach * p.reach && d < bd) { bd = d; best = p; }
            }
            return best;
        }

        /// <summary>A colony took here: it goes plain.</summary>
        public void Use()
        {
            if (IsUsed) return;
            SetUsed(true);
            Used?.Invoke(this);
        }

        /// <summary>Loading a save: used or not, without paying again.</summary>
        public void SetUsed(bool used)
        {
            IsUsed = used;
            RingsLit = 0;
            RingProgress = 0f;
            if (disc != null) disc.enabled = !used;
        }
    }
}
