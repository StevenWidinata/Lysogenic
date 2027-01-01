using System.Collections.Generic;
using UnityEngine;

namespace Lysogenic.Progression
{
    /// <summary>
    /// Shows every mutation the germ has grown, so a build reads at a glance. Since Phase 20.2 the parts are Blender
    /// models that come inside each species' model file (docs/art/characters.blend), one piece per object named
    /// <c>MU_&lt;species&gt;_&lt;mutation id&gt;_&lt;material&gt;_&lt;n&gt;</c>, fitted to that body: spare spikes as buds, a
    /// clamp on the spike, docking hands, ear muffs, camouflage blotches, drips, springs, a fin, a domino mask, a
    /// stitched seam, roots, buds, armour plates and a spore pod; grip pads come on the legs. Each piece's origin is
    /// where it meets the body, so it pops in from there when bought. A piece ending <c>_copy</c> (the virus's little
    /// tail) shows only on a body with no legs: the player's Strong tail thickens the legs instead. Slick coat also
    /// glosses the shell and Faint fades it. A body with no model pieces (a grey-box copy) still gets the old
    /// primitive parts. The player, every swarm copy and the mutation screen's preview each carry one.
    /// </summary>
    public sealed class MutationLook : MonoBehaviour
    {
        private const string PartPrefix = "Mutation: ";
        private const string ModelPrefix = "MU_";
        private const float PopTime = 0.45f;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
        /// <summary>Tissue colour a Faint shell fades towards.</summary>
        private static readonly Color Tissue = new(0.74f, 0.66f, 0.68f);
        private static readonly Color CoatTint = new(0.86f, 0.95f, 1f);

        [SerializeField] private Renderer body;
        [Tooltip("The visible fiber meshes (children of the leg hips). None on a swarm copy.")]
        [SerializeField] private Transform[] fibers = new Transform[0];
        [SerializeField] private Vector3[] fiberBaseScale = new Vector3[0];
        [SerializeField] private Vector3[] fiberBasePos = new Vector3[0];
        [SerializeField] private Material partMaterial, budMaterial;
        [SerializeField] private Mesh blockMesh, starMesh;
        [Tooltip("1 on the player; a copy's body is smaller.")]
        [SerializeField] private float size = 1f;
        [Tooltip("Where the body's centre is, before size. The parts' layout is for a 0.9 m ball at the origin; a model's head can sit higher.")]
        [SerializeField] private Vector3 partOrigin = Vector3.zero;
        [Tooltip("The body's radius as a share of that 0.45 m ball: the parts' layout is scaled by it.")]
        [SerializeField] private float partReach = 1f;

        private readonly Dictionary<string, List<Transform>> parts = new();
        private readonly Dictionary<Transform, Vector3> partScale = new();
        private readonly Dictionary<string, float> popStart = new();
        private readonly HashSet<string> modelled = new();
        private MaterialPropertyBlock props;
        private bool built;

        public float Size => size;
        public Renderer Body => body;

        /// <summary>Lay the parts out on a body centred at <paramref name="origin"/>, <paramref name="reach"/> times the grey-box ball's size.</summary>
        public void PlaceOn(Vector3 origin, float reach)
        {
            partOrigin = origin;
            partReach = Mathf.Max(0.01f, reach);
        }

        /// <summary>The shell a Slick coat or Faint tints: the body of the species you're playing.</summary>
        public void SetBody(Renderer bodyRenderer)
        {
            if (body == bodyRenderer) return;
            if (body != null) body.SetPropertyBlock(null);
            body = bodyRenderer;
            PaintShell();
        }

        public void Configure(Renderer bodyRenderer, Transform[] fiberMeshes, Material parts, Material buds, Mesh blockShape, Mesh starShape, float scale = 1f)
        {
            body = bodyRenderer;
            fibers = fiberMeshes ?? new Transform[0];
            fiberBaseScale = new Vector3[fibers.Length];
            fiberBasePos = new Vector3[fibers.Length];
            for (int i = 0; i < fibers.Length; i++)
            {
                fiberBaseScale[i] = fibers[i].localScale;
                fiberBasePos[i] = fibers[i].localPosition;
            }
            partMaterial = parts;
            budMaterial = buds;
            blockMesh = blockShape;
            starMesh = starShape;
            size = scale;
            Refresh();
        }

