using System.Collections.Generic;
using Lysogenic.Immune;
using UnityEngine;

namespace Lysogenic.Infection
{
    /// <summary>
    /// A playable area (a room now, an organ's zone later). Cells under it count toward its infection percentage,
    /// which will open the organ's set piece once it passes a threshold. It also keeps the zone's alert meter:
    /// noise inside it and immune agents seeing you push it up; it settles while you stay out of sight.
    /// </summary>
    public sealed class Zone : MonoBehaviour
    {
        private static readonly List<Zone> All = new();

        [SerializeField] private string displayName = "Zone";
        [Tooltip("Size of the box (centred on this object) that counts as being in the zone.")]
        [SerializeField] private Vector3 size = new(40f, 20f, 40f);
        [Tooltip("Where you come back if you're caught before infecting any cell here.")]
        [SerializeField] private Transform spawnPoint;
        [Tooltip("An organ (not the bloodstream): entering it marks the point an organ restart goes back to.")]
        [SerializeField] private bool isOrgan;

        [Header("Alert")]
        [Tooltip("Alert gained per second while an immune cell can see you.")]
        [SerializeField] private float seenRate = 0.25f;
        [Tooltip("Alert lost per second once things have been quiet for a while.")]
        [SerializeField] private float decayRate = 0.035f;
        [Tooltip("Alert lost per second while you're hidden inside a cell.")]
        [SerializeField] private float hiddenDecayRate = 0.09f;
        [Tooltip("Seconds of quiet before the alert starts to fall.")]
        [SerializeField] private float quietDelay = 4f;

        /// <summary>
        /// How much alert anything adds, everywhere: 1, or less once the heart is yours (25.4). The blood carries the
        /// alarm, and a heart you've taken doesn't hurry it along.
        /// </summary>
        public static float AlertGain { get; set; } = 1f;
        /// <summary>How fast alarms calm down everywhere, compared with usual (the brain's reward, 30.4).</summary>
        public static float Calming { get; set; } = 1f;

        private AlertMeter alert = new();
        private bool seenThisFrame;

        public string DisplayName => displayName;
        public Transform SpawnPoint => spawnPoint;
        public bool IsOrgan => isOrgan;

        public void SetOrgan(bool organ) => isOrgan = organ;
        public float Alert => alert.Value;
        public AlertLevel AlertLevel => alert.Level;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            All.Clear();
            AlertGain = 1f;
            Calming = 1f;
        }

        public void Configure(string zoneName, Vector3 boxSize, Transform spawn)
        {
            displayName = zoneName;
            size = boxSize;
            spawnPoint = spawn;
        }

        /// <summary>How fast this zone's alert rises and falls.</summary>
        public void ConfigureAlert(float seen, float decay, float hiddenDecay, float quiet)
        {
            seenRate = seen;
            decayRate = decay;
            hiddenDecayRate = hiddenDecay;
            quietDelay = quiet;
            alert = new AlertMeter(seenRate, decayRate, hiddenDecayRate, quietDelay);
        }

        private void Awake() => alert = new AlertMeter(seenRate, decayRate, hiddenDecayRate, quietDelay);

        private void OnEnable()
        {
            All.Add(this);
            NoiseEvents.Heard += OnNoise;
        }

        private void OnDisable()
        {
            All.Remove(this);
            NoiseEvents.Heard -= OnNoise;
        }

        private void OnNoise(Noise noise)
        {
            if (Contains(noise.Position)) alert.Add(noise.Alert * AlertGain);
        }

        /// <summary>An immune agent in this zone can see the player this frame.</summary>
        public void ReportSeen() => seenThisFrame = true;

        /// <summary>Lower the alert, e.g. after the player is caught and the body calms down.</summary>
        public void CalmBy(float factor) => alert.Scale(factor);

        public void RaiseAlert(float amount) => alert.Add(amount * AlertGain);

        private void LateUpdate()
        {
            ImmuneTarget player = ImmuneTarget.Current;
            bool hidden = player != null && player.IsHidden && Contains(player.transform.position);
            alert.Step(Time.deltaTime, seenThisFrame, hidden, AlertGain, Calming);
            seenThisFrame = false;
        }

        public bool Contains(Vector3 position)
        {
            Vector3 local = transform.InverseTransformPoint(position);
            return Mathf.Abs(local.x) <= size.x * 0.5f && Mathf.Abs(local.y) <= size.y * 0.5f && Mathf.Abs(local.z) <= size.z * 0.5f;
        }

        public static Zone At(Vector3 position)
        {
            foreach (Zone z in All)
                if (z.Contains(position)) return z;
            return null;
        }

        public int CellCount => Count(false);
        /// <summary>Its walls breathe (the lungs): its cells have rings that open on the breath in (18.1, 18.3).</summary>
        public bool Breathes
        {
            get
            {
                foreach (HostCell c in HostCell.Cells) if (c.Zone == this && c.Breathes) return true;
                return false;
            }
        }
        public int TakenCount => Count(true);
        /// <summary>What the bacterium's colonies here count for, in taken cells (a mat counts as two).</summary>
        public int ColonyPoints => World.Colony.PointsIn(this);
        /// <summary>
        /// The zone's control: cells taken plus colony points, over its cells, at most 1 (decided 2026-12-10: a colony
        /// counts like a taken cell, a full-grown one like two).
        /// </summary>
        public float InfectedShare => World.ColonyMath.Share(TakenCount, ColonyPoints, CellCount);

        private int Count(bool takenOnly)
        {
            int n = 0;
            foreach (HostCell c in HostCell.Cells)
                // Jackpot cells are a bonus: they don't count towards taking the zone (18.2).
                if (c.Zone == this && !c.IsJackpot && (!takenOnly || c.IsTaken)) n++;
            return n;
        }

        /// <summary>Every sleeping cell in this zone, for "wake them all".</summary>
        public void Sleeping(List<HostCell> into)
        {
            into.Clear();
            foreach (HostCell c in HostCell.Cells)
                if (c.Zone == this && c.State == HostCell.CellState.Sleeping) into.Add(c);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.55f, 0.95f, 0.78f, 0.5f);
            Gizmos.DrawWireCube(Vector3.zero, size);
        }
    }
}
