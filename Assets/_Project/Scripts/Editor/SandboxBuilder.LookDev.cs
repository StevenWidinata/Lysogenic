using Lysogenic.Dev;
using Lysogenic.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lysogenic.EditorTools
{
    /// <summary>
    /// The look-dev room (Phase 19.2): the Blender reference shot (docs/art/lookdev-reference-airway.png) rebuilt
    /// in-engine with the models exported from Blender, plus grey-box shapes for the materials that stay primitive
    /// for now. Both zone looks are in the scene; press 1 or 2 in play mode to switch. Not part of the game build.
    /// </summary>
    public static partial class SandboxBuilder
    {
        public const string LookDevScenePath = "Assets/_Project/Scenes/LookDev.unity";
        private const string LookDevModels = "Assets/_Project/Art/LookDev";

        [MenuItem("Lysogenic/Rebuild Look-dev Room")]
        public static void BuildLookDev()
        {
            Palette pal = LoadPalette();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupAtmosphere();
            BuildBodyRhythm();

            ZoneLook blood = AddZoneLook(BloodstreamLook);
            ZoneLook lungs = AddZoneLook(LungsLook);
            blood.gameObject.SetActive(false);

            Material airway = GetMaterial("Greybox_Airway", Color.white, 0.55f);
            Material junction = GetMaterial("Greybox_Junction", Color.white, 0.55f);
            Material bacterium = GetMaterial("Greybox_Bacterium", ZoneLook.Hex(0x3D999E), 0.6f);
            Material mucus = GetMaterial("Greybox_Mucus", new Color(0.8f, 0.84f, 0.46f, 0.72f), 0.9f);
            MakeTransparent(mucus);

            var root = new GameObject("Look-dev Room").transform;
            // The airway from the reference shot: 16 m along -Z, 2.6 m round, cartilage folds and lumps.
            Model("LD_RefTube", root, Vector3.zero, Quaternion.identity, airway);
            // A chunk of wall in a side niche, to see the tissue glow on a convex surface too.
            Model("LD_TissueWall", root, new Vector3(0f, 2.2f, -11f), Quaternion.Euler(180f, 0f, 0f), junction);
            DisplayVirus(root, new Vector3(-0.5f, -0.15f, -1.4f), new Vector3(0.3f, 0.3f, 0.9f), Quaternion.Euler(-6f, -30f, 6f), 1f, pal);
            Model("LD_CellBlob", root, new Vector3(1.15f, -2.05f, -3.3f), Quaternion.Euler(-4f, 20f, 6f), pal.Cells.Body);

            // Grey-box shapes for materials that have no model yet.
            Shape(PrimitiveType.Sphere, "Immune Body", root, new Vector3(-1.2f, -1.4f, -6.4f), Vector3.one * 1.5f, pal.Immune.Body);
            Shape(PrimitiveType.Sphere, "Immune Nucleus", root, new Vector3(-1.05f, -1.3f, -5.95f), Vector3.one * 0.55f, pal.Immune.Nucleus);
            Shape(PrimitiveType.Capsule, "Bacterium", root, new Vector3(1.0f, -1.2f, -7.4f), new Vector3(0.5f, 0.6f, 0.5f), bacterium)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 70f);
            Shape(PrimitiveType.Sphere, "Mucus", root, new Vector3(-0.4f, -2.35f, -8.6f), new Vector3(1.4f, 0.55f, 1.4f), mucus);
            Shape(PrimitiveType.Sphere, "Infected Cell", root, new Vector3(1.3f, -2.1f, -9.8f), new Vector3(1.3f, 0.9f, 1.3f), pal.Cells.Infected);

            // The camera from the reference shot, post-processing on, drifting slightly.
            var rig = new GameObject("Camera Rig").transform;
            rig.SetPositionAndRotation(new Vector3(0.3f, 0.3f, 0.9f), Quaternion.LookRotation(new Vector3(0.05f, -0.6f, -6f) - new Vector3(0.3f, 0.3f, 0.9f)));
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.SetParent(rig, false);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 200f;
            cam.fieldOfView = 60f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = LungsLook.Fog;
            EnablePostProcessing(cam);

            root.gameObject.AddComponent<LookDevRoom>().Configure(new[] { lungs.gameObject, blood.gameObject }, rig);
            EditorSceneManager.SaveScene(scene, LookDevScenePath);
            Debug.Log("[Lysogenic] Look-dev room rebuilt.");
        }

        private static GameObject Model(string file, Transform parent, Vector3 pos, Quaternion rot, Material mat)
        {
            string path = $"{LookDevModels}/{file}.fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            if (importer != null && importer.materialImportMode != ModelImporterMaterialImportMode.None)
            {
                // Materials come from the builder, never from the model file.
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.SaveAndReimport();
            }
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            go.transform.SetLocalPositionAndRotation(pos, rot);
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
            return go;
        }

        private static GameObject Shape(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = Primitive(type, name, parent, pos, scale, mat);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }
    }
}
