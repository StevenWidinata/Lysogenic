using Lysogenic.Body;
using UnityEngine;

namespace Lysogenic.Infection
{
    /// <summary>
    /// The ring round a heart cell's receptor (Phase 25.2). While you dock it closes in on the socket and touches its rim
    /// on the lub, which is when to press; it turns gold a third at a time as you hit beats. The rest of the time it only
    /// swells a little with the pulse, so you can tell a heart cell from across the chamber.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class BeatRing : MonoBehaviour
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] private float rimScale = 1.05f;
        [SerializeField] private float farScale = 2.1f;
        [SerializeField] private Color waiting = new(1f, 0.9f, 0.86f, 0.75f);
        [SerializeField] private Color now = new(1f, 1f, 1f, 1f);
        [SerializeField] private Color lit = new(1f, 0.78f, 0.18f, 1f);

        private Renderer view;
        private HostCell cell;
        private MaterialPropertyBlock block;

        /// <summary>How big the ring is for a point in the beat: at the rim on the lub, then out again and closing in.</summary>
        public static float Closing(float phase, float rim, float far)
        {
            phase = Mathf.Repeat(phase, 1f);
            // It stays on the rim for a moment, as long as a late press counts at rest, then opens quickly.
            if (phase < 0.2f) return rim;
            if (phase < 0.3f) return Mathf.Lerp(rim, far, (phase - 0.2f) / 0.1f);
            return Mathf.Lerp(far, rim, (phase - 0.3f) / 0.7f);
        }

        private void Awake()
        {
            view = GetComponent<Renderer>();
            cell = GetComponentInParent<HostCell>();
            block = new MaterialPropertyBlock();
            GetComponent<MeshFilter>().sharedMesh = BreathRing.RingMesh();
        }

        private void LateUpdate()
        {
            bool show = cell == null || cell.ShowsRings;
            view.enabled = show;
            if (!show) return;
            BodyRhythm body = BodyRhythm.Current;
            float phase = body != null ? body.HeartPhase : 0.5f;
            if (cell != null && cell.IsBeingDocked)
            {
                float size = Closing(phase, rimScale, farScale);
                transform.localScale = Vector3.one * size;
                Color c = Color.Lerp(waiting, lit, cell.RingsLit / (float)BeatMath.Presses);
                block.SetColor(BaseColor, size <= rimScale + 0.08f ? Color.Lerp(c, now, 0.6f) : c);
            }
            else
            {
                float pulse = BodyRhythm.SampleCurrent(RhythmChannel.HeartPulse);
                transform.localScale = Vector3.one * (rimScale + 0.18f * pulse);
                block.SetColor(BaseColor, new Color(waiting.r, waiting.g, waiting.b, 0.35f + 0.3f * pulse));
            }
            view.SetPropertyBlock(block);
        }
    }
}
