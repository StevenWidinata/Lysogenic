using UnityEngine;

namespace Lysogenic.Body
{
    /// <summary>Base for level pieces that move with the body. Picks a channel and reads it every physics step.</summary>
    public abstract class RhythmReactor : MonoBehaviour
    {
        [SerializeField] protected RhythmChannel channel = RhythmChannel.BreathFullness;
        [Tooltip("Shift in cycles. Give neighbours rising offsets (0, 0.08, 0.16...) and they move as a wave.")]
        [SerializeField] protected float phaseOffset;
        [Tooltip("Use 1 minus the value: closes when the others open.")]
        [SerializeField] protected bool invert;

        public void SetRhythm(RhythmChannel newChannel, float offset = 0f, bool inverted = false)
        {
            channel = newChannel;
            phaseOffset = offset;
            invert = inverted;
        }

        protected float Sample()
        {
            float v = BodyRhythm.SampleCurrent(channel, phaseOffset);
            return invert ? 1f - v : v;
        }
    }
}
