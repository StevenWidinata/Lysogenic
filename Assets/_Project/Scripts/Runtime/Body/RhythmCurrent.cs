using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Body
{
    /// <summary>
    /// Makes a current on the same object pulse: the vessel surging on each beat, an airway that pulls on
    /// the inhale and pushes on the exhale (BreathFlow goes negative, so the current reverses).
    /// </summary>
    public sealed class RhythmCurrent : RhythmReactor
    {
        [Tooltip("Strength when the channel reads 0.")]
        [SerializeField] private float baseline = 1f;
        [Tooltip("Strength added per unit of the channel's value.")]
        [SerializeField] private float amount = 0.5f;
        private IScalableFlow flow;

        public void Configure(float baselineStrength, float pulseAmount)
        {
            baseline = baselineStrength;
            amount = pulseAmount;
        }

        private void Awake() => flow = GetComponent<IScalableFlow>();

        private void Update()
        {
            if (flow != null) flow.FlowMultiplier = baseline + amount * Sample();
        }
    }
}
