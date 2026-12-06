using System.Collections.Generic;
using Lysogenic.Infection;
using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>How far the body's defence has escalated. Each stage keeps everything before it.</summary>
    public enum BodyStage { Innate, Fever, Antibodies, TCells }

    /// <summary>Which stage a given day brings. Pure, unit-tested.</summary>
    public static class BodyCalendar
    {
        public static BodyStage StageOn(float day, float feverDay, float antibodyDay, float tCellDay)
        {
            if (day >= tCellDay) return BodyStage.TCells;
            if (day >= antibodyDay) return BodyStage.Antibodies;
            if (day >= feverDay) return BodyStage.Fever;
            return BodyStage.Innate;
        }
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
