using System;
using Lysogenic.Audio;
using Lysogenic.Combat;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Progression;
using Lysogenic.World;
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
    ///
    /// The shape-shifter: <b>Shift</b> grows your next spike anywhere, out in the open too, and antibodies drop off
    /// and lose you for a few seconds (even with only the Wedge grown, decided 2026-12-10); <b>New shape</b> makes
    /// every spike count as fresh for a while, so antibodies and T cells don't know you or your cells
    /// (<see cref="Disguise"/>).
    ///
    /// The bacterium: <b>Slime shield</b> raises a biofilm shield in front of you for a moment that stops hits and
    /// swallows from the front (<see cref="ImmuneTarget.RaiseShield"/>). <b>Bloom</b> (Phase 16.4) grows every colony
    /// near you a size at once and throws spores from each that start new seedling colonies on the walls nearby,
    /// loudly. Planting a colony charges the ultimate like taking a cell.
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
        [Header("Slime shield (the bacterium's skill)")]
        [Tooltip("Seconds the shield stays up.")]
        [SerializeField] private float shieldSeconds = 2f;
        [Header("Bloom (the bacterium's ultimate)")]
        [Tooltip("How much Bloom raises the zone's alert (0..1).")]
        [SerializeField] private float bloomAlert = 0.6f;

        private InputAction skill, ultimate, switchSpecies;
        private DockingController docker;
        private ImmuneTarget target;
        private SwarmController swarm;
        private float skillReadyAt = -1f;

        /// <summary>A skill or ultimate was used: its name.</summary>
        public static event Action<string> Used;
        /// <summary>You switched species at a resting cell.</summary>
        public static event Action<SpeciesInfo> Switched;
        /// <summary>A skill or ultimate couldn't be used just now: why, to show.</summary>
        public static event Action<string> Refused;
        /// <summary>Bloom went off: colonies that grew, spores thrown.</summary>
        public static event Action<int, int> Bloomed;

        /// <summary>How long skills take to come back, compared with usual: less once the liver is yours (28.4).</summary>
        public static float SkillWait { get; set; } = 1f;
        /// <summary>Seconds <paramref name="s"/>'s skill takes to come back, with all you've grown.</summary>
        public static float CooldownOf(SpeciesInfo s) => s.SkillCooldown * SkillWait * (s.Id == PlayerSpecies.CurrentId ? Genome.SkillShare : 1f);
        public float SkillCooldownLeft => Mathf.Max(0f, skillReadyAt - Time.time);
        public bool SkillReady => SkillCooldownLeft <= 0f;
        /// <summary>Free to use an ability: not docking, in a cell, resting, absorbing or swallowed.</summary>
        public bool CanAct => isActiveAndEnabled && (docker == null || !docker.IsBusy) && (target == null || !target.IsSwallowed);
        /// <summary>Resting inside a resting cell, where you can switch species.</summary>
        public bool CanSwitch => docker != null && docker.IsRestingInside;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            SkillWait = 1f;
            Used = null;
            Switched = null;
            Refused = null;
            Bloomed = null;
        }

        private void Awake()
        {
            skill = InputSystem.actions.FindAction("Player/Skill", true);
            ultimate = InputSystem.actions.FindAction("Player/Ultimate", true);
            switchSpecies = InputSystem.actions.FindAction("Player/Mutate", true);
            docker = GetComponent<DockingController>();
            target = GetComponent<ImmuneTarget>();
            swarm = GetComponent<SwarmController>();
            if (GetComponent<MutationPowers>() == null) gameObject.AddComponent<MutationPowers>();
        }

        private void OnEnable()
        {
            HostCell.Taken += OnCellTaken;
            ImmuneAgent.AnyPopped += OnPopped;
            SneakExp.SlippedPast += OnSlippedPast;
            Colony.Planted += OnColonyPlanted;
        }

        private void OnDisable()
        {
            HostCell.Taken -= OnCellTaken;
            ImmuneAgent.AnyPopped -= OnPopped;
            SneakExp.SlippedPast -= OnSlippedPast;
            Colony.Planted -= OnColonyPlanted;
        }

        private static void OnColonyPlanted(Colony c) => PlayerSpecies.AddCharge(PlayerSpecies.ChargePerInfection);

        private static void OnCellTaken(HostCell cell, ReceptorShape spike) => PlayerSpecies.AddCharge(PlayerSpecies.ChargePerInfection * Genome.CellCharge);
        private static void OnPopped(ImmuneAgent agent) => PlayerSpecies.AddCharge(PlayerSpecies.ChargePerPop);
        private static void OnSlippedPast(ImmuneAgent agent, int exp) => PlayerSpecies.AddCharge(PlayerSpecies.ChargePerSlipPast);

        private void Update()
        {
            if (Time.timeScale <= 0f) return;
            if (CanSwitch && switchSpecies.WasPressedThisFrame()) SwitchNext();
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
            Sound.Play(Sfx.Fit, 0.6f);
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
                SpeciesCatalog.ShapeShifter => Shift(),
                SpeciesCatalog.Bacterium => SlimeShield(),
                _ => false,
            };
            if (!used) return false;
            skillReadyAt = Time.time + CooldownOf(s);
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
                SpeciesCatalog.ShapeShifter => NewShape(),
                SpeciesCatalog.Bacterium => Bloom(),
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
            swarm.ShedDecoys(transform.position, decoys + Genome.ExtraDecoys, decoyDistance);
            Sound.Play(Sfx.Send, 0.6f);
            return true;
        }

        private bool LyticStorm()
        {
            Vector3 at = transform.position;
            // Snapshot first: bursting changes the cells' states (and spawns the copies that then attack).
            var sleeping = new System.Collections.Generic.List<HostCell>();
            foreach (HostCell c in HostCell.Cells)
                if (c.State == HostCell.CellState.Sleeping && (c.transform.position - at).sqrMagnitude <= stormBurstRange * stormBurstRange * Genome.StormReach * Genome.StormReach)
                    sleeping.Add(c);
            foreach (HostCell c in sleeping) c.Burst();
            if (swarm != null) swarm.Storm(stormAttackRange, stormSeconds);
            Zone z = Zone.At(at);
            if (z != null) z.RaiseAlert(stormAlert);
            NoiseEvents.Emit(at, NoiseEvents.Burst);
            Sound.Play(Sfx.Burst, 0.9f);
            return true;
        }

        // ---- The shape-shifter ----

        /// <summary>The spike the last Shift grew, or null if it had nothing to swap to.</summary>
        public ReceptorShape? LastShiftedTo { get; private set; }
        /// <summary>Seconds New shape lasts (30 with Lasting shape).</summary>
        public float NewShapeSeconds => Genome.NewShapeSeconds;

        private bool Shift()
        {
            // Growing a new spike sheds the antibodies stuck to the old one (ImmuneTarget listens).
            LastShiftedTo = docker != null && docker.ShiftSpike() ? docker.Spike : null;
            if (target != null) target.Shed();
            Disguise.LoseAntibodies(Genome.ShiftLostSeconds);
            if (Genome.LeavesOldSkin && swarm != null) swarm.ShedDecoys(transform.position, 1, 2.5f);
            Sound.Play(Sfx.Fit, 0.7f);
            return true;
        }

        // ---- The bacterium ----

        public float ShieldSeconds => shieldSeconds * Genome.ShieldTime;

        private bool SlimeShield()
        {
            if (target == null) return false;
            var look = GetComponentInChildren<Movement.PlayerVisual>();
            target.RaiseShield(ShieldSeconds, look != null ? look.transform : transform);
            Sound.Play(Sfx.Fit, 0.6f);
            return true;
        }

        /// <summary>
        /// Every colony within <see cref="Genome.BloomRange"/> (30 m, 45 with Wide bloom) grows a size, and each throws
        /// <see cref="Genome.BloomSpores"/> spores to free wall nearby that grow into seedlings (as long as the zone
        /// has room). Loud, like the lytic storm. Needs a colony in range, or the charge is kept.
        /// </summary>
        private bool Bloom()
        {
            Vector3 at = transform.position;
            float range = Genome.BloomRange;
            var near = new System.Collections.Generic.List<Colony>();
            foreach (Colony c in Colony.All)
                if ((c.transform.position - at).sqrMagnitude <= range * range) near.Add(c);
            if (near.Count == 0)
            {
                Refused?.Invoke($"Bloom needs one of your colonies within {range:0} m.");
                return false;
            }
            int grew = 0, spores = 0;
            foreach (Colony c in near)
            {
                if (c.GrowBy(1)) grew++;
                for (int i = 0; i < Genome.BloomSpores; i++)
                {
                    if (!Colony.ZoneHasRoom(c.Zone)) break;
                    if (!Colony.FindSpot(c.transform.position, c.Normal, ColonyMath.SporeMin, ColonyMath.SporeMax, out Vector3 p, out Vector3 n)) continue;
                    c.Throw(p, n, Colony.Origin.Spore);
                    spores++;
                }
            }
            Zone z = Zone.At(at);
            if (z != null) z.RaiseAlert(bloomAlert);
            NoiseEvents.Emit(at, NoiseEvents.Burst);
            Sound.Play(Sfx.Burst, 0.8f);
            Bloomed?.Invoke(grew, spores);
            // A colony in a boss's arena bursts spores at it: it stalls, once a stage (17.4).
            if (Boss.Current != null) Boss.Current.BloomNear(at, range);
            return true;
        }

        private bool NewShape()
        {
            Disguise.WearNewShape(Genome.NewShapeSeconds);
            if (target != null) target.Shed();
            Sound.Play(Sfx.Fit, 0.9f);
            return true;
        }
    }
}
