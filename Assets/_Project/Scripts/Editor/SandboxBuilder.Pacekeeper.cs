using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.EditorTools
{
    /// <summary>
    /// Phase 25.3: the Pacekeeper's room, the heart boss's arena. A round room off the floor of the left ventricle,
    /// where the heart's wiring fans out, through a neck too narrow for it. Six cells line its walls (so there's a way
    /// to weaken it unseen), and the walls are clear between them: gripping one is how you get through its wave.
    /// </summary>
    public static partial class SandboxBuilder
    {
        /// <summary>From the left ventricle's centre to the neck: down, clear of its cells, food pocket and valves.</summary>
        private static readonly Vector3 PaceNeckDir = new Vector3(0.05f, -0.75f, 0.66f).normalized;
        private const float PaceRadius = 18f, PaceNeckRadius = 3.4f, PaceNeckLength = 8f, PacekeeperRadius = 3.8f;
        private static Vector3 PaceCentre => LeftVentricle + PaceNeckDir * (LeftVentricleRadius + PaceNeckLength + PaceRadius);
        private static readonly Color PacekeeperCalm = new(0.93f, 0.66f, 0.5f);
        private static readonly ImmuneModel PacekeeperModel = new("CH_DustKeeper", 1.4f, "Character_Pacekeeper", PacekeeperCalm);

        /// <summary>The neck from the left ventricle, the room at its end, and the wave that crosses it.</summary>
        private static JunctionChamber BuildPaceArena(Transform parent, Material wall)
        {
            Vessel("Pacekeeper's Neck", parent,
                new[] { Mouth(LeftVentricle, LeftVentricleRadius, PaceNeckDir, PaceNeckRadius), Mouth(PaceCentre, PaceRadius, -PaceNeckDir, PaceNeckRadius) },
                new[] { PaceNeckRadius, PaceNeckRadius }, wall, 0f, 0f, pulse: false);
            JunctionChamber arena = Junction("Pacekeeper's Room", parent, PaceCentre, PaceRadius, wall,
                Port(-PaceNeckDir, PaceNeckRadius, JunctionChamber.PortFlow.None));

            Material waveMat = GetMaterial("Greybox_PressureWave", new Color(1f, 0.86f, 0.5f, 0.42f), 0f, "Universal Render Pipeline/Unlit");
            MakeTransparent(waveMat);
            // Seen from outside as it comes and from inside once it has passed.
            waveMat.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
            GameObject shell = Primitive(PrimitiveType.Sphere, "Pressure Wave", arena.transform, Vector3.zero, Vector3.one, waveMat);
            Object.DestroyImmediate(shell.GetComponent<Collider>());
            Renderer view = shell.GetComponent<Renderer>();
            view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            view.receiveShadows = false;
            shell.AddComponent<PressureWave>().Configure(PaceCentre, PaceRadius);
            return arena;
        }

        /// <summary>The boss itself, with the heart's other immune cells.</summary>
        private static void BuildPacekeeper(Transform room, JunctionChamber arena, ImmuneMaterials mats)
        {
            Pacekeeper boss = ImmuneCellObject<Pacekeeper>("The Pacekeeper", room.Find("Immune Cells"), PaceCentre, -PaceNeckDir, PacekeeperRadius,
                PacekeeperCalm, mats, PacekeeperModel);
            boss.Configure("The Pacekeeper", MacrophageEntry(), PacekeeperRadius, PaceCentre, PaceRadius);
            boss.ConfigureArena(arena.GetComponentInChildren<PressureWave>(true));
        }

        /// <summary>Where the six cells sit, from the room's centre, clear of the neck and each other.</summary>
        private static void PaceCells(System.Action<string, CellType, Vector3, float, Vector3> cell, CellType muscle, CellType lining, CellType fibroblast, CellType purkinje)
        {
            Vector3 n = -PaceNeckDir;
            Vector3 u = Vector3.Cross(n, Vector3.up).normalized, v = Vector3.Cross(n, u);
            Vector3 Around(float fromNeck, float turn) => Quaternion.AngleAxis(turn, n) * (n * Mathf.Cos(fromNeck * Mathf.Deg2Rad) + v * Mathf.Sin(fromNeck * Mathf.Deg2Rad));
            cell("Purkinje Cell 3", purkinje, PaceCentre, PaceRadius, Around(180f, 0f));
            cell("Heart Muscle Cell 9", muscle, PaceCentre, PaceRadius, Around(80f, 0f));
            cell("Heart Lining Cell 6", lining, PaceCentre, PaceRadius, Around(95f, 72f));
            cell("Heart Muscle Cell 10", muscle, PaceCentre, PaceRadius, Around(80f, 144f));
            cell("Fibroblast 4", fibroblast, PaceCentre, PaceRadius, Around(95f, 216f));
            cell("Heart Lining Cell 7", lining, PaceCentre, PaceRadius, Around(80f, 288f));
        }
    }
}
