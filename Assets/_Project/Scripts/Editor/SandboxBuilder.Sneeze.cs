using Lysogenic.Game;
using Lysogenic.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lysogenic.EditorTools
{
    /// <summary>Phase 31.3: the sneeze's ticklish spots and the mucus in its way.</summary>
    public static partial class SandboxBuilder
    {
        private static void BuildSneeze(Transform r, ProceduralTube trachea, ProceduralTube right, ProceduralTube left, GameObject cap, CoughBlast blast)
        {
            var root = new GameObject("The Sneeze");
            root.transform.SetParent(r, false);

            // One in each bronchus, clear of the cells, cilia and jackpot there, and the last at the bottom of the carina,
            // where the breath in would take you anyway.
            Material itch = GetMaterial("Lungs_Itch", new Color(1f, 0.62f, 0.5f), 0.6f);
            itch.EnableKeyword("_EMISSION");
            itch.SetColor("_EmissionColor", new Color(1f, 0.45f, 0.3f) * 0.6f);
            var spots = new Transform[SneezeMath.Spots];
            void Spot(int i, Vector3 at, Vector3 inward)
            {
                spots[i] = new GameObject($"Ticklish Spot {i + 1}").transform;
                spots[i].SetParent(root.transform, false);
                spots[i].SetPositionAndRotation(at, Quaternion.FromToRotation(Vector3.up, inward));
                // A tuft of nerve endings.
                for (int k = 0; k < 7; k++)
                {
                    Quaternion lean = k == 0 ? Quaternion.identity : Quaternion.Euler(0f, k * 60f, 0f) * Quaternion.Euler(28f, 0f, 0f);
                    GameObject hair = Primitive(PrimitiveType.Capsule, $"Nerve Ending {k + 1}", spots[i], Vector3.zero, new Vector3(0.22f, 0.7f, 0.22f), itch);
                    Object.DestroyImmediate(hair.GetComponent<Collider>());
                    hair.transform.localRotation = lean;
                    hair.transform.localPosition = lean * Vector3.up * 0.5f;
                }
            }
            Spot(0, TubeWall(right, right.Path.Length * 0.25f, 120f), -TubeDir(right, right.Path.Length * 0.25f, 120f));
            Spot(1, TubeWall(left, left.Path.Length * 0.25f, 60f), -TubeDir(left, left.Path.Length * 0.25f, 60f));
            Spot(2, Carina + Vector3.down * (CarinaRadius - 0.6f), Vector3.up);

            Material mucus = GetMaterial("Greybox_Mucus", new Color(0.8f, 0.84f, 0.46f, 0.72f), 0.9f);
            var gobs = new Transform[SneezeMath.Rows * SneezeMath.PerRow];
            for (int i = 0; i < gobs.Length; i++)
            {
                GameObject gob = Primitive(PrimitiveType.Sphere, $"Gob {i + 1}", root.transform, Carina, new Vector3(2f, 2.5f, 2f), mucus);
                Object.DestroyImmediate(gob.GetComponent<Collider>());
                gob.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                gobs[i] = gob.transform;
            }

            // It opens for the sneeze, so it can't be part of the static batch.
            cap.isStatic = false;
            root.AddComponent<SneezeRun>().Configure(trachea, r.Find("Carina").GetComponent<JunctionChamber>(), cap, blast, spots, gobs);
        }
    }
}
