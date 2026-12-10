using Lysogenic.Body;
using Lysogenic.Immune;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.EditorTools
{
    /// <summary>
    /// Phase 17.1: the dust keeper's air sac, the lungs boss's arena (decided 2026-12-10, GDD 6.12). Its own round air
    /// sac, bigger than the right air sacs, through a narrow neck off their far side. Lobes of wall swell into it on
    /// every exhale, so there's less room to dodge between breaths in. Six cells line its walls, and the walls take
    /// colonies.
    /// </summary>
    public static partial class SandboxBuilder
    {
        /// <summary>From the right air sacs' centre to the neck, on the far side of their membrane.</summary>
        private static readonly Vector3 ArenaNeckDir = new Vector3(0.95f, -0.3f, 0.1f).normalized;
        private const float ArenaRadius = 18f, ArenaNeckRadius = 3.6f, ArenaNeckLength = 8f;
        private static Vector3 ArenaCentre => RightSacs + ArenaNeckDir * (RightSacsRadius + ArenaNeckLength + ArenaRadius);

        /// <summary>Where the arena's six cells sit, from its centre: top, bottom, the far end, both sides and one high.</summary>
        private static readonly Vector3[] ArenaCellDirs =
        {
            new(0.1f, 0.95f, 0.25f), new(0.15f, -0.95f, -0.2f), new(1f, 0.05f, 0.1f),
            new(0.05f, 0.15f, 1f), new(0.1f, -0.15f, -1f), new(0.55f, 0.55f, -0.6f),
        };

        /// <summary>Lobes of wall between the cells (and clear of the neck) that swell in on the exhale.</summary>
        private static readonly Vector3[] ArenaLobeDirs =
        {
            new(0.6f, 0.55f, 0.55f), new(0.6f, -0.6f, 0.5f), new(0.6f, -0.55f, -0.55f),
            new(-0.45f, 0.65f, 0.6f), new(-0.45f, -0.65f, 0.6f), new(-0.45f, -0.65f, -0.6f), new(-0.45f, 0.65f, -0.6f),
        };

        /// <summary>A lobe's size breathing in (lungs full: the arena at its biggest) and breathing out.</summary>
        public const float ArenaLobeIn = 4f, ArenaLobeOut = 11f;

        /// <summary>The dust keeper's size (17.2): about four times a macrophage, 8 m across, too big for the neck.</summary>
        private const float DustKeeperRadius = 4f;

        /// <summary>The neck from the right air sacs, and the arena at its end.</summary>
        private static JunctionChamber BuildArena(Transform parent, Material sacMat)
        {
            Vessel("Dust Keeper's Neck", parent,
                new[] { Mouth(RightSacs, RightSacsRadius, ArenaNeckDir, ArenaNeckRadius), Mouth(ArenaCentre, ArenaRadius, -ArenaNeckDir, ArenaNeckRadius) },
                new[] { ArenaNeckRadius, ArenaNeckRadius }, sacMat, 0f, 0f, pulse: false);
            JunctionChamber arena = Junction("Dust Keeper's Sac", parent, ArenaCentre, ArenaRadius, sacMat,
                Port(-ArenaNeckDir, ArenaNeckRadius, JunctionChamber.PortFlow.None));
            var lobes = new GameObject("Lobes").transform;
            lobes.SetParent(arena.transform, false);
            for (int i = 0; i < ArenaLobeDirs.Length; i++)
            {
                Vector3 dir = ArenaLobeDirs[i].normalized;
                GameObject lobe = Mover($"Lobe {i + 1}", lobes, dir * (ArenaRadius - 1f), Vector3.one * ArenaLobeIn, sacMat, PrimitiveType.Sphere);
                var swell = lobe.AddComponent<RhythmSwell>();
                // Inverted: biggest when the lungs are emptiest, a little out of step with each other.
                swell.SetRhythm(RhythmChannel.BreathFullness, i * 0.03f, inverted: true);
                swell.Configure(Vector3.one * ArenaLobeIn, Vector3.one * ArenaLobeOut);
            }
            BuildArenaHazards(arena.transform);
            return arena;
        }

        /// <summary>
        /// Where the mucus blobs grow on its wall in the later stages (17.3), clear of its cells, lobes and neck. The
        /// first two show in stage 2 (top, far side), all four in stage 3.
        /// </summary>
        private static readonly Vector3[] ArenaMucusDirs =
        {
            new(0.2f, 0.93f, -0.32f), new(0.88f, 0.12f, -0.45f), new(-0.43f, 0f, -0.9f), new(-0.83f, -0.56f, 0.01f),
        };

        /// <summary>
        /// Phase 17.3: the slam's shock ring (drawn as a band on the wall) and the mucus blobs, built inactive; the dust
        /// keeper shows them as its stages need them (<see cref="WireDustKeeper"/>).
        /// </summary>
        private static void BuildArenaHazards(Transform arena)
        {
            Material ringMat = GetMaterial("Greybox_ShockRing", new Color(1f, 0.82f, 0.3f, 0.6f), 0f, "Universal Render Pipeline/Unlit");
            MakeTransparent(ringMat);
            var ringGo = new GameObject("Shock Ring");
            ringGo.transform.SetParent(arena, false);
            ringGo.AddComponent<MeshFilter>();
            var mr = ringGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = ringMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            ringGo.AddComponent<ShockRing>().Configure(ArenaCentre, ArenaRadius);

            Material mucus = GetMaterial("Greybox_Mucus", new Color(0.8f, 0.84f, 0.46f, 0.72f), 0.9f);
            MakeTransparent(mucus);
            var group = new GameObject("Arena Mucus").transform;
            group.SetParent(arena, false);
            for (int i = 0; i < ArenaMucusDirs.Length; i++)
            {
                Vector3 dir = ArenaMucusDirs[i].normalized;
                var go = new GameObject($"Mucus {i + 1}");
                go.transform.SetParent(group, false);
                go.AddComponent<Rigidbody>().isKinematic = true;
                var trigger = go.AddComponent<SphereCollider>();
                trigger.isTrigger = true;
                trigger.radius = 1.8f;
                // Flattened against the wall: local up faces into the arena.
                var blob = Primitive(PrimitiveType.Sphere, "Blob", go.transform, Vector3.zero, new Vector3(4f, 2.2f, 4.6f), mucus);
                Object.DestroyImmediate(blob.GetComponent<Collider>());
                blob.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                go.AddComponent<MucusPatch>().ConfigureFixed(ArenaCentre + dir * (ArenaRadius - 0.9f), -dir, blob.transform);
                go.SetActive(false);
            }
        }

        /// <summary>Hand the dust keeper its arena's ring and mucus (it's built with the immune cells, after the arena).</summary>
        private static void WireDustKeeper(Transform room, JunctionChamber arena)
        {
            DustKeeper keeper = room.GetComponentInChildren<DustKeeper>(true);
            if (keeper == null) return;
            keeper.ConfigureArena(arena.GetComponentInChildren<ShockRing>(true), arena.GetComponentsInChildren<MucusPatch>(true));
        }
    }
}
