using Lysogenic.Combat;
using Lysogenic.Immune;
using Lysogenic.Progression;
using UnityEngine;

namespace Lysogenic.Species
{
    /// <summary>
    /// Grey-box look for the species you're playing (GDD 3.3). The virus is the round mint capsid. The shape-shifter
    /// (inspired by flu, whose surface is a dense coat of short spikes) is a longer apricot bean covered in stubby
    /// nubs: a Shift makes it squeeze and pop, and while New shape is on its nubs light up and turn. The bacterium
    /// (based on <i>Pseudomonas aeruginosa</i>, a blue-green rod) has no spike or legs, but one long flagellum that
    /// turns in a corkscrew as it swims and whips round on a tail lash; its slime shield is a disc of biofilm in front
    /// of it. Since Phase 20.3 the coat ripples from nose to tail as it swims, and both go quiet when you freeze.
    /// </summary>
    public sealed class SpeciesLook : MonoBehaviour
    {
        private const int Nubs = 22;
        private const int TailSegments = 4;
        private const float PopTime = 0.3f, LashTime = 0.4f;

        [SerializeField] private Renderer body;
        [SerializeField] private Material virusMaterial, shifterMaterial, bacteriumMaterial;
        [SerializeField] private Transform[] eyes = new Transform[0];
        [Tooltip("The virus's spike and legs: the bacterium has neither.")]
        [SerializeField] private GameObject[] virusOnly = new GameObject[0];
        [SerializeField] private Material nubMaterial, glowMaterial, slimeMaterial;
        [Tooltip("The body's size as the virus, the shape-shifter (longer, slimmer) and the bacterium (a rod).")]
        [SerializeField] private Vector3 virusBody = Vector3.one * 0.9f;
        [SerializeField] private Vector3 shifterBody = new(0.78f, 0.78f, 1.1f);
        [SerializeField] private Vector3 bacteriumBody = new(0.7f, 0.7f, 1.3f);
        [Tooltip("How far forward the eyes sit on the longer fronts, m.")]
        [SerializeField] private float shifterEyesForward = 0.12f, bacteriumEyesForward = 0.2f;

        [Header("Models (Phase 19.4)")]
        [Tooltip("Each species' own body model (body, face and trim), shown one at a time. Empty: the grey-box sphere above.")]
        [SerializeField] private GameObject[] bodyModels = new GameObject[0];
        [Tooltip("The renderer a Slick coat or Faint tints on each model.")]
        [SerializeField] private Renderer[] modelShells = new Renderer[0];
        [SerializeField] private Mesh nubMesh;
        [SerializeField] private Material tailMaterial;
        [Tooltip("The shape-shifter model's centre, for its coat of nubs.")]
        [SerializeField] private Vector3 shifterCentre = Vector3.zero;
        [Tooltip("Where the bacterium model's flagellum starts, behind its motor.")]
        [SerializeField] private float tailStart = -0.6f;

        private Vector3[] eyeRest = new Vector3[0];
        private Transform coat, tail, shield;
        private Transform[] tailJoints = new Transform[0];
        private Renderer[] nubRenderers = new Renderer[0];
        private Vector3[] nubRest = new Vector3[0];
        private bool glowing;
        private float poppedAt = -100f, lashedAt = -100f;
        private float lashSide = 1f, tailTurn, coatTime;
        private string shownId;
        private SpikeRam ram;
        private ImmuneTarget target;
        private Movement.PlayerVisual motion;

        public string ShownId => shownId;
        public bool CoatShown => coat != null && coat.gameObject.activeSelf;
        public bool TailShown => tail != null && tail.gameObject.activeSelf;
        public bool ShieldShown => shield != null && shield.gameObject.activeSelf;
        public bool Glowing => glowing;
        public bool UsesModels => bodyModels.Length == 3;

