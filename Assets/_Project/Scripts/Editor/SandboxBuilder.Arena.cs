using Lysogenic.Body;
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
            return arena;
        }
    }
}
