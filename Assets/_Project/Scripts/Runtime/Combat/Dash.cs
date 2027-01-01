using System;
using Lysogenic.Audio;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Movement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lysogenic.Combat
{
    /// <summary>
    /// A quick burst in the direction you're steering (straight ahead if you aren't), untouchable for a split
    /// second, then a short cooldown. Dash right as an attack is about to land (the end of its warning, or a lunge
    /// about to reach you) and it's a <b>perfect dodge</b>: time slows for a moment and you stay untouchable longer.
    /// </summary>
    [RequireComponent(typeof(SwimController))]
    public sealed class Dash : MonoBehaviour
    {
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private float speed = 15f;
        [SerializeField] private float duration = 0.18f;
        [Tooltip("Seconds you can't be hit or caught from the start of a dash.")]
        [SerializeField] private float untouchable = 0.3f;
        [Tooltip("Seconds after a dash before the next.")]
        [SerializeField] private float cooldown = 0.8f;
        [Header("Perfect dodge")]
        [Tooltip("How slow time runs after a perfect dodge (1 = normal).")]
        [SerializeField, Range(0.1f, 1f)] private float slowScale = 0.3f;
        [Tooltip("How long time stays slow, in real seconds.")]
        [SerializeField] private float slowFor = 1f;
        [Tooltip("Seconds you can't be hit after a perfect dodge (game time).")]
        [SerializeField] private float perfectUntouchable = 0.6f;

        private SwimController swimmer;
        private DockingController docker;
        private ImmuneTarget target;
        private InputAction dash;
        private float readyAt, secondAt = -1f;

        public bool IsReady => Time.time >= readyAt;
        public float ReadyAt => readyAt;
        public float Cooldown => cooldown;
        public float LastDashAt { get; private set; } = -100f;
        public bool IsUntouchable => Time.time < LastDashAt + untouchable;
        public float LastPerfectAt { get; private set; } = -100f;
        public event Action<Vector3> Dashed;
        /// <summary>A dash just as an attack was about to land: the attacker.</summary>
        public event Action<ImmuneAgent> PerfectDodged;

        public void Configure(Transform cam) => cameraTransform = cam;

        private void Awake()
        {
            swimmer = GetComponent<SwimController>();
            docker = GetComponent<DockingController>();
            target = GetComponent<ImmuneTarget>();
            dash = InputSystem.actions.FindAction("Player/Dash", false);
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        }

        private void Update()
        {
            if (dash != null && dash.WasPressedThisFrame()) TryDash();
        }

        /// <summary>Dash where you're steering, or along <paramref name="direction"/> if given. Returns true if it started.</summary>
        public bool TryDash(Vector3? direction = null)
        {
            if (!IsReady || swimmer.IsBursting || swimmer.IsHeld || swimmer.Riding != null) return false;
            if (target != null && (target.IsSwallowed || target.JustBrokeFree)) return false;
            if (docker != null && docker.IsBusy) return false;
            Transform cam = cameraTransform != null ? cameraTransform : transform;
            Vector3 dir = direction ?? (swimmer.Intent.sqrMagnitude > 0.01f ? swimmer.Intent : cam.forward);
            dir = dir.sqrMagnitude > 1e-6f ? dir.normalized : transform.forward;
            if (!swimmer.Burst(dir * speed, duration)) return false;
            LastDashAt = Time.time;
            readyAt = Time.time + duration + cooldown;
            if (Progression.Genome.DodgesTwice && Time.time >= secondAt)
            {
                // Second dodge: this one is free, the next has the whole wait after it.
                readyAt = Time.time + duration + 0.04f;
                secondAt = Time.time + duration * 2f + cooldown * 1.5f;
            }
            ImmuneAgent threat = Threat();
            if (target != null) target.SafeFor(threat != null ? perfectUntouchable : untouchable);
            Sound.Play(Sfx.Dash, 0.5f);
            Dashed?.Invoke(dir);
            if (threat != null)
            {
                LastPerfectAt = Time.time;
                SlowMotion.Trigger(slowScale, slowFor);
                Sound.Play(Sfx.Perfect, 0.6f);
                threat.BreakChain();
                PerfectDodged?.Invoke(threat);
            }
            return true;
        }

        /// <summary>The immune cell whose attack was about to land on you, if any.</summary>
        private ImmuneAgent Threat()
        {
            Vector3 at = transform.position;
            foreach (ImmuneAgent a in ImmuneAgent.All)
                if (a != null && a.CanBeHit && !a.IsStunned && a.ThreatensPerfectDodge(at)) return a;
            return null;
        }
    }
}