        /// <summary>
        /// Use a model per species (virus, shape-shifter, bacterium) in place of the grey-box sphere. Each model is drawn
        /// at its own size; <paramref name="shells"/> are the renderers a Slick coat or Faint tints. Call before Awake
        /// (the builder does), so the coat and the flagellum are built to fit the models.
        /// </summary>
        public void UseModels(GameObject virus, GameObject shifter, GameObject bacterium, Renderer[] shells, Mesh nub,
            Vector3 shifterSize, Vector3 shifterCentrePoint, float flagellumStart, Material flagellum)
        {
            bodyModels = new[] { virus, shifter, bacterium };
            modelShells = shells ?? new Renderer[0];
            nubMesh = nub;
            shifterBody = shifterSize;
            shifterCentre = shifterCentrePoint;
            tailStart = flagellumStart;
            tailMaterial = flagellum;
            if (tail != null) Paint(tail.GetComponentsInChildren<Renderer>(true), TailMaterial);
        }

        private Material TailMaterial => tailMaterial != null ? tailMaterial : nubMaterial;

        public void Configure(Renderer bodyRenderer, Material virus, Material shifter, Material bacterium, Transform[] eyeTransforms,
            GameObject[] virusParts, Material nubs, Material glow, Material slime)
        {
            body = bodyRenderer;
            virusMaterial = virus;
            shifterMaterial = shifter;
            bacteriumMaterial = bacterium;
            eyes = eyeTransforms ?? new Transform[0];
            eyeRest = new Vector3[eyes.Length];
            for (int i = 0; i < eyes.Length; i++) if (eyes[i] != null) eyeRest[i] = eyes[i].localPosition;
            virusOnly = virusParts ?? new GameObject[0];
            nubMaterial = nubs;
            glowMaterial = glow;
            slimeMaterial = slime;
            Paint(nubRenderers, nubMaterial);
            if (tail != null) Paint(tail.GetComponentsInChildren<Renderer>(true), TailMaterial);
            if (shield != null) Paint(shield.GetComponentsInChildren<Renderer>(true), slimeMaterial);
        }

        private void Awake()
        {
            eyeRest = new Vector3[eyes.Length];
            for (int i = 0; i < eyes.Length; i++) if (eyes[i] != null) eyeRest[i] = eyes[i].localPosition;
            // Built now, hidden, so hiding you inside a cell (PlayerVisual) covers them even before you first switch.
            BuildCoat();
            BuildTail();
            BuildShield();
            ram = GetComponentInParent<SpikeRam>();
            target = GetComponentInParent<ImmuneTarget>();
            motion = GetComponent<Movement.PlayerVisual>();
            if (!TryGetComponent(out AccessoryLook _)) gameObject.AddComponent<AccessoryLook>();
        }

        private void OnEnable()
        {
            PlayerSpecies.Changed += Show;
            SpeciesAbilities.Used += OnUsed;
            if (ram != null) ram.Lashed += OnLashed;
            Show();
        }

        private void OnDisable()
        {
            PlayerSpecies.Changed -= Show;
            SpeciesAbilities.Used -= OnUsed;
            if (ram != null) ram.Lashed -= OnLashed;
        }

        private void OnUsed(string ability)
        {
            if (ability == SpeciesCatalog.Find(SpeciesCatalog.ShapeShifter).Skill) poppedAt = Time.time;
        }

        private void OnLashed(Vector3 direction, int hits)
        {
            lashedAt = Time.time;
            lashSide = ram.LashSide;
        }

