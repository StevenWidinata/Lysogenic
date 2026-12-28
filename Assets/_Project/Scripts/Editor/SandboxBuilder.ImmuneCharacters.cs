using System.Collections.Generic;
using Lysogenic.World;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lysogenic.EditorTools
{
    /// <summary>
    /// Phase 19.4b: the immune characters as models made in Blender (docs/art/characters.blend), in place of grey-box
    /// spheres. Each keeps its real shape and wears the mascot's kind of face: the macrophage a big blob with blunt
    /// reaching arms and a hungry open mouth, the neutrophil a grainy ball with a determined brow, the T cell a smooth
    /// ball with little Y-shaped receptors and its big nucleus worn like a beret, and the dust keeper (the lungs boss,
    /// an alveolar macrophage) a lumpy six-armed heap speckled with dust, grumpy brows and a round shouting mouth.
    /// The nucleus sits on the back, where a chasing player sees it glow when the weak spot opens.
    /// </summary>
    public static partial class SandboxBuilder
    {
        // Calm colours: each body's own colour, which AgentLook warms as the cell notices you.
        private static readonly Color MacrophageCalm = new(0.86f, 0.84f, 0.7f);
        private static readonly Color NeutrophilCalm = new(0.86f, 0.82f, 0.9f);
        private static readonly Color TCellCalm = new(0.7f, 0.82f, 0.95f);
        private static readonly Color DustKeeperCalm = new(0.84f, 0.78f, 0.64f);

        /// <summary>
        /// An immune character's model file, how wide its body is in the file (it's scaled to the cell's size), and its
        /// body material (styled in StyleToon: it wobbles and keeps its own colour in shadow).
        /// </summary>
        private readonly struct ImmuneModel
        {
            public readonly string File, Material;
            public readonly float Fit;
            public readonly Color Colour;
            public ImmuneModel(string file, float fit, string material, Color colour) { File = file; Fit = fit; Material = material; Colour = colour; }
        }

        private static readonly ImmuneModel MacrophageModel = new("CH_Macrophage", 1.2f, "Character_Macrophage", MacrophageCalm);
        private static readonly ImmuneModel NeutrophilModel = new("CH_Neutrophil", 1f, "Character_Neutrophil", NeutrophilCalm);
        private static readonly ImmuneModel TCellModel = new("CH_TCell", 0.95f, "Character_TCell", TCellCalm);
        private static readonly ImmuneModel DustKeeperModel = new("CH_DustKeeper", 1.4f, "Character_DustKeeper", DustKeeperCalm);

        /// <summary>
        /// An immune character's model under <paramref name="parent"/>, sized so its body is about 2 × radius across.
        /// Its body part becomes "Body" (the renderer AgentLook tints and swells) and every other part is moved under
        /// it, so the face swells with it; its nucleus becomes "Nucleus", the part AgentLook lights up as the weak spot.
        /// </summary>
        private static Renderer ImmuneBodyModel(ImmuneModel model, Transform parent, float radius, ImmuneMaterials mats)
        {
            GameObject go = CharacterModel(model.File, parent, mats.Faces, "Model");
            go.transform.localScale = Vector3.one * (radius * 2f / model.Fit);
            Renderer body = null;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
                if (r.name.EndsWith("_Body")) body = r;
            if (body == null) throw new System.InvalidOperationException($"{model.File} has no body");

            var parts = new List<Transform>();
            foreach (Transform t in go.transform) if (t != body.transform) parts.Add(t);
            foreach (Transform t in parts) t.SetParent(body.transform, true);
            body.name = "Body";
            body.sharedMaterial = GetMaterial(model.Material, model.Colour, 0.55f);
            foreach (Renderer r in body.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.EndsWith("_Wires"))
                {
                    // The Pacekeeper (25.5) wears the heart's wiring, and it lights with every beat too.
                    r.sharedMaterial = WireMaterial();
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                // The Grumbler's histamine, in grains (26.5).
                if (r.name.EndsWith("_Monocle")) r.sharedMaterial = GetMaterial("Character_Monocle", new Color(1f, 0.85f, 0.4f), 0.95f);
                if (r.name.EndsWith("_Sieve")) r.sharedMaterial = GetMaterial("Character_Sieve", new Color(0.95f, 0.88f, 0.7f), 0.9f);
                if (r.name.EndsWith("_Shears")) r.sharedMaterial = GetMaterial("Character_Shears", new Color(0.88f, 0.93f, 1f), 0.95f);
                if (r.name.EndsWith("_Vessels")) r.sharedMaterial = GetMaterial("Character_SifterVessels", new Color(0.85f, 0.2f, 0.24f), 0.9f);
                if (r.name.EndsWith("_Granules")) r.sharedMaterial = r.name.StartsWith("SI_")
                    ? GetMaterial("Character_SifterCatch", new Color(1f, 0.78f, 0.36f), 0.8f)
                    : r.name.StartsWith("IN_")
                    ? GetMaterial("Character_InspectorCells", new Color(0.78f, 0.16f, 0.16f), 0.7f)
                    : r.name.StartsWith("GD_")
                    ? GetMaterial("Character_GardenerGrains", new Color(0.98f, 0.62f, 0.45f), 0.7f)
                    : GetMaterial("Character_Granules", new Color(0.5f, 0.27f, 0.72f), 0.7f);
                if (!r.name.EndsWith("_Nucleus")) continue;
                r.name = "Nucleus";
                r.sharedMaterial = mats.Nucleus;
            }
            return body;
        }

        /// <summary>An immune character standing still in a staged scene, facing <paramref name="faceToward"/>.</summary>
        private static GameObject DisplayImmune(ImmuneModel model, string name, Transform parent, Vector3 pos, Vector3 faceToward,
            Quaternion turn, float radius, Palette pal)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            ImmuneBodyModel(model, go.transform, radius, pal.Immune);
            Place(go, pos, faceToward, turn, 1f);
            return go;
        }

        public const string StyleImmuneScene = "Assets/_Project/Scenes/StyleFrame_Immune.unity";

        /// <summary>
        /// Phase 19.4b: the immune characters in a big pocket of air sac, lit as the lungs: the macrophage, neutrophil
        /// and T cell in a row, the dust keeper looming behind, and the virus in front for scale. Not part of the game build.
        /// </summary>
        private static void BuildImmuneFrame()
        {
            Palette pal = LoadPalette();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupAtmosphere();
            BuildBodyRhythm();
            AddZoneLook(LungsLook);

            var root = new GameObject("Style Frame: Immune").transform;
            Material sacMat = GetMaterial("Greybox_AirSacs", Color.white, 0.6f);
            Material alveoli = GetMaterial("Tissue_Alveoli", Color.white, 0.65f);
            const float radius = 12f;
            JunctionChamber chamber = Junction("Pocket", root, Vector3.zero, radius, sacMat);
            float floor = -radius + 0.45f;

            Vector3 eye = new Vector3(0f, floor + 2.6f, 6.5f);
            Vector3 keeper = new Vector3(0.4f, floor + 3.1f, -5f);
            Vector3 macrophage = new Vector3(-3.7f, floor + 1.05f, 0.2f);
            Vector3 neutrophil = new Vector3(-0.6f, floor + 1.5f, 0.8f);
            Vector3 tCell = new Vector3(2.9f, floor + 1.35f, 0.3f);
            Vector3 virus = new Vector3(0.9f, floor + 0.62f, 2.6f);
            DisplayImmune(DustKeeperModel, "The Dust Keeper", root, keeper, eye, Quaternion.Euler(-4f, 6f, 0f), DustKeeperRadius, pal);
            DisplayImmune(MacrophageModel, "Macrophage", root, macrophage, eye, Quaternion.Euler(0f, 20f, 0f), 1.3f, pal);
            DisplayImmune(NeutrophilModel, "Neutrophil", root, neutrophil, eye, Quaternion.Euler(-6f, 8f, 4f), 0.7f, pal);
            DisplayImmune(TCellModel, "T Cell", root, tCell, eye, Quaternion.Euler(0f, -22f, 0f), 0.75f, pal);
            DisplayVirus(root, virus, eye, Quaternion.Euler(0f, -14f, 0f), 1f, pal, standing: true);

            var dressing = new GameObject("Dressing").transform;
            dressing.SetParent(root, false);
            DressChamber(chamber, dressing, alveoli, new List<Vector3> { keeper, macrophage, neutrophil, tCell, virus, eye },
                new System.Random(1944), 40, null);

            ShotMarker("Line-up", root, eye, new Vector3(0f, floor + 2.2f, -1.5f));
            ShotMarker("Macrophage", root, macrophage + new Vector3(1.4f, 0.6f, 3.6f), macrophage);
            ShotMarker("Neutrophil", root, neutrophil + new Vector3(0.4f, 0.3f, 2.4f), neutrophil);
            ShotMarker("T Cell", root, tCell + new Vector3(-0.9f, 0.3f, 2.5f), tCell);
            // From the open side, about level with its eyes.
            ShotMarker("Dust Keeper", root, keeper + new Vector3(6.5f, 0.8f, 7f), keeper + new Vector3(0f, 0.4f, 0f));

            EditorSceneManager.SaveScene(scene, StyleImmuneScene);
            Debug.Log("[Lysogenic] Style frame scene rebuilt: immune.");
        }
    }
}
