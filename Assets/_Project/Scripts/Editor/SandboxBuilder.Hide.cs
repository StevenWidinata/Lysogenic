using Lysogenic.Game;
using Lysogenic.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lysogenic.EditorTools
{
    /// <summary>Phase 31.4: the searchers in the brain's rooms, their beams, and the old neuron in the hippocampus.</summary>
    public static partial class SandboxBuilder
    {
        private static readonly Vector3 OldNeuronDir = new Vector3(-0.75f, -0.6f, 0.25f).normalized;

        private static void BuildHide(Transform r, JunctionChamber postrema, JunctionChamber thalamus, JunctionChamber cortex, JunctionChamber hippocampus, Transform entrance)
        {
            var root = new GameObject("The Last Search");
            root.transform.SetParent(r, false);

            Material body = GetMaterial("Character_Pruner", PrunerCalm, 0.55f);
            Material beam = GetMaterial("Brain_SearchBeam", new Color(1f, 0.86f, 0.42f, 0.16f), 0f, "Universal Render Pipeline/Unlit");
            MakeTransparent(beam);
            Mesh cone = BeamMesh();
            HideRun.Room Searched(JunctionChamber chamber, int count)
            {
                var searchers = new Transform[count];
                for (int i = 0; i < count; i++)
                {
                    searchers[i] = new GameObject($"Searcher: {chamber.name} {i + 1}").transform;
                    searchers[i].SetParent(root.transform, false);
                    searchers[i].position = chamber.transform.position;
                    KitPiece("SK_Microglia", searchers[i], searchers[i].position, Quaternion.identity, Vector3.one * 1.4f, body, BrainKitDir);
                    var light = new GameObject("Beam");
                    light.transform.SetParent(searchers[i], false);
                    light.AddComponent<MeshFilter>().sharedMesh = cone;
                    var view = light.AddComponent<MeshRenderer>();
                    view.sharedMaterial = beam;
                    view.shadowCastingMode = ShadowCastingMode.Off;
                    view.receiveShadows = false;
                }
                return new HideRun.Room { chamber = chamber, searchers = searchers };
            }
            HideRun.Room[] rooms = { Searched(thalamus, 2), Searched(cortex, 3), Searched(hippocampus, 2) };

            // Bigger and paler than the others, with a slow glow.
            Material old = GetMaterial("Brain_OldNeuron", new Color(0.72f, 0.66f, 0.95f), 0.6f);
            old.EnableKeyword("_EMISSION");
            old.SetColor("_EmissionColor", new Color(0.5f, 0.42f, 0.9f) * 0.5f);
            GameObject bed = Primitive(PrimitiveType.Sphere, "The Old Neuron", root.transform, Hippocampus + OldNeuronDir * (HippocampusRadius - 0.5f), new Vector3(3f, 2.2f, 3f), old);
            bed.transform.rotation = Quaternion.FromToRotation(Vector3.up, -OldNeuronDir);

            root.AddComponent<HideRun>().Configure(postrema, entrance, rooms, bed.transform);
        }

        /// <summary>A searcher's beam as an open cone from its eye along forward, seen from both sides.</summary>
        private static Mesh BeamMesh()
        {
            string path = $"{GreyboxDir}/SearchBeam.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool made = mesh == null;
            if (made) mesh = new Mesh { name = "SearchBeam" };
            mesh.Clear();
            const int around = 28;
            float wide = Mathf.Tan(HideMath.HalfAngle * Mathf.Deg2Rad) * HideMath.Sight;
            var points = new Vector3[around + 1];
            var faces = new int[around * 6];
            for (int i = 0; i < around; i++)
            {
                float a = i * Mathf.PI * 2f / around;
                points[i + 1] = new Vector3(Mathf.Cos(a) * wide, Mathf.Sin(a) * wide, HideMath.Sight);
                int next = (i + 1) % around + 1, f = i * 6;
                (faces[f], faces[f + 1], faces[f + 2]) = (0, i + 1, next);
                (faces[f + 3], faces[f + 4], faces[f + 5]) = (0, next, i + 1);
            }
            mesh.vertices = points;
            mesh.triangles = faces;
            mesh.RecalculateBounds();
            if (made) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }
    }
}