        /// <summary>Dress the body as the species you're playing now.</summary>
        public void Show()
        {
            string id = PlayerSpecies.CurrentId;
            bool shifter = id == SpeciesCatalog.ShapeShifter, bacterium = id == SpeciesCatalog.Bacterium;
            shownId = id;
            if (UsesModels)
            {
                int shown = bacterium ? 2 : shifter ? 1 : 0;
                for (int i = 0; i < bodyModels.Length; i++)
                    if (bodyModels[i] != null) bodyModels[i].SetActive(i == shown);
                body = shown < modelShells.Length ? modelShells[shown] : null;
                if (bodyModels[1] != null) bodyModels[1].transform.localScale = Vector3.one;
                foreach (GameObject g in virusOnly) if (g != null) g.SetActive(!bacterium);
                if (coat != null) coat.gameObject.SetActive(shifter);
                if (tail != null) tail.gameObject.SetActive(bacterium);
                if (shield != null && !bacterium) shield.gameObject.SetActive(false);
                MutationLook mutations = GetComponent<MutationLook>();
                if (mutations != null)
                {
                    mutations.SetBody(body);
                    mutations.Refresh();
                }
                return;
            }
            if (body != null)
            {
                Material m = bacterium ? bacteriumMaterial : shifter ? shifterMaterial : virusMaterial;
                if (m != null) body.sharedMaterial = m;
                body.transform.localScale = bacterium ? bacteriumBody : shifter ? shifterBody : virusBody;
            }
            float forward = bacterium ? bacteriumEyesForward : shifter ? shifterEyesForward : 0f;
            for (int i = 0; i < eyes.Length; i++)
                if (eyes[i] != null) eyes[i].localPosition = eyeRest[i] + Vector3.forward * forward;
            foreach (GameObject g in virusOnly) if (g != null) g.SetActive(!bacterium);
            if (coat != null) coat.gameObject.SetActive(shifter);
            if (tail != null) tail.gameObject.SetActive(bacterium);
            if (shield != null && !bacterium) shield.gameObject.SetActive(false);
            // The shell's tint (Slick coat, Faint) is painted over the body's colour: paint it again.
            MutationLook look = GetComponent<MutationLook>();
            if (look != null) look.Refresh();
        }

        private void LateUpdate()
        {
            if (CoatShown) AnimateCoat();
            if (TailShown) AnimateTail();
            if (shield != null)
            {
                bool up = target != null && target.ShieldUp && shownId == SpeciesCatalog.Bacterium;
                if (shield.gameObject.activeSelf != up) shield.gameObject.SetActive(up);
            }
        }

        private void AnimateCoat()
        {
            if (body == null) return;
            bool glow = Disguise.AllFresh;
            if (glow != glowing)
            {
                glowing = glow;
                Paint(nubRenderers, glow && glowMaterial != null ? glowMaterial : nubMaterial);
            }
            // A Shift: a quick squeeze and pop. New shape: the coat turns slowly round the body.
            float k = Mathf.Clamp01((Time.time - poppedAt) / PopTime);
            float squeeze = k < 1f ? 1f - 0.25f * Mathf.Sin(k * Mathf.PI) : 1f;
            Vector3 size = UsesModels ? Vector3.one : shifterBody;
            Transform squeezed = UsesModels && bodyModels[1] != null ? bodyModels[1].transform : body.transform;
            squeezed.localScale = new Vector3(size.x * squeeze, size.y * squeeze, size.z / Mathf.Max(0.5f, squeeze));
            coat.localScale = Vector3.one * squeeze;
            coat.localRotation = glowing ? Quaternion.Euler(0f, 0f, Time.time * 40f) : Quaternion.identity;
            // A ripple runs back through the nubs, quicker and taller the harder it swims, flat while it's frozen.
            float effort = motion != null ? motion.SwimEffort : 0f, still = motion != null ? motion.Stillness : 0f;
            coatTime += Time.deltaTime * Mathf.Lerp(2.5f, 10f, effort);
            float height = Mathf.Lerp(0.1f, 0.38f, effort) * (1f - still);
            for (int i = 0; i < nubRest.Length; i++)
            {
                if (nubRenderers[i] == null) continue;
                Vector3 s = nubRest[i];
                float ripple = 1f + height * Mathf.Sin(coatTime + nubRenderers[i].transform.localPosition.z * 7f) - 0.25f * still;
                nubRenderers[i].transform.localScale = new Vector3(s.x, s.y * ripple, s.z);
            }
        }

