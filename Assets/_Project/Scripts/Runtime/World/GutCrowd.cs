using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>
    /// A patch of the gut's wall and the bacteria that live on it (Phase 27.2). The Locals work for the body: they shove
    /// swimmers off and sting whoever hangs on. The Squatters only want room, and you're hard to spot among them. When
    /// phages have eaten a patch of Locals bare, the Squatters move in, and that's saved.
    /// </summary>
    public sealed class GutCrowd : MonoBehaviour, IFlowSource
    {
        public enum Side { Locals, Squatters }

        public const string Source = "The Locals";
        private static readonly List<GutCrowd> all = new();

        [SerializeField] private Side side;
        [SerializeField] private float radius = 5f;
        [SerializeField] private Transform locals, squatters;

        private float strength = 1f, bare = -1f, gaveAt = -1000f;
        private Side next = Side.Squatters;

        /// <summary>Filling up a patch they've just moved into.</summary>
        private bool growing;

        public static IReadOnlyList<GutCrowd> All => all;
        /// <summary>The Squatters took over a patch of the Locals'.</summary>
        public static event Action<GutCrowd> Turned;

        /// <summary>
        /// You carry a gene from the Squatters (27.3): the next cell opens whatever its receptor, or the bacterium's next
        /// colony starts a size bigger. It lasts until it's used, or until you leave the gut.
        /// </summary>
        public static bool HasGene { get; private set; }
        /// <summary>This patch has a gene to give you now.</summary>
        public bool CanGive => side == Side.Squatters && strength >= 1f && !HasGene && Time.time - gaveAt >= GutCrowdMath.NextGene;

        public Side Holds => side;
        public float Radius => radius;
        /// <summary>How much of the crowd is there, 0 to 1.</summary>
        public float Strength => strength;
        public bool IsBare => bare >= 0f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            all.Clear();
            Turned = null;
            HasGene = false;
        }

        public void Configure(Side holder, float size, Transform localsView, Transform squattersView)
        {
            side = holder;
            radius = size;
            locals = localsView;
            squatters = squattersView;
            Show();
        }

        private void OnEnable()
        {
            all.Add(this);
            FlowField.Register(this);
            Show();
        }

        private void OnDisable()
        {
            all.Remove(this);
            if (all.Count == 0) HasGene = false;
            FlowField.Unregister(this);
        }

        /// <summary>From a save: the Squatters have had this one for a while.</summary>
        public void SetTurned()
        {
            side = Side.Squatters;
            strength = 1f;
            bare = -1f;
            Show();
        }

        /// <summary>Swap genes with them. False if they have none to give, or you still carry one.</summary>
        public bool Give()
        {
            if (!CanGive) return false;
            gaveAt = Time.time;
            HasGene = true;
            return true;
        }

        public static void UseGene() => HasGene = false;

        /// <summary>Eaten from the inside. True once there's nothing left of them.</summary>
        public bool Eat(float share)
        {
            if (side != Side.Locals || IsBare) return true;
            strength = Mathf.Max(0f, strength - share);
            growing = false;
            if (strength > 0f) { Show(); return false; }
            Clear(Side.Squatters);
            return true;
        }

        /// <summary>The Squatters here took a spray for you (27.4): they're gone, and the Locals move in.</summary>
        public void WipeOut()
        {
            if (side == Side.Squatters && !IsBare) Clear(Side.Locals);
        }

        /// <summary>The Locals hold this one again, at full strength, whoever had it (the finale, 27.5).</summary>
        public void DigIn()
        {
            side = Side.Locals;
            strength = 1f;
            bare = -1f;
            growing = false;
            Show();
        }

        private void Clear(Side then)
        {
            strength = 0f;
            bare = 0f;
            next = then;
            Show();
        }

        private void Update()
        {
            if (IsBare)
            {
                bare += Time.deltaTime;
                if (bare < GutCrowdMath.Bare) return;
                bare = -1f;
                side = next;
                if (side == Side.Squatters) Turned?.Invoke(this);
                growing = true;
            }
            // Locals being eaten don't grow back; a patch they've just moved into fills up.
            if (strength >= 1f) growing = false;
            if (!growing || IsBare) return;
            strength = Mathf.Min(1f, strength + Time.deltaTime / GutCrowdMath.FillSeconds);
            Show();
        }

        private void Show()
        {
            Show(locals, side == Side.Locals);
            Show(squatters, side == Side.Squatters);
        }

        private void Show(Transform view, bool here)
        {
            if (view == null) return;
            bool on = here && strength > 0.01f;
            if (view.gameObject.activeSelf != on) view.gameObject.SetActive(on);
            // They thin out towards the wall.
            view.localScale = new Vector3(1f, Mathf.Lerp(0.15f, 1f, strength), 1f);
        }

        public bool Covers(Vector3 position) => (position - transform.position).sqrMagnitude < radius * radius;

        /// <summary>The crowd of that side you're in the thick of, or null.</summary>
        public static GutCrowd At(Vector3 position, Side of)
        {
            foreach (GutCrowd c in all)
                if (c.side == of && !c.IsBare && c.strength > 0.3f && c.Covers(position)) return c;
            return null;
        }

        /// <summary>The nearest patch the Locals still hold within <paramref name="range"/>, or null.</summary>
        public static GutCrowd NearestLocals(Vector3 position, float range)
        {
            GutCrowd best = null;
            float nearest = range * range;
            foreach (GutCrowd c in all)
            {
                float d = (c.transform.position - position).sqrMagnitude;
                if (c.side != Side.Locals || c.IsBare || d >= nearest) continue;
                nearest = d;
                best = c;
            }
            return best;
        }

        public bool TrySample(Vector3 position, out Vector3 flow)
        {
            flow = Vector3.zero;
            if (side != Side.Locals || IsBare) return false;
            Vector3 off = position - transform.position;
            float d = off.magnitude;
            if (d >= radius) return false;
            // Off the wall, and off their patch.
            flow = (off / Mathf.Max(0.01f, d) + transform.up).normalized * GutCrowdMath.ShoveAt(d, radius, strength);
            return true;
        }
    }
}
