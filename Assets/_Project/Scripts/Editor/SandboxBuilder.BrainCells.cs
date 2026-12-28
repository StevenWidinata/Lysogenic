using Lysogenic.Infection;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lysogenic.EditorTools
{
    /// <summary>Phase 30.2: the brain's neurons, each with the row of beads that shows its firing pattern, and the guards in the cortex.</summary>
    public static partial class SandboxBuilder
    {
        private const float NeuronSunk = 0.6f;

        private static void FillBrain(Transform r, Palette pal)
        {
            EnsureFolder(DataDir, "Cells");
            CellType relay = CellTypeAsset("RelayNeuron", "Relay neuron", ReceptorShape.Wedge, 6f, 0.7f, 2f, 16f, 1.8f, 26f,
                "relay-neuron", "Relay neuron",
                "A nerve cell in the thalamus that passes messages on to the cortex.",
                "Almost everything you see, hear and feel goes through cells like this. When you're drowsy they fire in quick bursts, and when you're awake in a steadier stream.",
                "Its receptor fits your Wedge spike. Then copy how it fires: two quick gaps and a long one. The beads show the pattern.");
            CellType inter = CellTypeAsset("Interneuron", "Interneuron", ReceptorShape.Star, 7f, 0.7f, 2f, 15f, 1.8f, 26f,
                "interneuron", "Interneuron",
                "A small nerve cell that only talks to its neighbours, and mostly tells them to be quiet.",
                "Without interneurons, signals would spread out of control. Some of them can fire hundreds of times a second.",
                "Its receptor is a Star. Then copy how it fires: a long gap, then three quick ones. The beads show the pattern.");
            CellType pyramidal = CellTypeAsset("PyramidalNeuron", "Pyramidal neuron", ReceptorShape.Block, 6f, 0.7f, 2f, 16f, 1.8f, 26f,
                "pyramidal-neuron", "Pyramidal neuron",
                "A big nerve cell shaped like a pyramid, the main kind in the cortex and the hippocampus.",
                "Its long branches collect messages from thousands of other cells. Thinking, moving on purpose and remembering all need them.",
                "Its receptor is a Block. Then copy how it fires: long, quick, long. The beads show the pattern.");
            relay.firing = "ssl";
            inter.firing = "lsss";
            pyramidal.firing = "lsl";

            var hosts = new GameObject("Host Cells").transform;
            hosts.SetParent(r, false);
            Material bead = GetMaterial("Kidney_Light", Color.white, 0.6f);
            void Cell(string name, CellType t, Vector3 centre, float radius, float x, float y, float z)
            {
                Vector3 dir = new Vector3(x, y, z).normalized;
                HostCellObject(name, hosts, centre + dir * (radius - NeuronSunk), -dir, t, pal.Cells, 0f, 0f);
                var cell = hosts.Find(name).GetComponent<HostCell>();
                // Beside the receptor, not on it: the receptor turns, and a pattern has to be read left to right.
                var sign = new GameObject("How It Fires");
                sign.transform.SetParent(cell.transform, false);
                sign.transform.position = cell.Receptor.position + cell.transform.up * 1.35f + cell.transform.forward * 0.25f;
                // Seen from in front, its left is your left.
                sign.transform.rotation = Quaternion.LookRotation(-cell.transform.forward, cell.transform.up);
                var beads = new Renderer[t.firing.Length + 1];
                for (int i = 0; i < beads.Length; i++)
                {
                    GameObject b = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    Object.DestroyImmediate(b.GetComponent<Collider>());
                    b.name = $"Spike {i + 1}";
                    b.transform.SetParent(sign.transform, false);
                    beads[i] = b.GetComponent<MeshRenderer>();
                    beads[i].sharedMaterial = bead;
                    beads[i].shadowCastingMode = ShadowCastingMode.Off;
                }
                sign.AddComponent<FiringSign>().Configure(cell, beads);
            }
            Cell("Interneuron 1", inter, AreaPostrema, PostremaRadius, -0.16f, -0.84f, 0.51f);
            Cell("Interneuron 2", inter, AreaPostrema, PostremaRadius, 0.4f, 0.87f, -0.3f);
            Cell("Interneuron 3", inter, AreaPostrema, PostremaRadius, -0.6f, -0.71f, -0.38f);
            Cell("Relay Neuron 1", relay, Thalamus, ThalamusRadius, 0.11f, 0.01f, 0.99f);
            Cell("Relay Neuron 2", relay, Thalamus, ThalamusRadius, 0.39f, 0.74f, -0.55f);
            Cell("Relay Neuron 3", relay, Thalamus, ThalamusRadius, 0.25f, -0.97f, 0.02f);
            Cell("Relay Neuron 4", relay, Thalamus, ThalamusRadius, -0.84f, 0.18f, -0.52f);
            Cell("Pyramidal Neuron 1", pyramidal, Cortex, CortexRadius, 0.04f, 0.39f, -0.92f);
            Cell("Pyramidal Neuron 2", pyramidal, Cortex, CortexRadius, 0.55f, 0.84f, 0.03f);
            Cell("Pyramidal Neuron 3", pyramidal, Cortex, CortexRadius, 0.21f, -0.73f, 0.65f);
            Cell("Interneuron 4", inter, Cortex, CortexRadius, -0.71f, -0.51f, 0.49f);
            Cell("Pyramidal Neuron 4", pyramidal, Hippocampus, HippocampusRadius, -0.95f, 0.28f, 0.16f);
            Cell("Pyramidal Neuron 5", pyramidal, Hippocampus, HippocampusRadius, 0.72f, 0.22f, -0.66f);
            Cell("Pyramidal Neuron 6", pyramidal, Hippocampus, HippocampusRadius, 0.29f, -0.92f, -0.24f);
            Cell("Interneuron 5", inter, Hippocampus, HippocampusRadius, -0.19f, 0.35f, 0.92f);

            // In the Pruner's room.
            Cell("Pyramidal Neuron 7", pyramidal, PruneCentre, PruneRadius, 0.9f, 0.3f, 0.1f);
            Cell("Pyramidal Neuron 8", pyramidal, PruneCentre, PruneRadius, -0.6f, -0.5f, 0.6f);
            Cell("Relay Neuron 5", relay, PruneCentre, PruneRadius, 0.3f, -0.2f, -0.9f);
            Cell("Relay Neuron 6", relay, PruneCentre, PruneRadius, -0.9f, 0.1f, -0.4f);
            Cell("Interneuron 6", inter, PruneCentre, PruneRadius, 0.3f, 0.6f, 0.75f);

            Vector3 post = Cortex;
            BuildImmuneCells(r, pal.Immune, new ImmuneLayout
            {
                Macrophage = post + new Vector3(0f, 5f, -3f),
                MacrophageWander = 5.5f,
                HighPatrol = Ring(post + Vector3.up * 6f, 7f, 5),
                LowPatrol = Ring(post + Vector3.down * 5f, 7.5f, 5),
                ExtraPatrol = Ring(post, 9f, 4, Vector3.right),
                Entrance = post + Vector3.up * 11f,
                CloudCentre = post,
                CloudSize = Vector3.one * 18f,
            });
        }
    }
}
