using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>
    /// How an immune cell shows what it's thinking: its body warms from calm to alarmed as it notices you,
    /// it swells while it digests, and a faint cone shows where it's looking, so its route can be read and dodged.
    /// </summary>
    public sealed class AgentLook : MonoBehaviour
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static Mesh coneMesh;

        [SerializeField] private ImmuneAgent agent;
        [SerializeField] private Renderer body;
        [SerializeField] private MeshFilter cone;
        [SerializeField] private Renderer coneRenderer;
        [SerializeField] private Color calm = new(0.85f, 0.86f, 0.8f);
        [SerializeField] private Color noticing = new(0.95f, 0.78f, 0.42f);
        [SerializeField] private Color chasing = new(0.92f, 0.36f, 0.32f);
        [SerializeField] private Color dazed = new(0.75f, 0.8f, 1f);
        [SerializeField] private Color coneCalm = new(1f, 1f, 0.9f, 0.05f);
        [SerializeField] private Color coneChasing = new(1f, 0.4f, 0.35f, 0.1f);

        private MaterialPropertyBlock block;
        private Vector3 baseScale;

        public void Configure(ImmuneAgent owner, Renderer bodyRenderer, MeshFilter coneFilter, Color calmColor)
        {
            agent = owner;
            body = bodyRenderer;
            cone = coneFilter;
            coneRenderer = coneFilter != null ? coneFilter.GetComponent<Renderer>() : null;
            calm = calmColor;
        }

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            if (body != null) baseScale = body.transform.localScale;
            if (cone != null) cone.sharedMesh = ConeMesh();
        }

        private void LateUpdate()
        {
            if (agent == null || agent.IsPopped) return;
            bool chase = agent.State == ImmuneAgent.Mode.Chase;
            float a = chase ? 1f : agent.Awareness;
            Color c = chase ? chasing : Color.Lerp(calm, noticing, Mathf.Clamp01(a * 1.5f));
            // Rammed: a white flash, then a pale daze.
            float sinceHit = Time.time - agent.LastHitAt;
            if (sinceHit < 0.12f) c = Color.white;
            else if (agent.IsStunned) c = Color.Lerp(c, dazed, 0.6f);

            if (body != null)
            {
                block.SetColor(BaseColor, c);
                body.SetPropertyBlock(block);
                float swell = agent.State == ImmuneAgent.Mode.Digest ? 1.18f + 0.05f * Mathf.Sin(Time.time * 5f)
                    : sinceHit < 0.25f ? 0.85f
                    : agent.IsStunned ? 1f + 0.06f * Mathf.Sin(Time.time * 14f) : 1f;
                body.transform.localScale = Vector3.Lerp(body.transform.localScale, baseScale * swell, 1f - Mathf.Exp(-6f * Time.deltaTime));
            }

            if (cone != null)
            {
                float r = agent.SightRange;
                float w = Mathf.Tan(agent.SightHalfAngle * Mathf.Deg2Rad) * r;
                cone.transform.localScale = new Vector3(w, w, r);
                bool show = agent.State != ImmuneAgent.Mode.Digest && !agent.IsStunned;
                coneRenderer.enabled = show;
                block.SetColor(BaseColor, chase ? coneChasing : Color.Lerp(coneCalm, coneChasing, a * 0.6f));
                coneRenderer.SetPropertyBlock(block);
            }
        }

        /// <summary>An open cone, apex at the origin, opening along +Z to radius 1 at length 1. Drawn with an unlit material, both faces.</summary>
        private static Mesh ConeMesh()
        {
            if (coneMesh != null) return coneMesh;
            const int sides = 24;
            // Separate vertices per face, so the two faces never share (and cancel) normals.
            var v = new Vector3[(sides + 1) * 2];
            var t = new int[sides * 3 * 2];
            for (int f = 0; f < 2; f++)
            {
                int o = f * (sides + 1);
                v[o] = Vector3.zero;
                for (int i = 0; i < sides; i++)
                {
                    float ang = i / (float)sides * Mathf.PI * 2f;
                    v[o + i + 1] = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 1f);
                }
                for (int i = 0; i < sides; i++)
                {
                    int a = o + i + 1, b = o + (i + 1) % sides + 1, k = (f * sides + i) * 3;
                    t[k] = o;
                    t[k + 1] = f == 0 ? a : b;
                    t[k + 2] = f == 0 ? b : a;
                }
            }
            coneMesh = new Mesh { name = "Sight Cone", vertices = v, triangles = t };
            coneMesh.RecalculateNormals();
            coneMesh.RecalculateBounds();
            return coneMesh;
        }
    }
}