        /// <summary>
        /// The flagellum turns like a corkscrew (faster the harder it swims, barely while frozen), and on a lash coils
        /// back and sweeps from one side to the other.
        /// </summary>
        private void AnimateTail()
        {
            float k = Mathf.Clamp01((Time.time - lashedAt) / LashTime);
            float lash = 75f * lashSide * Movement.MotionMath.LashSwing(k);
            float blend = k < 1f ? Mathf.Sin(k * Mathf.PI) : 0f;
            float effort = motion != null ? motion.SwimEffort : 0f, still = motion != null ? motion.Stillness : 0f;
            tailTurn += Time.deltaTime * Mathf.Lerp(5f, 15f, effort) * (1f - 0.85f * still);
            float width = Mathf.Lerp(16f, 22f, effort) * (1f - 0.6f * still);
            for (int i = 0; i < tailJoints.Length; i++)
            {
                float wave = Mathf.Sin(tailTurn - i * 0.9f) * width, lift = Mathf.Cos(tailTurn - i * 0.9f) * width;
                float yaw = Mathf.Lerp(wave, i == 0 ? lash : lash * 0.25f, blend);
                tailJoints[i].localRotation = Quaternion.Euler(Mathf.Lerp(lift, 0f, blend), yaw, 0f);
            }
        }

        /// <summary>
        /// Somebody else (Phase 36): a copy of <paramref name="from"/>'s body as the germ <paramref name="species"/>, its shell
        /// painted <paramref name="shell"/>. Only its face is alive. Make it under a sleeping parent, so none of the player's
        /// scripts ever starts on it.
        /// </summary>
        public static Transform Figure(SpeciesLook from, string species, Transform parent, Color shell)
        {
            GameObject clone = Instantiate(from.gameObject, parent);
            clone.name = "Figure";
            clone.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            var look = clone.GetComponent<SpeciesLook>();
            bool bacterium = species == SpeciesCatalog.Bacterium;
            int shown = bacterium ? 2 : species == SpeciesCatalog.ShapeShifter ? 1 : 0;
            for (int i = 0; i < look.bodyModels.Length; i++) if (look.bodyModels[i] != null) look.bodyModels[i].SetActive(i == shown);
            foreach (GameObject g in look.virusOnly) if (g != null) g.SetActive(!bacterium);
            Renderer skin = shown < look.modelShells.Length ? look.modelShells[shown] : null;
            if (skin != null) skin.sharedMaterial = new Material(skin.sharedMaterial) { color = shell, name = "Figure Shell", hideFlags = HideFlags.DontSave };
            foreach (Transform t in clone.transform)
            {
                if (t.name == "Shape-shifter Coat") t.gameObject.SetActive(shown == 1);
                else if (t.name == "Bacterium Flagellum") t.gameObject.SetActive(bacterium);
                else if (t.name is "Slime Shield" or AccessoryLook.PartName) t.gameObject.SetActive(false);
            }
            MutationLook.HideParts(clone.transform);
            MonoBehaviour[] scripts = clone.GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = scripts.Length - 1; i >= 0; i--) if (scripts[i] is not FaceLook) DestroyImmediate(scripts[i]);
            foreach (Collider c in clone.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c);
            return clone.transform;
        }

        // ---- Building the parts ----

