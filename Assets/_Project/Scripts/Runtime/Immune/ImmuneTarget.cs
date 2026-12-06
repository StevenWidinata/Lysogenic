using System;
using Lysogenic.Body;
using Lysogenic.Infection;
using Lysogenic.Movement;
using Lysogenic.Progression;
using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>
    /// The player as the immune system sees them: how visible they are (crawling on tissue is harder to spot,
    /// inside a cell you're invisible) and what happens when they're caught: back to the last infected cell,
    /// a moment of grace, and the zone calms down a little. Also lets the zone's alert speed up the host's heart.
    /// </summary>
    [RequireComponent(typeof(SwimController))]
    public sealed class ImmuneTarget : MonoBehaviour
    {
        public static ImmuneTarget Current { get; private set; }

        [SerializeField] private float radius = 0.45f;
        [Tooltip("How visible you are while crawling on tissue, compared with swimming in the open.")]
        [SerializeField, Range(0f, 1f)] private float crawlVisibility = 0.5f;
        [Tooltip("Seconds you can't be caught after coming back.")]
        [SerializeField] private float grace = 2.5f;
        [Tooltip("At full alert the heart beats this much faster.")]
        [SerializeField] private float heartAtFullAlert = 1.7f;
        [SerializeField] private float breathAtFullAlert = 1.5f;
        [Header("Antibodies")]
        [Tooltip("Each antibody stuck to you takes this much off your top speed.")]
        [SerializeField] private float slowPerAntibody = 0.12f;
        [SerializeField] private float slowestSpeed = 0.45f;
        [Tooltip("Each antibody stuck to you makes you this much easier to spot.")]
        [SerializeField] private float visibilityPerAntibody = 0.3f;
        [Tooltip("How much easier you are to spot while stuck in mucus.")]
        [SerializeField] private float mucusVisibility = 1.6f;

        private SwimController swimmer;
        private DockingController docker;
        private Vector3 startPosition;
        private float safeUntil;

        public float Radius => radius;
        public DockingController Docker => docker;
        /// <summary>How many antibodies are stuck to you right now.</summary>
        public int Stuck { get; private set; }
        /// <summary>Held in a blob of mucus: easier to spot, and you can't crawl to hide.</summary>
        public bool InMucus { get; set; }
        /// <summary>Everything stuck to you falls off (you swapped spikes, or were caught).</summary>
        public event Action ShedAntibodies;
        public bool IsHidden => docker != null && (docker.State == DockingController.Phase.Inside || docker.State == DockingController.Phase.Entering);
        /// <summary>0 hidden, about 0.5 crawling, 1 swimming in the open.</summary>
        public float Visibility => IsHidden ? 0f
            : (swimmer.IsCrawling ? crawlVisibility : 1f) * (1f + visibilityPerAntibody * Genome.AntibodyEffect * Stuck)
              * (InMucus ? mucusVisibility : 1f) * Genome.Visibility;
        public bool CanBeCaught => !IsHidden && Time.time >= safeUntil;
        public string LastCaughtBy { get; private set; }
        public float LastCaughtAt { get; private set; } = -100f;

        /// <summary>The player was caught and sent back.</summary>
        public event Action Caught;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        private void Awake()
        {
            swimmer = GetComponent<SwimController>();
            docker = GetComponent<DockingController>();
            startPosition = transform.position;
            if (docker != null) docker.SpikeChanged += _ => Shed();
        }

        public void Stick() => Stuck++;

        public void Unstick() => Stuck = Mathf.Max(0, Stuck - 1);

        public void Shed()
        {
            if (Stuck == 0) return;
            Stuck = 0;
            ShedAntibodies?.Invoke();
        }

        private void OnEnable()
        {
            Current = this;
            safeUntil = Time.time + grace;
        }

        private void OnDisable()
        {
            if (Current == this) Current = null;
            if (BodyRhythm.Current != null) BodyRhythm.Current.ClearModifier(this);
        }

        private void Update()
        {
            Zone z = Zone.At(transform.position);
            float a = z != null ? z.Alert : 0f;
            if (BodyRhythm.Current != null)
                BodyRhythm.Current.SetModifier(this, Mathf.Lerp(1f, heartAtFullAlert, a), Mathf.Lerp(1f, breathAtFullAlert, a));
            swimmer.SpeedMultiplier = Mathf.Max(slowestSpeed, 1f - slowPerAntibody * Genome.AntibodyEffect * Stuck);
        }

        /// <summary>Swallowed: back to the last infected cell (or the zone's start), with a moment of grace.</summary>
        public void Catch(string caughtBy)
        {
            if (!CanBeCaught) return;
            Zone z = Zone.At(transform.position);
            HostCell back = docker != null ? docker.RespawnCell : null;
            Vector3 to = back != null ? back.ExitPoint
                : z != null && z.SpawnPoint != null ? z.SpawnPoint.position
                : startPosition;
            swimmer.Teleport(to);
            Shed();
            safeUntil = Time.time + grace;
            if (z != null) z.CalmBy(0.5f);
            LastCaughtBy = caughtBy;
            LastCaughtAt = Time.time;
            Caught?.Invoke();
        }
    }
}