        /// <summary>Give a swarm copy the same look as <paramref name="template"/>, at <paramref name="scale"/> of its size.</summary>
        public static MutationLook Dress(GameObject copy, Renderer copyBody, MutationLook template, Material fallbackPart, float scale)
        {
            var look = copy.AddComponent<MutationLook>();
            Material part = template != null && template.partMaterial != null ? template.partMaterial : fallbackPart;
            Material bud = template != null && template.budMaterial != null ? template.budMaterial : part;
            if (template != null) look.PlaceOn(template.partOrigin, template.partReach);
            look.Configure(copyBody, null, part, bud, template != null ? template.blockMesh : null, template != null ? template.starMesh : null, scale);
            return look;
        }

        private void OnEnable()
        {
            Genome.Changed += Refresh;
            Genome.Bought += OnBought;
            PlayerSpecies.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            Genome.Changed -= Refresh;
            Genome.Bought -= OnBought;
            PlayerSpecies.Changed -= Refresh;
        }

        /// <summary>Take every grown part off a copy of a body: it's somebody else, with none of your mutations.</summary>
        public static void HideParts(Transform copy)
        {
            foreach (Transform t in copy.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith(PartPrefix) || ModelPartId(t.name) != null) t.gameObject.SetActive(false);
        }

        /// <summary>True if this look is showing <paramref name="id"/> right now.</summary>
        public bool Shows(string id)
        {
            if (!built) return false;
            if (id == MutationTree.StrongTail && fibers.Length > 0) return fibers[0] != null && fibers[0].localScale.x > fiberBaseScale[0].x * 1.1f;
            if (id == MutationTree.SlickCoat || id == MutationTree.Faint) return Genome.Has(id) && body != null;
            return parts.TryGetValue(id, out List<Transform> list) && list.Count > 0 && list[0] != null && list[0].gameObject.activeSelf;
        }

