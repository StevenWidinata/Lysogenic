using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>Pure perception maths, unit-tested.</summary>
    public static class Perception
    {
        /// <summary>True if <paramref name="target"/> is within <paramref name="range"/> and inside the cone.</summary>
        public static bool InCone(Vector3 eye, Vector3 forward, Vector3 target, float range, float halfAngleDegrees)
        {
            Vector3 to = target - eye;
            float d = to.magnitude;
            if (d > range) return false;
            if (d < 1e-4f) return true;
            return Vector3.Angle(forward, to) <= halfAngleDegrees;
        }

        /// <summary>
        /// How fast awareness fills, in "full meters per second": quick up close, slow at the edge of sight,
        /// scaled by how visible the target is (crawling on tissue is less visible).
        /// </summary>
        public static float NoticeRate(float distance, float range, float noticeTime, float visibility)
        {
            float closeness = 1f - Mathf.Clamp01(distance / Mathf.Max(0.01f, range));
            return Mathf.Lerp(0.5f, 2.5f, closeness) * visibility / Mathf.Max(0.01f, noticeTime);
        }
    }

    /// <summary>
    /// Holding still while an immune cell drifts by (decided 2026-12-17). Stay still for a moment near one that isn't
    /// after you and you freeze, which makes you harder to spot. Moving, or anything coming after you, breaks it at once.
    /// </summary>
    public sealed class FreezeMeter
    {
        private readonly float delay;
        private float stillFor;

        public bool IsFrozen { get; private set; }

        public FreezeMeter(float delay = 0.35f) => this.delay = Mathf.Max(0f, delay);

        public void Step(float dt, bool still, bool calmCellNear, bool hunted)
        {
            if (!still || !calmCellNear || hunted)
            {
                stillFor = 0f;
                IsFrozen = false;
                return;
            }
            stillFor += Mathf.Max(0f, dt);
            IsFrozen = stillFor >= delay;
        }
    }

    public enum AlertLevel { Calm, Wary, Alarmed }

    /// <summary>
    /// A zone's alert, 0..1. Noise and being seen push it up. After a few quiet seconds it settles back down,
    /// faster while you hide inside a cell.
    /// </summary>
    public sealed class AlertMeter
    {
        public const float WaryAt = 0.33f;
        public const float AlarmedAt = 0.66f;

        private readonly float seenRate, decayRate, hiddenDecayRate, quietDelay;
        private float sinceRaised;

        public float Value { get; private set; }
        public AlertLevel Level => Value >= AlarmedAt ? AlertLevel.Alarmed : Value >= WaryAt ? AlertLevel.Wary : AlertLevel.Calm;

        public AlertMeter(float seenRate = 0.25f, float decayRate = 0.035f, float hiddenDecayRate = 0.09f, float quietDelay = 4f)
        {
            this.seenRate = seenRate;
            this.decayRate = decayRate;
            this.hiddenDecayRate = hiddenDecayRate;
            this.quietDelay = quietDelay;
            sinceRaised = quietDelay;
        }

        public void Add(float amount)
        {
            if (amount <= 0f) return;
            Value = Mathf.Clamp01(Value + amount);
            sinceRaised = 0f;
        }

        public void Scale(float factor) => Value = Mathf.Clamp01(Value * factor);

        public void Step(float dt, bool seen, bool hidden, float gain = 1f, float calming = 1f)
        {
            if (seen)
            {
                Add(seenRate * gain * dt);
                return;
            }
            sinceRaised += dt;
            if (sinceRaised < quietDelay) return;
            Value = Mathf.Max(0f, Value - (hidden ? hiddenDecayRate : decayRate) * calming * dt);
        }
    }
}
