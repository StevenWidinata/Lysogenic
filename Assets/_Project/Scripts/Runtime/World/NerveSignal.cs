using System.Collections.Generic;
using Lysogenic.Game;
using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>
    /// Phase 30.1: the signals running down one nerve. A signal builds up where the nerve begins (the axon hillock), fires,
    /// and leaps from gap to gap in the nerve's fatty coat until it bursts out at the far end. Grab it while it builds up
    /// and it carries you the whole way, hidden in its light. They only ever go one way. If you aren't riding, one going by
    /// shoves you along with it, unless you're gripping the wall. Starting numbers.
    /// </summary>
    public sealed class NerveSignal : MonoBehaviour, IFlowSource
    {
        /// <summary>Seconds it builds up, when it can be grabbed; then seconds between one bursting out and the next starting.</summary>
        public const float Charge = 2f, Rest = 1.2f;
        /// <summary>Metres a second on average, and metres between the gaps in the coat (nodes of Ranvier).</summary>
        public const float Speed = 18f, NodeGap = 8f;
        /// <summary>Riders are let go this far from the end, still at full tilt.</summary>
        public const float LetGo = 3f;
        /// <summary>How hard one shoves you as it goes by, m/s, and how far off it's felt.</summary>
        public const float Shove = 6f, Reach = 4f;
        /// <summary>How visible you are inside one, compared with usual.</summary>
        public const float SeenShare = 0.25f;

        public enum Phase { Building, Running, Resting }

        private static readonly List<NerveSignal> All = new();

        [SerializeField] private ProceduralTube nerve;
        [SerializeField] private Rideable ride;
        [SerializeField] private Transform glow;
        [Tooltip("Where in its cycle it starts, so the nerves don't all fire together.")]
        [SerializeField] private float offset;

        private float clock;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => All.Clear();

        public static IReadOnlyList<NerveSignal> Signals => All;
        public ProceduralTube Nerve => nerve;
        public Rideable Ride => ride;
        public Phase State { get; private set; }
        /// <summary>Metres down the nerve.</summary>
        public float Distance { get; private set; }
        /// <summary>0 to 1 while it builds up.</summary>
        public float Built => State == Phase.Building ? Mathf.Clamp01(clock / Charge) : 1f;

        public void Configure(ProceduralTube along, Rideable grip, Transform light, float startAt)
        {
            nerve = along;
            ride = grip;
            glow = light;
            offset = startAt;
        }

        /// <summary>Seconds it takes to run a nerve this long.</summary>
        public static float SecondsFor(float length) => length / Speed;

        /// <summary>How far along it is after <paramref name="t"/> seconds: quick between the gaps, a hitch at each one.</summary>
        public static float DistanceAt(float t)
        {
            float steady = Speed * t;
            return steady - 0.6f * NodeGap / (2f * Mathf.PI) * Mathf.Sin(2f * Mathf.PI * steady / NodeGap);
        }

        /// <summary>The signal you'd grab or are riding, if that's what this is.</summary>
        public static NerveSignal Of(Rideable grip)
        {
            if (grip == null) return null;
            foreach (NerveSignal s in All) if (s.ride == grip) return s;
            return null;
        }

        /// <summary>How visible riding this makes you: 1 for anything that isn't a signal.</summary>
        public static float SeenOf(Rideable grip) => Of(grip) != null ? SeenShare : 1f;

        private void OnEnable()
        {
            All.Add(this);
            FlowField.Register(this);
            clock = offset;
            State = Phase.Building;
            Step(0f);
        }

        private void OnDisable()
        {
            All.Remove(this);
            FlowField.Unregister(this);
        }

        private void FixedUpdate() => Step(Time.fixedDeltaTime);

        private void Step(float dt)
        {
            if (nerve == null || nerve.Path == null) return;
            clock += dt;
            float length = nerve.Path.Length;
            if (State == Phase.Building && clock >= Charge) { State = Phase.Running; clock -= Charge; }
            if (State == Phase.Running && DistanceAt(clock) >= length) { State = Phase.Resting; clock = 0f; }
            if (State == Phase.Resting && clock >= Rest) { State = Phase.Building; clock -= Rest; }

            Distance = State == Phase.Building ? 0f : State == Phase.Running ? DistanceAt(clock) : length;
            TubePath.Sample at = nerve.Path.Evaluate(Distance);
            transform.SetPositionAndRotation(at.Position, Quaternion.LookRotation(at.Tangent, at.Normal));
            ride.Ending = State == Phase.Resting || Distance > length - LetGo;

            float size = State == Phase.Building ? Mathf.Lerp(0.4f, 1f, Built) : State == Phase.Running ? 1f : Mathf.Clamp01(1f - clock * 4f);
            // Stretched out along the nerve while it runs.
            glow.localScale = new Vector3(1.9f, 1.9f, State == Phase.Running ? 4.2f : 1.9f) * Mathf.Max(0.001f, size);
        }

        public bool TrySample(Vector3 position, out Vector3 flow)
        {
            flow = Vector3.zero;
            if (State != Phase.Running) return false;
            float d = Vector3.Distance(position, transform.position);
            if (d >= Reach) return false;
            flow = transform.forward * (Shove * (1f - d / Reach));
            return true;
        }
    }
}