        /// <summary>The pop as a part grows in: 0 at the start, a little past 1, then settling on 1.</summary>
        public static float Pop01(float t)
        {
            if (t >= 1f) return 1f;
            if (t <= 0f) return 0f;
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        private void OnBought(Mutation m)
        {
            if (!isActiveAndEnabled) return;
            popStart[m.Id] = Time.unscaledTime;
            Refresh();
            ApplyPops();
        }

        private void Update()
        {
            if (popStart.Count > 0) ApplyPops();
        }

        private void ApplyPops()
        {
            List<string> done = null;
            foreach (KeyValuePair<string, float> p in popStart)
            {
                float k = Pop01((Time.unscaledTime - p.Value) / PopTime);
                if (parts.TryGetValue(p.Key, out List<Transform> list))
                    foreach (Transform t in list)
                        if (t != null && partScale.TryGetValue(t, out Vector3 s)) t.localScale = s * k;
                if (p.Key == MutationTree.StrongTail || p.Key == MutationTree.SureGrip) ShapeFibers(p.Key == MutationTree.StrongTail ? k : 1f);
                if (k >= 1f && Time.unscaledTime - p.Value >= PopTime) (done ??= new List<string>()).Add(p.Key);
            }
            if (done != null) foreach (string id in done) popStart.Remove(id);
        }

        public void Refresh()
        {
            if (body == null && fibers.Length == 0) return;
            EnsureBuilt();
            GrowStuds();
            foreach (KeyValuePair<string, List<Transform>> p in parts)
            {
                bool on = Genome.Works(p.Key);
                foreach (Transform t in p.Value)
                    if (t != null && t.gameObject.activeSelf != on) t.gameObject.SetActive(on);
            }
            // A fiber pop under way keeps its size; the next Update carries it on.
            ShapeFibers(popStart.TryGetValue(MutationTree.StrongTail, out float began) ? Pop01((Time.unscaledTime - began) / PopTime) : 1f);
            PaintShell();
        }

        // ---- Shell and fibers ----

        private void PaintShell()
        {
            if (body == null || body.sharedMaterial == null) return;
            Material m = body.sharedMaterial;
            Color c = m.HasProperty(BaseColorId) ? m.GetColor(BaseColorId) : Color.white;
            float smooth = m.HasProperty(SmoothnessId) ? m.GetFloat(SmoothnessId) : 0.5f;
            bool coat = Genome.Has(MutationTree.SlickCoat), faint = Genome.Has(MutationTree.Faint);
            if (!coat && !faint)
            {
                if (props != null) body.SetPropertyBlock(null);
                return;
            }
            if (coat) { c *= CoatTint; smooth = 0.95f; }
            if (faint) c = Color.Lerp(c, Tissue, 0.45f);
            props ??= new MaterialPropertyBlock();
            props.SetColor(BaseColorId, c);
            props.SetFloat(SmoothnessId, smooth);
            body.SetPropertyBlock(props);
        }

        /// <summary>Strong tail makes the fibers thicker and longer; Sure grip pads sit on their tips.</summary>
        private void ShapeFibers(float grow)
        {
            if (fibers.Length == 0 || fiberBaseScale.Length != fibers.Length) return;
            bool strong = Genome.Has(MutationTree.StrongTail);
            float thick = strong ? Mathf.LerpUnclamped(1f, 1.45f, grow) : 1f;
            float length = strong ? Mathf.LerpUnclamped(1f, 1.25f, grow) : 1f;
            parts.TryGetValue(MutationTree.SureGrip, out List<Transform> pads);
            for (int i = 0; i < fibers.Length; i++)
            {
                if (fibers[i] == null) continue;
                Vector3 s = fiberBaseScale[i];
                fibers[i].localScale = new Vector3(s.x * thick, s.y * length, s.z * thick);
                fibers[i].localPosition = fiberBasePos[i] * length;
                // The capsule's centre is half way along the fiber, so its tip is twice as far out. Model pads ride the feet.
                if (pads != null && !modelled.Contains(MutationTree.SureGrip) && i < pads.Count && pads[i] != null)
                    pads[i].localPosition = fiberBasePos[i] * length * 2f;
            }
        }

        // ---- Building the parts ----

        private void EnsureBuilt()
        {
            if (built) return;
            built = true;
            // A clone (the mutation screen's preview) already carries the parts: reuse them.
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith(PartPrefix))
                {
                    Add(t.name.Substring(PartPrefix.Length), t);
                    continue;
                }
                string modelId = ModelPartId(t.name);
                if (modelId == null) continue;
                if (t.name.EndsWith("_copy") && fibers.Length > 0)
                {
                    // The legless copy's tail: the player shows Strong tail on its legs.
                    t.gameObject.SetActive(false);
                    continue;
                }
                Add(modelId, t);
                modelled.Add(modelId);
            }
            foreach (Mutation m in MutationTree.All)
                if (!parts.ContainsKey(m.Id)) Make(m.Id);
        }

        // ---- A germ's own powers (Phase 36.3)

        /// <summary>Where the eight sit: round the back and the sides, high and low by turns, never over the face. Degrees round from the front, and up.</summary>
        private static readonly Vector2[] StudAt = { new(105f, 34f), new(140f, -8f), new(180f, 40f), new(220f, -8f), new(255f, 34f), new(90f, -14f), new(180f, -4f), new(270f, -14f) };

        /// <summary>Make a part for each of this germ's own powers the first time it works. Small copies of you do without.</summary>
        private void GrowStuds()
        {
            if (size < 1f || body == null) return;
            int i = 0;
            foreach (Mutation m in MutationTree.All)
            {
                if (m.Own == null || m.Own != PlayerSpecies.CurrentId) continue;
                Vector2 at = StudAt[i++ % StudAt.Length];
                if (!Genome.Has(m.Id) || parts.ContainsKey(m.Id)) continue;
                Vector3 d = Quaternion.Euler(-at.y, at.x, 0f) * Vector3.forward;
                // On the shell's own surface, near enough: the ball that fits its box.
                Bounds b = body.localBounds;
                Vector3 p = transform.InverseTransformPoint(body.transform.TransformPoint(b.center + Vector3.Scale(d, b.extents) * 0.93f));
                Vector3 c = transform.InverseTransformPoint(body.transform.TransformPoint(b.center));
                Transform g = MutationStuds.Make(m.Trait, transform);
                g.name = PartPrefix + m.Id;
                g.SetLocalPositionAndRotation(p, Quaternion.FromToRotation(Vector3.up, (p - c).normalized));
                Add(m.Id, g);
            }
        }

