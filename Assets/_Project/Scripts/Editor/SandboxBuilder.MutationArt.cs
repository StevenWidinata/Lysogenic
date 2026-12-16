using System.Collections.Generic;
using Lysogenic.Infection;
using Lysogenic.Progression;
using Lysogenic.World;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lysogenic.EditorTools
{
    /// <summary>
    /// Phase 20.2: a staged scene to judge the mutation parts and the receptor locks. The three species stand in an air
    /// sac pocket wearing every part at once (seen from the front and from behind, where the game's camera sits), and
    /// three cells on the wall show the coral wedge, violet block and gold star locks. Not part of the game build.
    /// </summary>
    public static partial class SandboxBuilder
    {
        public const string StyleMutationsScene = "Assets/_Project/Scenes/StyleFrame_Mutations.unity";

        private static void BuildMutationsFrame()
        {
            Palette pal = LoadPalette();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupAtmosphere();
            BuildBodyRhythm();
            AddZoneLook(LungsLook);

            var root = new GameObject("Style Frame: Mutations").transform;
            Material sacMat = GetMaterial("Greybox_AirSacs", Color.white, 0.6f);
            Material alveoli = GetMaterial("Tissue_Alveoli", Color.white, 0.65f);
            const float radius = 7f;
            JunctionChamber chamber = Junction("Pocket", root, Vector3.zero, radius, sacMat);
            float floor = -radius + 0.45f;

            Vector3 eye = new Vector3(0f, floor + 1.1f, 4.4f);
            Vector3 virus = new Vector3(0f, floor + 0.62f, 0.2f);
            Vector3 shifter = new Vector3(-1.55f, floor + 0.62f, -0.2f);
            Vector3 rod = new Vector3(1.6f, floor + 0.45f, -0.2f);
            DisplayVirus(root, virus, eye, Quaternion.Euler(0f, -8f, 0f), 1f, pal, standing: true);
            DisplayShifter(root, shifter, eye, Quaternion.Euler(0f, 22f, 0f), 1f, pal);
            DisplayBacterium(root, rod, eye, Quaternion.Euler(0f, -38f, 0f), 1f, pal);
            // Every part at once (the virus's legless-copy tail stays off: its legs show Strong tail).
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (MutationLook.ModelPartId(t.name) != null) t.gameObject.SetActive(!t.name.EndsWith("_copy"));

            // The three locks on the pocket's right wall, the star one with its key showing, turned a little.
            (CellType lining, _, CellType goblet, _, CellType club) = LungCellTypes();
            var cells = new GameObject("Host Cells").transform;
            cells.SetParent(root, false);
            const float cellY = -2.6f;
            float wall = Mathf.Sqrt(radius * radius - cellY * cellY) - 0.6f;
            CellType[] types = { lining, goblet, club };
            var avoid = new List<Vector3> { virus, shifter, rod, eye };
            for (int i = 0; i < 3; i++)
            {
                float z = (i - 1) * 2.9f;
                Vector3 at = new Vector3(Mathf.Sqrt(wall * wall - z * z), cellY, z);
                HostCellObject($"{types[i].displayName} {i + 1}", cells, at, -new Vector3(at.x, 0f, at.z).normalized, types[i], pal.Cells, 0f, 0f);
                avoid.Add(at);
            }
            foreach (HostCell c in cells.GetComponentsInChildren<HostCell>(true))
            {
                Transform key = c.transform.Find("Receptor/Key");
                bool showKey = c.Type == club;
                key.gameObject.SetActive(showKey);
                if (showKey) key.localRotation = Quaternion.Euler(0f, 0f, 14f);
            }

            var dressing = new GameObject("Dressing").transform;
            dressing.SetParent(root, false);
            DressChamber(chamber, dressing, alveoli, avoid, new System.Random(2002), 22, null);

            ShotMarker("Line-up", root, eye, new Vector3(0f, floor + 0.55f, -0.1f));
            ShotMarker("Virus", root, virus + new Vector3(0.45f, 0.3f, 1.5f), virus + Vector3.up * 0.12f);
            ShotMarker("Backs", root, new Vector3(0.3f, floor + 1.35f, -3.6f), new Vector3(0f, floor + 0.6f, 0f));
            ShotMarker("Virus Back", root, virus + new Vector3(0.5f, 0.45f, -1.45f), virus + Vector3.up * 0.12f);
            ShotMarker("Locks", root, new Vector3(-0.6f, cellY + 0.4f, 0f), new Vector3(wall, cellY, 0f));

            EditorSceneManager.SaveScene(scene, StyleMutationsScene);
            Debug.Log("[Lysogenic] Style frame scene rebuilt: mutations.");
        }
    }
}
