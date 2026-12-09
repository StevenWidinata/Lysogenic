using System;
using System.Collections.Generic;
using Lysogenic.Immune;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lysogenic.Progression
{
    /// <summary>
    /// Exp for sneaking past immune cells (GDD 6.11): swim within a few metres of one that's watching for you, get
    /// round it and away without it ever noticing you (no "?", no chase, no ram), and it pays
    /// <see cref="LevelMath.ExpForSlipPast"/>, once per cell per visit. A cell that doesn't care about you (a T cell
    /// while your spike is fresh) doesn't count. Lives on the player; the exp goes straight to you, no bits.
    /// </summary>
    public sealed class SneakExp : MonoBehaviour
    {
        /// <summary>Above this, while it sees you, it has noticed you (the "?" moment starts here).</summary>
        public const float NoticedAwareness = 0.15f;

        [Tooltip("A pass starts this close to the cell's surface, m.")]
        [SerializeField] private float nearRange = 4f;
        [Tooltip("And ends (paid or not) this far from its surface, m.")]
        [SerializeField] private float clearRange = 9f;
        [Tooltip("Moving further than this in one frame is a teleport (a dev key, a respawn), not swimming past, m.")]
        [SerializeField] private float jumpDistance = 10f;

        private readonly Dictionary<ImmuneAgent, SneakPass> passes = new();
        private readonly List<ImmuneAgent> gone = new();
        private ImmuneTarget me;
        private int popsSeen;
        private Vector3 lastAt;
        private bool started;

        /// <summary>You slipped past this cell and got this much exp.</summary>
        public static event Action<ImmuneAgent, int> SlippedPast;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => SlippedPast = null;

        public float NearRange => nearRange;
        public float ClearRange => clearRange;

        /// <summary>Whether you've already been paid for slipping past this cell this visit.</summary>
        public bool PaidFor(ImmuneAgent cell) => cell != null && passes.TryGetValue(cell, out SneakPass p) && p.Paid;

        private void Awake() => me = GetComponent<ImmuneTarget>();

        private void Start() => popsSeen = me != null ? me.Pops : 0;

        private void OnEnable() => SceneManager.sceneUnloaded += OnSceneUnloaded;
        private void OnDisable() => SceneManager.sceneUnloaded -= OnSceneUnloaded;

        private void Update()
        {
            // Popped and sent back to a resting cell, or moved there in a blink: whatever you were part way past
            // doesn't count.
            Vector3 at = transform.position;
            bool jumped = started && (at - lastAt).sqrMagnitude > jumpDistance * jumpDistance;
            lastAt = at;
            started = true;
            if (jumped || (me != null && me.Pops != popsSeen))
            {
                popsSeen = me != null ? me.Pops : 0;
                foreach (SneakPass p in passes.Values) p.Cancel();
            }

            foreach (ImmuneAgent a in ImmuneAgent.All)
            {
                if (a == null || (!a.WatchesForYou && !passes.ContainsKey(a))) continue;
                if (!passes.TryGetValue(a, out SneakPass pass))
                {
                    pass = new SneakPass();
                    passes.Add(a, pass);
                }
                if (pass.Paid) continue;
                // A cell that stops caring part way (you swapped to a fresh spike) spoils nothing, but pays nothing.
                if (!a.WatchesForYou) { pass.Cancel(); continue; }

                float reach = a.BodyRadius + (me != null ? me.Radius : 0.45f);
                SneakPass.Result r = pass.Step(at - a.transform.position, Noticed(a), reach + nearRange, reach + clearRange);
                if (r != SneakPass.Result.Slipped) continue;
                Experience.Gain(LevelMath.ExpForSlipPast, "slipped past");
                SlippedPast?.Invoke(a, LevelMath.ExpForSlipPast);
            }
        }

        /// <summary>It has noticed you, is after you or fighting you, or you hit it.</summary>
        public static bool Noticed(ImmuneAgent a) =>
            a.IsPopped || a.IsStunned || a.IsHunting || a.IsHolding || a.IsRecovering
            || a.State == ImmuneAgent.Mode.Suspicious
            || (a.SeesPlayer && a.Awareness > NoticedAwareness);

        private void OnSceneUnloaded(Scene scene)
        {
            gone.Clear();
            foreach (ImmuneAgent a in passes.Keys) if (a == null) gone.Add(a);
            foreach (ImmuneAgent a in gone) passes.Remove(a);
        }
    }
}