        /// <summary>The mutation a model piece belongs to (<c>MU_VR_quick-lock_Gold_1</c> → quick-lock), or null.</summary>
        public static string ModelPartId(string objectName)
        {
            if (objectName == null || !objectName.StartsWith(ModelPrefix)) return null;
            string[] bits = objectName.Split('_');
            if (bits.Length < 4) return null;
            string id = bits[2];
            return MutationTree.Find(id) != null ? id : null;
        }

        /// <summary>True if <paramref name="id"/> is shown by Blender pieces on this body rather than grey-box shapes.</summary>
        public bool IsModelled(string id) => modelled.Contains(id);

        private void Add(string id, Transform t)
        {
            if (!parts.TryGetValue(id, out List<Transform> list)) parts[id] = list = new List<Transform>();
            list.Add(t);
            partScale[t] = t.localScale;
        }

        private void Make(string id)
        {
            switch (id)
            {
                case MutationTree.BlockSpike: Bud(id, new Vector3(-0.3f, 0.3f, -0.12f), blockMesh, PrimitiveType.Cube); break;
                case MutationTree.StarSpike: Bud(id, new Vector3(0.3f, 0.3f, -0.12f), starMesh, PrimitiveType.Sphere); break;
                case MutationTree.QuickLock:
                    // A collar half way up the spike.
                    Group(id, g => Piece(g, PrimitiveType.Cylinder, new Vector3(0f, 0.62f, 0f), new Vector3(0.13f, 0.015f, 0.13f), Quaternion.identity, partMaterial));
                    break;
                case MutationTree.CrowdEntry:
                    // Three nubs round the base of the spike: the docking hands the copies use.
                    Group(id, g =>
                    {
                        for (int i = 0; i < 3; i++)
                        {
                            float a = i * 120f * Mathf.Deg2Rad + 0.5f;
                            Piece(g, PrimitiveType.Sphere, new Vector3(Mathf.Cos(a) * 0.17f, 0.41f, Mathf.Sin(a) * 0.17f), Vector3.one * 0.08f, Quaternion.identity, partMaterial);
                        }
                    });
                    break;
                case MutationTree.QuietBurst:
                    // A padded band round the middle, just below the eyes.
                    Group(id, g => Piece(g, PrimitiveType.Cylinder, new Vector3(0f, -0.14f, 0f), new Vector3(0.89f, 0.03f, 0.89f), Quaternion.identity, partMaterial));
                    break;
                case MutationTree.SlowAlarm:
                    // Camouflage spots on the sides and back, never over the face.
                    Group(id, g =>
                    {
                        Vector3[] at = { new(0.62f, 0.12f, -0.5f), new(-0.58f, -0.22f, -0.45f), new(0.25f, -0.55f, -0.62f), new(-0.3f, 0.45f, -0.7f), new(0.75f, -0.3f, 0.1f) };
                        foreach (Vector3 d in at)
                        {
                            Vector3 n = d.normalized;
                            Piece(g, PrimitiveType.Sphere, n * 0.43f, new Vector3(0.13f, 0.13f, 0.04f), Quaternion.LookRotation(n), partMaterial);
                        }
                    });
                    break;
                case MutationTree.SlickCoat:
                case MutationTree.Faint:
                    break; // the shell's colour and gloss, see PaintShell
                case MutationTree.StrongTail:
                    // The player's fibers grow (ShapeFibers). A copy has none, so it grows a little tail.
                    if (fibers.Length == 0)
                        Group(id, g => Piece(g, PrimitiveType.Capsule, new Vector3(0f, -0.05f, -0.55f), new Vector3(0.12f, 0.2f, 0.12f), Quaternion.Euler(90f, 0f, 0f), partMaterial));
                    break;
                case MutationTree.SureGrip:
                    if (fibers.Length > 0)
                    {
                        // A pad on the tip of every fiber.
                        foreach (Transform f in fibers)
                        {
                            if (f == null) continue;
                            var pad = new GameObject(PartPrefix + id).transform;
                            pad.SetParent(f.parent, false);
                            Piece(pad, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.1f, Quaternion.identity, budMaterial, unscaledPosition: true);
                            Add(id, pad);
                        }
                    }
                    else
                    {
                        Group(id, g =>
                        {
                            Piece(g, PrimitiveType.Sphere, new Vector3(0.16f, -0.42f, 0f), Vector3.one * 0.13f, Quaternion.identity, budMaterial);
                            Piece(g, PrimitiveType.Sphere, new Vector3(-0.16f, -0.42f, 0f), Vector3.one * 0.13f, Quaternion.identity, budMaterial);
                        });
                    }
                    break;
                case MutationTree.LongSpring:
                    // Two fins on the sides, swept back: springs for pushing off.
                    Group(id, g =>
                    {
                        Piece(g, PrimitiveType.Cube, new Vector3(0.44f, -0.02f, -0.12f), new Vector3(0.025f, 0.11f, 0.22f), Quaternion.Euler(0f, 22f, 0f), partMaterial);
                        Piece(g, PrimitiveType.Cube, new Vector3(-0.44f, -0.02f, -0.12f), new Vector3(0.025f, 0.11f, 0.22f), Quaternion.Euler(0f, -22f, 0f), partMaterial);
                    });
                    break;
                case MutationTree.AgainstCurrent:
                    // A fin along the back that cuts through the current.
                    Group(id, g => Piece(g, PrimitiveType.Cube, new Vector3(0f, 0.3f, -0.36f), new Vector3(0.03f, 0.22f, 0.24f), Quaternion.Euler(-35f, 0f, 0f), partMaterial));
                    break;
            }
        }

