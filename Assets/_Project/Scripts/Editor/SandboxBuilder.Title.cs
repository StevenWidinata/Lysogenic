using System.Collections.Generic;
using Lysogenic.Game;
using Lysogenic.World;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lysogenic.EditorTools
{
    /// <summary>
    /// The title screen's backdrop (Phase 22.3): a stretch of trachea like the airway style frame, alive, loaded behind
    /// the title on top of the Game scene (whose key light, body rhythm and camera it uses) and unloaded when play
    /// starts. The camera drifts slowly between two views; the virus bobs on the right, clear of the title and buttons.
    /// </summary>
    public static partial class SandboxBuilder
    {
        public const string TitleScenePath = ProjectSetup.TitleScene;

        /// <summary>Just the title's backdrop, then the browser build (for working on the title alone).</summary>
        public static void BuildTitleAndExport()
        {
            BuildTitleScene();
            ProjectSetup.BuildWebGL();
        }

        [UnityEditor.MenuItem("Lysogenic/Rebuild Title Backdrop")]
        private static void BuildTitleScene()
        {
            Palette pal = LoadPalette();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AddZoneLook(LungsLook);

            var root = new GameObject("Title Backdrop").transform;
            Material airway = GetMaterial("Greybox_Airway", Color.white, 0.55f);
            Material cartilage = GetMaterial("Tissue_Cartilage", Color.white, 0.7f);
            Material mucus = GetMaterial("Greybox_Mucus", new Color(0.8f, 0.84f, 0.46f, 0.72f), 0.9f);
            MakeTransparent(mucus);

            // The airway frame's bend: down and away into the fog.
            Vector3[] points = { new(0f, 0f, 8f), new(0f, 0f, -12f), new(2.5f, -3f, -26f), new(7f, -9f, -38f), new(10f, -16f, -48f) };
            ProceduralTube tube = StagedTube("Trachea", root, points, TracheaRadius, airway);

            var avoid = new List<Vector3>();
            Vector3 down = Vector3.down, right = Vector3.right;
            Vector3 camA = tube.Path.Evaluate(2.5f).Position + Vector3.up * 1.3f - right * 0.5f;
            Vector3 lookA = tube.Path.Evaluate(17f).Position + Vector3.down * 1.6f;
            Vector3 camB = tube.Path.Evaluate(5.5f).Position + Vector3.up * 0.6f + right * 0.7f;
            Vector3 lookB = tube.Path.Evaluate(20f).Position + Vector3.down * 1.2f - right * 0.6f;

            // The virus to the right of the middle column, where the title and buttons don't cover it.
            Vector3 virus = TubeInside(tube, 9.5f, down * 0.2f + right * 0.9f, 1.7f);
            Vector3 cellA = TubeWallToward(tube, 15f, down + right * 0.7f, 0.35f);
            Vector3 cellB = TubeWallToward(tube, 19.5f, down - right * 0.4f, 0.35f);
            Vector3 cellC = TubeWallToward(tube, 13f, down - right * 0.9f, 0.35f);
            Vector3 infected = TubeWallToward(tube, 24f, down + right * 0.15f, 0.35f);
            avoid.AddRange(new[] { virus, cellA, cellB, cellC, infected });

            GameObject hero = DisplayVirus(root, virus, camA, Quaternion.Euler(-10f, 28f, -6f), 1.6f, pal);
            WallCell("Host Cell", root, tube, 15f, cellA, pal.Cells.Body, 1.7f, 20f);
            WallCell("Host Cell (2)", root, tube, 19.5f, cellB, pal.Cells.Body, 1.5f, -35f);
            WallCell("Host Cell (3)", root, tube, 13f, cellC, pal.Cells.Body, 1.4f, 70f);
            WallCell("Infected Cell", root, tube, 24f, infected, pal.Cells.Infected, 1.6f, 60f);

            var hazards = new GameObject("Hazards").transform;
            hazards.SetParent(root, false);
            // No cilia here: their flat strips read as grey slabs across the tube from the title's camera.
            Mucus("Mucus", hazards, tube, 27.5f, TubeAngle(tube, 27.5f, down - right * 0.75f), mucus);
            avoid.Add(TubeWallToward(tube, 27.5f, down - right * 0.75f, 0f));

            var dressing = new GameObject("Dressing").transform;
            dressing.SetParent(root, false);
            DressAirway(tube, dressing, cartilage, airway, avoid, new System.Random(2212), 2.6f, 1f, 3f);

            // Nothing here is played: no shadows to pay for. (The mucus creeps, as in the lungs.)
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var backdrop = root.gameObject.AddComponent<TitleBackdrop>();
            backdrop.Configure(camA, lookA, camB, lookB, hero.transform);

            EditorSceneManager.SaveScene(scene, TitleScenePath);
            Debug.Log("[Lysogenic] Title backdrop rebuilt.");
        }
    }
}
