using Lysogenic.Body;
using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>
    /// The signal in the heart's wiring (Phase 25.5): it runs down the strands (a <see cref="StrandMesh"/>) in a real
    /// heart's order, from the node in the right atrium, through both atria, then out across the ventricles, and the
    /// shader lights each point as it gets there. The Pacekeeper wears the same wiring. On a beat it skips, nothing
    /// runs, so you can see the gap as well as hear it.
    /// </summary>
    public sealed class HeartWiring : MonoBehaviour
    {
        private static readonly int WireId = Shader.PropertyToID("_LysoWire");

        [Tooltip("The signal leaves the node this much of a beat before the lub, so it reaches the ventricles as they squeeze.")]
        [SerializeField, Range(0f, 0.5f)] private float lead = 0.2f;

        /// <summary>Where the signal is, as a share of a beat since it left the node.</summary>
        public float Signal { get; private set; }
        public bool Lit { get; private set; }

        private void Update()
        {
            BodyRhythm r = BodyRhythm.Current;
            Signal = r != null ? Mathf.Repeat(r.HeartPhase + lead, 1f) : 0f;
            Lit = r != null && !r.Still && !r.MissingBeat;
            Shader.SetGlobalVector(WireId, new Vector4(Signal, Lit ? 1f : 0f, 0f, 0f));
        }

        private void OnDisable() => Shader.SetGlobalVector(WireId, Vector4.zero);
    }
}