        /// <summary>A short stalk with the spike's shape on its tip, facing back towards the camera like the worn spike.</summary>
        private void Bud(string id, Vector3 at, Mesh shape, PrimitiveType fallback)
        {
            Group(id, g =>
            {
                Vector3 n = at.normalized;
                Piece(g, PrimitiveType.Cylinder, at, new Vector3(0.035f, 0.06f, 0.035f), Quaternion.FromToRotation(Vector3.up, n), partMaterial);
                Vector3 tip = at + n * 0.08f;
                if (shape != null)
                {
                    var cap = new GameObject("Shape");
                    cap.transform.SetParent(g, false);
                    cap.transform.SetLocalPositionAndRotation(At(tip), Quaternion.Euler(0f, 180f, 0f));
                    cap.transform.localScale = Vector3.one * 0.065f * size * partReach;
                    cap.AddComponent<MeshFilter>().sharedMesh = shape;
                    cap.AddComponent<MeshRenderer>().sharedMaterial = budMaterial;
                }
                else Piece(g, fallback, tip, Vector3.one * 0.07f, Quaternion.identity, budMaterial);
            });
        }

        private void Group(string id, System.Action<Transform> build)
        {
            var g = new GameObject(PartPrefix + id).transform;
            g.SetParent(transform, false);
            build(g);
            Add(id, g);
        }

        /// <summary>A point of the grey-box layout, placed on this body.</summary>
        private Vector3 At(Vector3 layout) => (partOrigin + layout * partReach) * size;

        /// <summary>A collider-free primitive. Positions and sizes are for the player's body; <see cref="size"/> scales them.</summary>
        private void Piece(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Quaternion rot, Material mat, bool unscaledPosition = false)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            DestroyImmediate(go.GetComponent<Collider>());
            go.name = type.ToString();
            go.transform.SetParent(parent, false);
            go.transform.SetLocalPositionAndRotation(unscaledPosition ? pos : At(pos), rot);
            go.transform.localScale = scale * size * partReach;
            Renderer r = go.GetComponent<Renderer>();
            if (mat != null) r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
