using System;
using Lysogenic.Audio;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Progression;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lysogenic.Species
{
    /// <summary>
    /// Your species' skill (C) and ultimate (V), and switching species while you rest in a resting cell (T) (GDD 3.3).
    /// The skill has a cooldown; the ultimate charges by playing (<see cref="PlayerSpecies"/>). Neither works while
    /// you're docking, inside a cell, resting, absorbing a chest or swallowed.
    ///
    /// The virus: <b>Decoys</b> sheds three short-lived copies that swim off and wait, and immune cells go after them;
    /// <b>Lytic storm</b> bursts every sleeping cell of yours nearby and sends every copy at the nearest immune cells,
    /// loudly.
    /// </summary>
    public sealed class SpeciesAbilities : MonoBehaviour
    {
        [Header("Decoys (the virus's skill)")]
        [SerializeField] private int decoys = 3;
        [Tooltip("How far the decoys swim off, m.")]
        [SerializeField] private float decoyDistance = 7f;
        [Header("Lytic storm (the virus's ultimate)")]
        [Tooltip("Your sleeping cells within this distance burst, m.")]
        [SerializeField] private float stormBurstRange = 30f;
        [Tooltip("Copies go after immune cells within this distance of them, m.")]
        [SerializeField] private float stormAttackRange = 25f;
        [SerializeField] private float stormSeconds = 8f;
        [Tooltip("How much the storm raises the zone's alert (0..1).")]
        [SerializeField] private float stormAlert = 0.6f;

        private InputAction skill, ultimate, swap;
        private DockingController docker;
        private ImmuneTarget target;
        private SwarmController swarm;
        private float skillReadyAt = -1f;

        /// <summary>A skill or ultimate was used: its name.</summary>
        public static event Action<string> Used;
        /// <summary>You switched species at a resting cell.</summary>
        public static event Action<SpeciesInfo> Switched;

        public float SkillCooldownLeft => Mathf.Max(0f, skillReadyAt - Time.time);
        public bool SkillReady => SkillCooldownLeft <= 0f;
        /// <summary>Free to use an ability: not docking, in a cell, resting, absorbing or swallowed.</summary>
        public bool CanAct => isActiveAndEnabled && (docker == null || !docker.IsBusy) && (target == null || !target.IsSwallowed);
        /// <summary>Resting inside a resting cell, where you can switch species.</summary>
        public bool CanSwitch => docker != null && docker.IsRestingInside;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Used = null;
            Switched = null;
        }

        private void Awake()
        {
            skill = InputSystem.actions.FindAction("Player/Skill", true);
            ultimate = InputSystem.actions.FindAction("Player/Ultimate", true);
            swap = InputSystem.actions.FindAction("Player/SwapSpike", true);
            docker = GetComponent<DockingController>();
            target = GetComponent<ImmuneTarget>();
            swarm = GetComponent<SwarmController>();
        }

        private void OnEnable()
        {
            HostCell.Taken += OnCellTaken;
            ImmuneAgent.AnyPopped += OnPopped;
            SneakExp.SlippedPast += OnSlippedPast;
        }

        private void OnDisable()
        {
            HostCell.Taken -= OnCellTaken;
            ImmuneAgent.AnyPopped -= OnPopped;
            SneakExp.SlippedPast -= OnSlippedPast;
        }

        private static void OnCellTaken(HostCell cell, ReceptorShape spike) => PlayerSpecies.AddCharge(PlayerSpecies.ChargePerInfection);
        private static void OnPopped(ImmuneAgent agent) => PlayerSpecies.AddCharge(PlayerSpecies.ChargePerPop);
        private static void OnSlippedPast(ImmuneAgent agent, int exp) => PlayerSpecies.AddCharge(PlayerSpecies.ChargePerSlipPast);

        private void Update()
        {
            if (Time.timeScale <= 0f) return;
            if (CanSwitch && swap.WasPressedThisFrame()) SwitchNext();
            if (skill.WasPressedThisFrame()) TrySkill();
            if (ultimate.WasPressedThisFrame()) TryUltimate();
        }

        /// <summary>Switch to the next species you can play (only while resting). False if there's none.</summary>
        public bool SwitchNext()
        {
            if (!CanSwitch) return false;
            string next = SpeciesCatalog.Next(PlayerSpecies.CurrentId, Experience.Level);
            if (!PlayerSpecies.Switch(next)) return false;
            skillReadyAt = -1f;
            PlaceholderSfx.Play(Sfx.Fit, 0.6f);
            Switched?.Invoke(PlayerSpecies.Current);
            return true;
        }

        /// <summary>Use your species' skill, if it's ready and you're free to. Also how tests press it.</summary>
        public bool TrySkill()
        {
            if (!CanAct || !SkillReady) return false;
            SpeciesInfo s = PlayerSpecies.Current;
            bool used = s.Id switch
            {
                SpeciesCatalog.Virus => Decoys(),
                _ => false,
            };
            if (!used) return false;
            skillReadyAt = Time.time + s.SkillCooldown;
            Used?.Invoke(s.Skill);
            return true;
        }

        /// <summary>Fire your species' ultimate, if it's charged and you're free to. Also how tests press it.</summary>
        public bool TryUltimate()
        {
            if (!CanAct || !PlayerSpecies.UltimateReady) return false;
            SpeciesInfo s = PlayerSpecies.Current;
            bool used = s.Id switch
            {
                SpeciesCatalog.Virus => LyticStorm(),
                _ => false,
            };
            if (!used) return false;
            PlayerSpecies.SpendCharge();
            Used?.Invoke(s.Ultimate);
            return true;
        }

        // ---- The virus ----

        private bool Decoys()
        {
            if (swarm == null) return false;
            swarm.ShedDecoys(transform.position, decoys, decoyDistance);
            PlaceholderSfx.Play(Sfx.Send, 0.6f);
            return true;
        }

        private bool LyticStorm()
        {
            Vector3 at = transform.position;
            // Snapshot first: bursting changes the cells' states (and spawns the copies that then attack).
            var sleeping = new System.Collections.Generic.List<HostCell>();
            foreach (HostCell c in HostCell.Cells)
                if (c.State == HostCell.CellState.Sleeping && (c.transform.position - at).sqrMagnitude <= stormBurstRange * stormBurstRange)
                    sleeping.Add(c);
            foreach (HostCell c in sleeping) c.Burst();
            if (swarm != null) swarm.Storm(stormAttackRange, stormSeconds);
            Zone z = Zone.At(at);
            if (z != null) z.RaiseAlert(stormAlert);
            NoiseEvents.Emit(at, NoiseEvents.Burst);
            PlaceholderSfx.Play(Sfx.Burst, 0.9f);
            return true;
        }
    }
}
