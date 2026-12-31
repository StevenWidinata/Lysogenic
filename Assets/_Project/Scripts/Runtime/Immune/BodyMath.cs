using System.Collections.Generic;
using Lysogenic.Infection;
using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>How far the body's defence has escalated. Each stage keeps everything before it.</summary>
    public enum BodyStage { Innate, Fever, Antibodies, TCells }

    /// <summary>
    /// What makes the body fight back harder (Phase 32.1): how much of it you've taken. Each organ is a step. Days are steps
    /// too, slower ones, so waiting never keeps you safe; the further along of the two counts. The fever comes at the second
    /// step, antibodies at the fourth and T cells at the sixth. Pure, unit-tested.
    /// </summary>
    public static class BodyCalendar
    {
        /// <summary>Days that count as one organ: 45 minutes of play, longer than an organ is meant to take.</summary>
        public const float DaysPerStep = 4.5f;

        /// <summary>The last step a stage can wait for: with every organ but the brain yours, all three are out.</summary>
        public const int LastStep = 6;

        /// <summary>The step a stage arrives at. The stages never share a step, and the body always leaves you your first organ.</summary>
        /// <param name="sooner">Steps sooner than in a first game on Normal (New Game+, Fierce), or later below 0 (Gentle).</param>
        public static int StepOf(BodyStage stage, int sooner = 0) => stage == BodyStage.Innate ? 0 : Mathf.Clamp((int)stage * 2 - sooner, (int)stage, LastStep);

        /// <summary>How far along the body is, in steps.</summary>
        public static float Steps(float day, int organs, float daysPerStep = DaysPerStep) => Mathf.Max(organs, (day - 1f) / Mathf.Max(0.01f, daysPerStep));

        public static BodyStage StageAt(float steps, int sooner = 0)
        {
            for (BodyStage s = BodyStage.TCells; s > BodyStage.Innate; s--)
                if (steps + 1e-4f >= StepOf(s, sooner)) return s;
            return BodyStage.Innate;
        }

        /// <summary>The day a stage arrives if you take no organs at all.</summary>
        public static float LatestDay(BodyStage stage, int sooner = 0, float daysPerStep = DaysPerStep) => 1f + StepOf(stage, sooner) * daysPerStep;
    }

    /// <summary>
    /// How well the body knows each spike shape, 0..1. The shape you're showing is learned while you're out in the
    /// open (faster once the body makes antibodies), and with every cell you infect with it. Shapes you aren't
    /// using are slowly forgotten. Past <see cref="LearnedAt"/>, antibodies grip it and T cells hunt cells it opened.
    /// </summary>
    public sealed class SpikeMemory
    {
        public const float LearnedAt = 0.35f;

        private static readonly ReceptorShape[] Shapes = (ReceptorShape[])System.Enum.GetValues(typeof(ReceptorShape));

        private readonly Dictionary<ReceptorShape, float> known = new();
        private readonly float exposureRate, forgetRate;

        public SpikeMemory(float exposureRate = 1f / 150f, float forgetRate = 1f / 300f)
        {
            this.exposureRate = exposureRate;
            this.forgetRate = forgetRate;
        }

        public float this[ReceptorShape shape] => known.TryGetValue(shape, out float v) ? v : 0f;

        public bool IsLearned(ReceptorShape shape) => this[shape] >= LearnedAt;

        public void Set(ReceptorShape shape, float value) => known[shape] = Mathf.Clamp01(value);

        public void Clear() => known.Clear();

        /// <summary>A sudden lesson: an infection, a sighting.</summary>
        public void Expose(ReceptorShape shape, float amount) => known[shape] = Mathf.Clamp01(this[shape] + amount);

        /// <param name="current">The spike you're wearing.</param>
        /// <param name="exposed">You're out where the body can see your surface (not hidden in a cell).</param>
        /// <param name="learning">How fast the body learns right now (lower before it makes antibodies).</param>
        public void Step(float dt, ReceptorShape current, bool exposed, float learning)
        {
            foreach (ReceptorShape s in Shapes)
            {
                if (s == current && exposed) known[s] = Mathf.Clamp01(this[s] + exposureRate * learning * dt);
                else if (s != current) known[s] = Mathf.Max(0f, this[s] - forgetRate * dt);
            }
        }
    }
}