        /// <summary>The shape-shifter's stubby nubs, spread evenly over the bean, leaving the face and the spike on top clear.</summary>
        private void BuildCoat()
        {
            if (coat != null) return;
            coat = Group("Shape-shifter Coat");
            var list = new System.Collections.Generic.List<Renderer>();
            Vector3 half = shifterBody * 0.5f;
            float golden = Mathf.PI * (3f - Mathf.Sqrt(5f));
            for (int i = 0; list.Count < Nubs && i < Nubs * 3; i++)
            {
                // A Fibonacci sphere, stretched onto the bean.
                float y = 1f - 2f * (i + 0.5f) / (Nubs * 1.6f);
                if (y < -1f) break;
                float r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
                var dir = new Vector3(Mathf.Cos(golden * i) * r, y, Mathf.Sin(golden * i) * r);
                if (dir.z > 0.55f || dir.y > 0.8f) continue;
                Vector3 at = Vector3.Scale(dir, half);
                Vector3 normal = new Vector3(dir.x / half.x, dir.y / half.y, dir.z / half.z).normalized;
                if (nubMesh != null)
                    list.Add(MeshPiece(coat, nubMesh, shifterCentre + at - normal * 0.012f, Quaternion.FromToRotation(Vector3.up, normal), nubMaterial));
                else
                    list.Add(Piece(coat, PrimitiveType.Cylinder, at + normal * 0.03f, Quaternion.FromToRotation(Vector3.up, normal),
                        new Vector3(0.05f, 0.04f, 0.05f), nubMaterial));
            }
            nubRenderers = list.ToArray();
            nubRest = new Vector3[nubRenderers.Length];
            for (int i = 0; i < nubRest.Length; i++) nubRest[i] = nubRenderers[i].transform.localScale;
            coat.gameObject.SetActive(false);
        }

        /// <summary>The bacterium's flagellum: a chain of thin segments off its back end, each joint bending a little.</summary>
        private void BuildTail()
        {
            if (tail != null) return;
            tail = Group("Bacterium Flagellum");
            tail.localPosition = new Vector3(0f, 0f, UsesModels ? tailStart : -bacteriumBody.z * 0.5f + 0.05f);
            tailJoints = new Transform[TailSegments];
            Transform parent = tail;
            const float length = 0.26f;
            for (int i = 0; i < TailSegments; i++)
            {
                var joint = new GameObject($"Joint {i + 1}").transform;
                joint.SetParent(parent, false);
                joint.localPosition = i == 0 ? Vector3.zero : new Vector3(0f, 0f, -length);
                tailJoints[i] = joint;
                float thick = Mathf.Lerp(0.07f, 0.035f, i / (float)(TailSegments - 1));
                // A capsule lies along Y: turn it to point back along -Z, centred half a segment behind the joint.
                Piece(joint, PrimitiveType.Capsule, new Vector3(0f, 0f, -length * 0.5f), Quaternion.Euler(90f, 0f, 0f),
                    new Vector3(thick, length * 0.5f, thick), TailMaterial);
                parent = joint;
            }
            tail.gameObject.SetActive(false);
        }

        /// <summary>The slime shield: a thick disc of biofilm just in front of the face.</summary>
        private void BuildShield()
        {
            if (shield != null) return;
            shield = Group("Slime Shield");
            shield.localPosition = new Vector3(0f, 0f, bacteriumBody.z * 0.5f + 0.25f);
            Piece(shield, PrimitiveType.Sphere, Vector3.zero, Quaternion.identity, new Vector3(1.1f, 1.1f, 0.16f), slimeMaterial);
            shield.gameObject.SetActive(false);
        }

        private Transform Group(string name)
        {
            var g = new GameObject(name).transform;
            g.SetParent(transform, false);
            return g;
        }

        private static Renderer Piece(Transform parent, PrimitiveType type, Vector3 at, Quaternion rotation, Vector3 size, Material m)
        {
            var p = GameObject.CreatePrimitive(type);
            p.name = type.ToString();
            Destroy(p.GetComponent<Collider>());
            p.transform.SetParent(parent, false);
            p.transform.SetLocalPositionAndRotation(at, rotation);
            p.transform.localScale = size;
            Renderer r = p.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (m != null) r.sharedMaterial = m;
            return r;
        }

        private static Renderer MeshPiece(Transform parent, Mesh mesh, Vector3 at, Quaternion rotation, Material m)
        {
            var p = new GameObject(mesh.name);
            p.transform.SetParent(parent, false);
            p.transform.SetLocalPositionAndRotation(at, rotation);
            p.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = p.AddComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (m != null) r.sharedMaterial = m;
            return r;
        }

        private static void Paint(Renderer[] renderers, Material m)
        {
            if (m == null) return;
            foreach (Renderer r in renderers) if (r != null) r.sharedMaterial = m;
        }
    }
}
