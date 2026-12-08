using System;
using Lysogenic.Body;
using Lysogenic.Combat;
using Lysogenic.Infection;
using Lysogenic.Movement;
using Lysogenic.Progression;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>
    /// The player as the immune system sees them: how visible they are (crawling on tissue is harder to spot,
    /// inside a cell you're invisible) and what happens when they're caught. A swallow knocks shell plates off and
    /// spits you out (until the break-free fight in 14.4); losing the last plate pops you: back to the last resting
    /// cell you lit with every plate, nothing lost, and the zone calms right down. Also lets the zone's alert speed
    /// up the host's heart.
    /// </summary>
    [RequireComponent(typeof(SwimController))]
    [RequireComponent(typeof(ShellPlates))]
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
        [Header("Being swallowed (until 14.4)")]
        [Tooltip("Plates a swallow knocks off.")]
        [SerializeField] private int swallowDamage = 2;
        [Tooltip("How far from where you were caught you're spat out, m.")]
        [SerializeField] private float spitDistance = 3f;
        [SerializeField] private float spitSpeed = 6f;

        private readonly RaycastHit[] spitHits = new RaycastHit[16];
        private readonly System.Collections.Generic.List<ImmuneAgent> calming = new();

        private SwimController swimmer;
        private DockingController docker;
        private ShellPlates plates;
        private Rigidbody body;
        private Vector3 startPosition;
        private float safeUntil;

        public float Radius => radius;
        public DockingController Docker => docker;
        public ShellPlates Plates => plates;
        /// <summary>How many antibodies are stuck to you right now.</summary>
        public int Stuck { get; private set; }
        /// <summary>Held in a blob of mucus: easier to spot, and you can't crawl to hide.</summary>
        public bool InMucus { get; set; }
        /// <summary>Everything stuck to you falls off (you swapped spikes, or were caught).</summary>
        public event Action ShedAntibodies;
        public bool IsHidden => docker != null && (docker.State == DockingController.Phase.Inside || docker.State == DockingController.Phase.Entering || docker.IsResting);
        /// <summary>0 hidden, about 0.5 crawling, 1 swimming in the open.</summary>
        public float Visibility => IsHidden ? 0f
            : (swimmer.IsCrawling ? crawlVisibility : 1f) * (1f + visibilityPerAntibody * Genome.AntibodyEffect * Stuck)
              * (InMucus ? mucusVisibility : 1f) * Genome.Visibility;
        public bool CanBeCaught => !IsHidden && Time.time >= safeUntil;
        public string LastCaughtBy { get; private set; }
        public float LastCaughtAt { get; private set; } = -100f;
        public float LastPoppedAt { get; private set; } = -100f;
        /// <summary>How many times you've been popped.</summary>
        public int Pops { get; private set; }

        public string LastStruckBy { get; private set; }
        public float LastStruckAt { get; private set; } = -100f;

        /// <summary>An attack knocked plates off you (not a swallow).</summary>
        public event Action Struck;
        /// <summary>The player was swallowed (and spat out, or popped).</summary>
        public event Action Caught;
        /// <summary>The player was popped and is back at a resting cell.</summary>
        public event Action Respawned;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        private void Awake()
        {
            swimmer = GetComponent<SwimController>();
            docker = GetComponent<DockingController>();
            plates = GetComponent<ShellPlates>();
            // Scenes built before plates existed: grow them now.
            if (plates == null) plates = gameObject.AddComponent<ShellPlates>();
            body = GetComponent<Rigidbody>();
            startPosition = transform.position;
            if (docker != null) docker.SpikeChanged += _ => Shed();
            plates.Popped += Respawn;
        }

        /// <summary>Nothing can catch you for the next <paramref name="seconds"/> (a dash, the bounce off a ram).</summary>
        public void SafeFor(float seconds)
        {
            safeUntil = Mathf.Max(safeUntil, Time.time + seconds);
            plates.SafeFor(seconds);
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

        /// <summary>
        /// Swallowed by the cell at <paramref name="from"/>: it costs plates and you're spat out the other way, with a
        /// moment of grace. If that was your last plate you're popped instead (<see cref="Respawn"/>).
        /// </summary>
        public void Catch(string caughtBy, Vector3? from = null)
        {
            if (!CanBeCaught) return;
            LastCaughtBy = caughtBy;
            LastCaughtAt = Time.time;
            safeUntil = Time.time + grace;
            Shed();
            int popsBefore = Pops;
            plates.TakeHit(swallowDamage, caughtBy);
            Caught?.Invoke();
            if (Pops != popsBefore) return;
            SpitOut(from ?? transform.position - transform.forward);
        }

        /// <summary>
        /// Struck by an attack from <paramref name="from"/> (a neutrophil's lunge): knocks off <paramref name="damage"/>
        /// plates and shoves you away at <paramref name="push"/> m/s. Misses while you're hidden, dashing or just hit.
        /// Returns true if it landed.
        /// </summary>
        public bool Strike(int damage, string by, Vector3 from, float push)
        {
            if (!CanBeCaught) return false;
            int popsBefore = Pops;
            if (!plates.TakeHit(damage, by)) return false;
            LastStruckBy = by;
            LastStruckAt = Time.time;
            safeUntil = Time.time + 0.8f;
            Struck?.Invoke();
            if (Pops != popsBefore) return true;
            Vector3 away = transform.position - from;
            if (away.sqrMagnitude < 1e-4f) away = -transform.forward;
            swimmer.Burst(away.normalized * push, 0.15f);
            return true;
        }

        /// <summary>
        /// Popped: back to the last resting cell you lit (else the zone's start), every plate back, nothing else
        /// lost. The zone you were popped in calms down: its alert drops to nothing and its immune cells go back
        /// to their patrols.
        /// </summary>
        public void Respawn()
        {
            Zone died = Zone.At(transform.position);
            RestingCell rest = RestingCell.Last;
            Vector3 to = rest != null ? rest.ExitPoint
                : died != null && died.SpawnPoint != null ? died.SpawnPoint.position
                : startPosition;
            swimmer.Teleport(to);
            plates.RefillAll();
            Shed();
            safeUntil = Time.time + grace;
            Calm(died);
            Zone arrived = Zone.At(to);
            if (arrived != died) Calm(arrived);
            Pops++;
            LastPoppedAt = Time.time;
            Respawned?.Invoke();
        }

        private void Calm(Zone z)
        {
            if (z == null) return;
            z.CalmBy(0f);
            calming.Clear();
            calming.AddRange(ImmuneAgent.All);
            foreach (ImmuneAgent a in calming)
                if (a != null && (a.Zone == z || (a.Zone == null && z.Contains(a.transform.position)))) a.ReturnToPatrol();
        }

        /// <summary>Out of the cell that swallowed you, a short way, without going through a wall.</summary>
        private void SpitOut(Vector3 from)
        {
            Vector3 at = transform.position;
            Vector3 away = at - from;
            if (away.sqrMagnitude < 1e-4f) away = -transform.forward;
            away.Normalize();
            float d = spitDistance;
            int n = Physics.SphereCastNonAlloc(at, radius, away, spitHits, spitDistance, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                RaycastHit h = spitHits[i];
                if (h.distance <= 0f) continue;
                if (body != null && h.rigidbody == body) continue;
                if (h.collider.GetComponentInParent<ImmuneAgent>() != null) continue;
                d = Mathf.Min(d, Mathf.Max(0f, h.distance - 0.05f));
            }
            swimmer.Teleport(at + away * d);
            if (body != null && !body.isKinematic) body.linearVelocity = away * spitSpeed;
        }
    }
}
