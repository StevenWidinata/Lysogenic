using System;
using Lysogenic.Audio;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Movement;
using Lysogenic.Progression;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lysogenic.Combat
{
    /// <summary>
    /// The current virus's basic attack: a short dash that hits with your spike, at the soft-locked cell (or straight
    /// ahead). The first cell it meets is knocked back and left dizzy, and you bounce off. How it hits depends on the
    /// spike you're wearing (<see cref="CombatMath.Ram"/>): the Wedge pierces, the Block shoves, the Star spreads.
    /// The ram winds up for a tenth of a second first (decided 2026-12-17): you pull back, then lunge at wherever the
    /// cell is by then. A dash, a hit or anything grabbing you during the wind-up calls it off, with no cooldown.
    /// The shape-shifter does a <b>quick jab</b> instead: faster, shorter and quicker to repeat, for a point of
    /// damage with any spike (<see cref="CombatMath.Jab"/>). The jab and the bacterium's tail lash go off at once.
    /// </summary>
    [RequireComponent(typeof(SwimController))]
    public sealed class SpikeRam : MonoBehaviour
    {
        [SerializeField] private Transform cameraTransform;
        [Tooltip("Seconds the ram pulls back before it goes (the jab and the tail lash don't).")]
        [SerializeField] private float windUp = 0.1f;
        [Tooltip("How fast the ram carries you, m/s.")]
        [SerializeField] private float speed = 14f;
        [Tooltip("How long the ram lasts if it hits nothing, s.")]
        [SerializeField] private float duration = 0.25f;
        [Tooltip("Seconds after a ram before the next.")]
        [SerializeField] private float cooldown = 0.45f;
        [Tooltip("How far past touching your spike reaches, m.")]
        [SerializeField] private float reach = 0.4f;
        [Tooltip("How fast you bounce back off what you hit, m/s.")]
        [SerializeField] private float bounce = 4f;
        [Tooltip("Seconds nothing can catch you after a ram lands.")]
        [SerializeField] private float landedGrace = 0.5f;
        [Header("Quick jab (the shape-shifter)")]
        [Tooltip("Faster and shorter than the ram: about 2.8 m against 3.5 m.")]
        [SerializeField] private float jabSpeed = 20f;
        [SerializeField] private float jabDuration = 0.14f;
        [SerializeField] private float jabCooldown = 0.25f;
        [Header("Tail lash (the bacterium)")]
        [Tooltip("Seconds after a lash before the next.")]
        [SerializeField] private float lashCooldown = 0.6f;

        private SwimController swimmer;
        private DockingController docker;
        private ImmuneTarget target;
        private SoftLock softLock;
        private InputAction ram;
        private Vector3 direction;
        private float endsAt = -1f;
        private float readyAt;
        private bool winding;
        private float windStartedAt = -100f;

        public bool IsRamming => Time.time < endsAt;
        /// <summary>Pulling back, about to lunge (the ram only).</summary>
        public bool IsWindingUp => winding;
        public float WindUpTime => windUp;
        /// <summary>0..1 through the wind-up, or 0 when there isn't one.</summary>
        public float WindUpProgress => winding ? Mathf.Clamp01((Time.time - windStartedAt) / Mathf.Max(0.001f, windUp)) : 0f;
        /// <summary>How long the lunge (or jab) under way lasts if it hits nothing, s.</summary>
        public float LungeTime => QuickJab ? jabDuration : duration;
        /// <summary>Which way you're ramming, or last did.</summary>
        public Vector3 Direction => direction;
        /// <summary>1 or -1: which side the last lash whipped round to. It alternates.</summary>
        public float LashSide { get; private set; } = -1f;
        public bool IsReady => Time.time >= readyAt && !IsRamming && !winding;
        public float ReadyAt => readyAt;
        public float Cooldown => QuickJab ? jabCooldown : TailLash ? lashCooldown : cooldown;
        /// <summary>You're the shape-shifter: your basic attack is the quick jab.</summary>
        public static bool QuickJab => PlayerSpecies.Current.Attack == BasicAttack.QuickJab;
        /// <summary>You're the bacterium: your basic attack is the tail lash, a sweep where you are.</summary>
        public static bool TailLash => PlayerSpecies.Current.Attack == BasicAttack.TailLash;
        /// <summary>A lash went off: which way, and how many immune cells it caught.</summary>
        public event Action<Vector3, int> Lashed;
        public float LastLashAt { get; private set; } = -100f;
        public float LastRamAt { get; private set; } = -100f;
        /// <summary>The cell your last ram hit first, and when.</summary>
        public ImmuneAgent LastHit { get; private set; }
        public float LastHitAt { get; private set; } = -100f;
        /// <summary>A ram landed: the cell it hit first, how it hit, and how many cells it hit in all.</summary>
        public event Action<ImmuneAgent, RamStats, int> Landed;

        public void Configure(Transform cam) => cameraTransform = cam;

        private void Awake()
        {
            swimmer = GetComponent<SwimController>();
            docker = GetComponent<DockingController>();
            target = GetComponent<ImmuneTarget>();
            softLock = GetComponent<SoftLock>();
            ram = InputSystem.actions.FindAction("Player/Ram", false);
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        }

        private void Update()
        {
            if (ram != null && ram.WasPressedThisFrame()) TryRam();
        }

        private void OnDisable() => winding = false;

        private void FixedUpdate()
        {
            if (winding) WindUpStep();
            if (!IsRamming) return;
            ImmuneAgent first = FirstInReach();
            if (first != null) Land(first);
        }

        /// <summary>Start a ram if you can (free, swimming or crawling, not on cooldown). Returns true if it started.</summary>
        public bool TryRam()
        {
            if (!IsReady || Busy) return false;
            Aim();
            if (TailLash) return Lash();
            if (QuickJab || windUp <= 0f) return Launch();
            if (swimmer.IsBursting) return false;
            winding = true;
            windStartedAt = Time.time;
            readyAt = windStartedAt + windUp + duration + cooldown;
            return true;
        }

        /// <summary>At the soft-locked cell, or where the camera looks.</summary>
        private void Aim()
        {
            Transform cam = cameraTransform != null ? cameraTransform : transform;
            if (softLock != null) softLock.Refresh();
            ImmuneAgent locked = softLock != null ? softLock.Target : null;
            direction = CombatMath.RamDirection(transform.position, locked != null ? (Vector3?)locked.transform.position : null, cam.forward);
        }

        private void WindUpStep()
        {
            // Something got in first: you dashed, were hit, grabbed or popped, or started docking.
            bool off = Busy || swimmer.IsBursting
                || (target != null && (target.LastStruckAt >= windStartedAt || target.LastPoppedAt >= windStartedAt));
            if (!off && Time.time < windStartedAt + windUp) return;
            winding = false;
            if (!off)
            {
                Aim();
                if (Launch()) return;
            }
            readyAt = Time.time;
        }

        private bool Launch()
        {
            bool jab = QuickJab;
            float howFast = jab ? jabSpeed : speed, howLong = jab ? jabDuration : duration;
            if (swimmer.IsBursting || !swimmer.Burst(direction * howFast, howLong)) return false;
            endsAt = Time.time + howLong;
            readyAt = endsAt + (jab ? jabCooldown : cooldown);
            LastRamAt = Time.time;
            Sound.Play(Sfx.Ram, jab ? 0.35f : 0.5f);
            return true;
        }

        /// <summary>
        /// The tail lash: no dash, a wide sweep where you are. Every immune cell in the arc takes a point of damage
        /// and a big shove (<see cref="CombatMath.Lash"/>); the nearest counts as the one you hit.
        /// </summary>
        private bool Lash()
        {
            RamStats stats = LevelMath.Ram(CombatMath.Lash, Experience.Level);
            Vector3 from = transform.position;
            ImmuneAgent first = null;
            float firstD = float.MaxValue;
            int hitCount = 0;
            var all = new System.Collections.Generic.List<ImmuneAgent>(ImmuneAgent.All);
            foreach (ImmuneAgent a in all)
            {
                if (a == null || !a.CanBeHit) continue;
                if (!CombatMath.InArc(from, direction, a.transform.position, a.BodyRadius + (target != null ? target.Radius : 0.45f),
                        CombatMath.LashReach, CombatMath.LashHalfAngle)) continue;
                a.TakeRam(stats.Damage, from, stats.Knockback, stats.Stun);
                hitCount++;
                float d = (a.transform.position - from).sqrMagnitude;
                if (d < firstD) { firstD = d; first = a; }
            }
            LashSide = -LashSide;
            readyAt = Time.time + lashCooldown;
            LastRamAt = LastLashAt = Time.time;
            Sound.Play(Sfx.Ram, 0.45f);
            Lashed?.Invoke(direction, hitCount);
            if (first == null) return true;
            if (target != null) target.SafeFor(landedGrace * 0.5f);
            LastHit = first;
            LastHitAt = Time.time;
            Sound.Play(first.LastHitWeakSpot ? Sfx.WeakHit : Sfx.Hit, 0.7f);
            NoiseEvents.Emit(first.transform.position, NoiseEvents.Rammed);
            Landed?.Invoke(first, stats, hitCount);
            return true;
        }

        private bool Busy => swimmer.IsHeld || swimmer.Riding != null
            || (target != null && (target.IsSwallowed || target.JustBrokeFree))
            || (docker != null && docker.IsBusy);

        private ImmuneAgent FirstInReach()
        {
            float me = target != null ? target.Radius : 0.45f;
            ImmuneAgent best = null;
            float bestD = float.MaxValue;
            foreach (ImmuneAgent a in ImmuneAgent.All)
            {
                if (a == null || !a.CanBeHit) continue;
                float d = Vector3.Distance(transform.position, a.transform.position);
                if (d > a.BodyRadius + me + reach || d >= bestD) continue;
                best = a;
                bestD = d;
            }
            return best;
        }

        private void Land(ImmuneAgent first)
        {
            ReceptorShape spike = docker != null ? docker.Spike : ReceptorShape.Wedge;
            RamStats stats = LevelMath.Ram(CombatMath.Hit(spike, QuickJab), Experience.Level);
            Vector3 from = transform.position;
            Vector3 at = first.transform.position;
            first.TakeRam(stats.Damage, from, stats.Knockback, stats.Stun);
            int hitCount = 1;
            if (stats.Spread > 0f)
            {
                // The Star's points catch the cells beside it too, a little more gently.
                var others = new System.Collections.Generic.List<ImmuneAgent>(ImmuneAgent.All);
                foreach (ImmuneAgent a in others)
                {
                    if (a == null || a == first || !a.CanBeHit) continue;
                    if ((a.transform.position - at).sqrMagnitude > stats.Spread * stats.Spread) continue;
                    a.TakeRam(stats.Damage, from, stats.Knockback * 0.75f, stats.Stun);
                    hitCount++;
                }
            }
            endsAt = -1f;
            swimmer.EndBurst(-direction * bounce);
            if (target != null) target.SafeFor(landedGrace);
            LastHit = first;
            LastHitAt = Time.time;
            Sound.Play(first.LastHitWeakSpot ? Sfx.WeakHit : Sfx.Hit, 0.7f);
            NoiseEvents.Emit(at, NoiseEvents.Rammed);
            Landed?.Invoke(first, stats, hitCount);
        }
    }
}
