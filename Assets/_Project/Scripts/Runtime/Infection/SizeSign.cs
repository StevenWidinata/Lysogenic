using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Infection
{
    /// <summary>
    /// Phase 29.2: the ring of beads round a kidney cell's receptor. Drawn in tight it wants you small, spread wide it wants
    /// you big. Green when you're that size and orange when you're not, like the lights round the filters.
    /// </summary>
    public sealed class SizeSign : MonoBehaviour
    {
        private const float Tight = 0.85f, Wide = 2f, TightBead = 0.17f, WideBead = 0.4f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] private HostCell cell;
        [SerializeField] private Renderer[] beads;

        private MaterialPropertyBlock block;
        private float spread;

        public void Configure(HostCell owner, Renderer[] ring)
        {
            cell = owner;
            beads = ring;
            spread = cell.WantsSize == Size.Big ? 1f : 0f;
            Place();
        }

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            spread = cell.WantsSize == Size.Big ? 1f : 0f;
        }

        private void LateUpdate()
        {
            bool shows = cell.ShowsRings;
            foreach (Renderer b in beads) if (b.enabled != shows) b.enabled = shows;
            if (!shows) return;
            spread = Mathf.MoveTowards(spread, cell.WantsSize == Size.Big ? 1f : 0f, Time.deltaTime * 5f);
            block.SetColor(BaseColor, BodySize.Now == cell.WantsSize ? SizeFilter.Fit : SizeFilter.NoFit);
            foreach (Renderer b in beads) b.SetPropertyBlock(block);
            Place();
        }

        private void Place()
        {
            float out_ = Mathf.Lerp(Tight, Wide, spread), size = Mathf.Lerp(TightBead, WideBead, spread);
            for (int i = 0; i < beads.Length; i++)
            {
                float a = i * Mathf.PI * 2f / beads.Length;
                beads[i].transform.localPosition = new Vector3(Mathf.Cos(a) * out_, Mathf.Sin(a) * out_, 0.1f);
                beads[i].transform.localScale = Vector3.one * size;
            }
        }
    }
}
