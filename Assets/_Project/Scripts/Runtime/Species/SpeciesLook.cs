using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Progression;
using UnityEngine;

namespace Lysogenic.Species
{
    /// <summary>
    /// Grey-box look for the species you're playing (GDD 3.3). The virus is the round mint capsid. The shape-shifter
    /// (inspired by flu, whose surface is a dense coat of short spikes) is a longer apricot bean covered in stubby
    /// nubs. A Shift makes the body squeeze and pop; while New shape is on, its nubs light up and shimmer so you can
    /// see you're disguised. The real art comes in Phase 19.
    /// </summary>
    public sealed class SpeciesLook : MonoBehaviour
    {
        private const int Nubs = 22;
        private const float PopTime = 0.3f;

        [SerializeField] private Renderer body;
        [SerializeField] private Material virusMaterial, shifterMaterial;
        [SerializeField] private Transform[] eyes = new Transform[0];
        [SerializeField] private Material nubMaterial, glowMaterial;
        [Tooltip("The body's size as the virus, and as the shape-shifter (longer, slimmer).")]
        [SerializeField] private Vector3 virusBody = Vector3.one * 0.9f;
        [SerializeField] private Vector3 shifterBody = new(0.78f, 0.78f, 1.1f);
        [Tooltip("How far forward the shape-shifter's eyes sit, to stay on its longer front.")]
        [SerializeField] private float shifterEyesForward = 0.12f;

        private Vector3[] eyeRest = new Vector3[0];
        private Transform coat;
        private Renderer[] nubRenderers = new Renderer[0];
        private bool glowing;
        private float poppedAt = -100f;
        private string shownId;

        public string ShownId => shownId;
        public bool CoatShown => coat != null && coat.gameObject.activeSelf;
        public bool Glowing => glowing;

        public void Configure(Renderer bodyRenderer, Material virus, Material shifter, Transform[] eyeTransforms, Material nubs, Material glow)
        {
            body = bodyRenderer;
            virusMaterial = virus;
            shifterMaterial = shifter;
            eyes = eyeTransforms ?? new Transform[0];
            nubMaterial = nubs;
            glowMaterial = glow;
        }

        private void Awake()
        {
            eyeRest = new Vector3[eyes.Length];
            for (int i = 0; i < eyes.Length; i++) if (eyes[i] != null) eyeRest[i] = eyes[i].localPosition;
            // Built now, hidden, so hiding you inside a cell (PlayerVisual) covers it even before you first switch.
            EnsureCoat();
            coat.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            PlayerSpecies.Changed += Show;
            SpeciesAbilities.Used += OnUsed;
            Show();
        }

        private void OnDisable()
        {
            PlayerSpecies.Changed -= Show;
            SpeciesAbilities.Used -= OnUsed;
        }

        private void OnUsed(string ability)
        {
            if (ability == SpeciesCatalog.Find(SpeciesCatalog.ShapeShifter).Skill) poppedAt = Time.time;
        }

        /// <summary>Dress the body as the species you're playing now.</summary>
        public void Show()
        {
            string id = PlayerSpecies.CurrentId;
            bool shifter = id == SpeciesCatalog.ShapeShifter;
            shownId = id;
            if (body != null)
            {
                Material m = shifter ? shifterMaterial : virusMaterial;
                if (m != null) body.sharedMaterial = m;
                body.transform.localScale = shifter ? shifterBody : virusBody;
            }
            for (int i = 0; i < eyes.Length; i++)
                if (eyes[i] != null) eyes[i].localPosition = eyeRest[i] + (shifter ? Vector3.forward * shifterEyesForward : Vector3.zero);
            if (coat != null) coat.gameObject.SetActive(shifter);
            // The shell's tint (Slick coat, Faint) is painted over the body's colour: paint it again.
            MutationLook look = GetComponent<MutationLook>();
            if (look != null) look.Refresh();
        }

        private void LateUpdate()
        {
            if (coat == null || !coat.gameObject.activeSelf || body == null) return;
            bool glow = Disguise.AllFresh;
            if (glow != glowing)
            {
                glowing = glow;
                Material m = glow && glowMaterial != null ? glowMaterial : nubMaterial;
                foreach (Renderer r in nubRenderers) if (r != null && m != null) r.sharedMaterial = m;
            }
            // A Shift: a quick squeeze and pop. New shape: the coat shimmers slowly round the body.
            float k = Mathf.Clamp01((Time.time - poppedAt) / PopTime);
            float squeeze = k < 1f ? 1f - 0.25f * Mathf.Sin(k * Mathf.PI) : 1f;
            body.transform.localScale = new Vector3(shifterBody.x * squeeze, shifterBody.y * squeeze, shifterBody.z / Mathf.Max(0.5f, squeeze));
            coat.localScale = Vector3.one * squeeze;
            if (glowing) coat.localRotation = Quaternion.Euler(0f, 0f, Time.time * 40f);
            else coat.localRotation = Quaternion.identity;
        }

        /// <summary>The stubby nubs, spread evenly over the bean, leaving the face and the spike on top clear.</summary>
        private void EnsureCoat()
        {
            if (coat != null) return;
            coat = new GameObject("Shape-shifter Coat").transform;
            coat.SetParent(transform, false);
            var list = new System.Collections.Generic.List<Renderer>();
            Vector3 half = shifterBody * 0.5f;
            float golden = Mathf.PI * (3f - Mathf.Sqrt(5f));
            int placed = 0;
            for (int i = 0; placed < Nubs && i < Nubs * 3; i++)
            {
                // A Fibonacci sphere, stretched onto the bean.
                float y = 1f - 2f * (i + 0.5f) / (Nubs * 1.6f);
                if (y < -1f) break;
                float r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
                var dir = new Vector3(Mathf.Cos(golden * i) * r, y, Mathf.Sin(golden * i) * r);
                if (dir.z > 0.55f || dir.y > 0.8f) continue;
                Vector3 at = Vector3.Scale(dir, half);
                Vector3 normal = new Vector3(dir.x / half.x, dir.y / half.y, dir.z / half.z).normalized;
                var nub = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                nub.name = "Nub";
                Destroy(nub.GetComponent<Collider>());
                nub.transform.SetParent(coat, false);
                nub.transform.SetLocalPositionAndRotation(at + normal * 0.03f, Quaternion.FromToRotation(Vector3.up, normal));
                nub.transform.localScale = new Vector3(0.05f, 0.04f, 0.05f);
                Renderer rend = nub.GetComponent<Renderer>();
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (nubMaterial != null) rend.sharedMaterial = nubMaterial;
                list.Add(rend);
                placed++;
            }
            nubRenderers = list.ToArray();
        }
    }
}
