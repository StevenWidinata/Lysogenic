using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lysogenic.Body
{
    /// <summary>What a level piece listens to.</summary>
    public enum RhythmChannel
    {
        /// <summary>Lub-dub spikes, 0..1.</summary>
        HeartPulse,
        /// <summary>A valve opening just after each beat, 0..1.</summary>
        HeartValve,
        /// <summary>How full the lungs are, 0..1.</summary>
        BreathFullness,
        /// <summary>Air pulled in (+) or pushed out (-), -1..1.</summary>
        BreathFlow,
    }

    /// <summary>
    /// The body's clock and its music: one heartbeat and one breath cycle for the whole zone.
    /// Level pieces sample it; game state (coffee, sleep, a rising alert) speeds it up or slows it
    /// down through rate modifiers. Put one in each zone scene.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class BodyRhythm : MonoBehaviour
    {
        public static BodyRhythm Current { get; private set; }

        [Header("Base rates (per minute)")]
        [SerializeField, Range(30f, 200f)] private float heartRate = 72f;
        [SerializeField, Range(2f, 60f)] private float breathRate = 14f;

        [Header("Shape")]
        [Tooltip("Share of each breath spent breathing in. Real breathing in is shorter than breathing out.")]
        [SerializeField, Range(0.2f, 0.8f)] private float inhaleShare = 0.4f;
        [Tooltip("Share of each heartbeat the valves stay open.")]
        [SerializeField, Range(0.1f, 0.8f)] private float valveOpenShare = 0.45f;
        [Tooltip("How fast the actual rates follow a change. Lower = the body takes longer to calm down or speed up.")]
        [SerializeField] private float rateSharpness = 1.2f;

        private RhythmCycle heart, breath;
        private readonly Dictionary<object, Vector2> modifiers = new();
        private bool breathTaken;
        private float takenFullness, takenFlow;
        private bool skipNext;

        /// <summary>Fires on each "lub".</summary>
        public event Action Beat;
        /// <summary>The heart missed a beat: a lub's time came and nothing happened (25.3). <see cref="Beat"/> doesn't fire.</summary>
        public event Action BeatSkipped;
        public event Action InhaleStarted, ExhaleStarted;

        public float BaseHeartRate { get => heartRate; set => heartRate = Mathf.Clamp(value, 30f, 200f); }
        public float BaseBreathRate { get => breathRate; set => breathRate = Mathf.Clamp(value, 2f, 60f); }
        public float HeartRate => heart?.Rate ?? heartRate;
        public float BreathRate => breath?.Rate ?? breathRate;
        /// <summary>The breath rate it's easing towards, with every modifier applied (per minute).</summary>
        public float BreathRateTarget => breath?.TargetRate ?? breathRate;
        public float HeartPhase => heart?.Phase ?? 0f;
        /// <summary>
        /// The phase at this very moment, for physics. <see cref="HeartPhase"/> moves once a frame, and a slow frame runs
        /// many physics steps: read from there, everything on the beat would stand still for the whole of it.
        /// </summary>
        public float HeartPhaseNow =>
            Still ? HeartPhase : Mathf.Repeat(HeartPhase + Mathf.Max(0f, Time.time - steppedAt) * HeartRate / 60f, 1f);
        private float steppedAt;
        public float BreathPhase => breath?.Phase ?? 0f;
        public bool IsInhaling => !Still && BreathPhase < inhaleShare;
        /// <summary>
        /// Where in the beat the "dub" lands. The heart's own zone moves it later (25.1): there the two sounds are its
        /// valves shutting, and you need the time between them to get through.
        /// </summary>
        public float DubAt { get; set; } = RhythmMath.DubAt;

        /// <summary>
        /// The next beat goes missing: no lub, no dub and no pulse until the one after. The clock underneath keeps time,
        /// so the beat after the gap comes when it would have.
        /// </summary>
        public void SkipNextBeat() => skipNext = true;

        /// <summary>In the gap of a missed beat right now.</summary>
        public bool MissingBeat { get; private set; }

        /// <summary>
        /// Debug: freeze every piece in a neutral pose (half-full lungs, closed valves, no pulse),
        /// to compare a room with and without the body moving.
        /// </summary>
        public bool Still { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        private void OnEnable()
        {
            Current = this;
            steppedAt = Time.time;
            heart ??= new RhythmCycle(heartRate);
            breath ??= new RhythmCycle(breathRate, 0.75f);
        }

        private void OnDisable()
        {
            if (Current == this) Current = null;
        }

        /// <summary>Multiply both rates while <paramref name="key"/> is set, e.g. 1.4 heart for "drank coffee".</summary>
        public void SetModifier(object key, float heartMultiplier, float breathMultiplier) =>
            modifiers[key] = new Vector2(heartMultiplier, breathMultiplier);

        public void ClearModifier(object key) => modifiers.Remove(key);

        /// <summary>
        /// Something other than the breath cycle is moving the lungs (a cough): every breath channel reads these values
        /// until <see cref="ClearBreathOverride"/>. Fullness 0..1, flow -1..1.
        /// </summary>
        public void SetBreathOverride(float fullness, float flow)
        {
            breathTaken = true;
            takenFullness = Mathf.Clamp01(fullness);
            takenFlow = Mathf.Clamp(flow, -1f, 1f);
        }

        public void ClearBreathOverride() => breathTaken = false;
        public bool BreathOverridden => breathTaken;

        private void Update()
        {
            float dt = Time.deltaTime;
            steppedAt = Time.time;
            Vector2 mul = Vector2.one;
            foreach (Vector2 m in modifiers.Values) mul = Vector2.Scale(mul, m);
            heart.TargetRate = heartRate * mul.x;
            breath.TargetRate = breathRate * mul.y;
            heart.RateSharpness = breath.RateSharpness = rateSharpness;
            if (Still) return;

            float h0 = heart.Advance(dt);
            if (h0 > heart.Phase)
            {
                // Wrapped past 0: a new beat, or the gap where one should be.
                MissingBeat = skipNext;
                skipNext = false;
                if (MissingBeat) BeatSkipped?.Invoke();
                else Beat?.Invoke();
            }
            float b0 = breath.Advance(dt);
            if (b0 > breath.Phase) InhaleStarted?.Invoke();
            if (RhythmMath.Crossed(b0, breath.Phase, inhaleShare)) ExhaleStarted?.Invoke();
        }

        /// <summary>The channel's current value. <paramref name="phaseOffset"/> shifts it in time (in cycles), for waves.</summary>
        public float Sample(RhythmChannel channel, float phaseOffset = 0f)
        {
            if (Still)
                return channel == RhythmChannel.BreathFullness ? 0.5f : 0f;
            if (breathTaken && channel == RhythmChannel.BreathFullness) return takenFullness;
            if (breathTaken && channel == RhythmChannel.BreathFlow) return takenFlow;
            float hp = HeartPhase - phaseOffset, bp = BreathPhase - phaseOffset;
            return channel switch
            {
                RhythmChannel.HeartPulse => MissingBeat ? 0f : RhythmMath.HeartPulse(hp, DubAt),
                RhythmChannel.HeartValve => RhythmMath.ValveOpen(hp, valveOpenShare),
                RhythmChannel.BreathFullness => RhythmMath.BreathFullness(bp, inhaleShare),
                RhythmChannel.BreathFlow => RhythmMath.BreathFlow(bp, inhaleShare),
                _ => 0f,
            };
        }

        /// <summary>Sample the current zone's rhythm, or a neutral value if there is none.</summary>
        public static float SampleCurrent(RhythmChannel channel, float phaseOffset = 0f)
        {
            if (Current != null) return Current.Sample(channel, phaseOffset);
            return channel == RhythmChannel.BreathFullness ? 0.5f : 0f;
        }
    }
}
