using System.Collections.Generic;
using Lysogenic.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Lysogenic.EditorTools
{
    /// <summary>
    /// Phase 19.2, the look: every lit grey-box material uses the Lysogenic/Toon shader, styled by what it is
    /// (zone tissue, soft bodies that wobble, characters with plum outlines), and every zone gets its palette
    /// (a ZoneLook) and its own post-processing (bloom, gentle grading, a plum vignette, soft far depth of field).
    /// Colours are the locked palettes from GDD 8.
    /// </summary>
    public static partial class SandboxBuilder
    {
        private const string ToonShader = "Lysogenic/Toon";
        private const string OutlinePass = "SRPDefaultUnlit";
        private const string LookProfileDir = "Assets/_Project/Settings/Rendering";

        private static readonly Color Ink = ZoneLook.Hex(0x24122E);
        private static readonly Color Mint = ZoneLook.Hex(0x3FE0B5);

        /// <summary>One zone's colours and light, from the GDD 8 palettes.</summary>
        private sealed class LookPalette
        {
            public string Name;
            public Color TissueLit, TissueShadow, Backlight, GlowThrough, Fluid, Fog;
            public float FogDensity;
            public Color Sky, Equator, Ground, Key;
            public float KeyIntensity;
            public Vector3 KeyAngles;
            public float Glow;
            public ZoneLook.Pulse Pulse;
            public float PulseDepth;
            public float Bloom;
            public float Saturation;
            public float Vignette;
        }

        // The lungs lean cool: pale pink tissue, peach light behind it, cold air blue fading to night blue.
        private static readonly LookPalette LungsLook = new()
        {
            Name = "Lungs",
            TissueLit = ZoneLook.Hex(0xF7C4C9), TissueShadow = ZoneLook.Hex(0xB86A82), Backlight = ZoneLook.Hex(0xFFE0CC), GlowThrough = ZoneLook.Hex(0xFF8A7A),
            Fluid = ZoneLook.Hex(0xA8DBFF), Fog = ZoneLook.Hex(0x5C87D6), FogDensity = 0.042f,
            Sky = ZoneLook.Hex(0xA8CCF0), Equator = ZoneLook.Hex(0xC98C9E), Ground = ZoneLook.Hex(0x6A3550),
            Key = ZoneLook.Hex(0xFFF1E6), KeyIntensity = 0.95f, KeyAngles = new Vector3(50f, -30f, 0f),
            Glow = 1f, Pulse = ZoneLook.Pulse.Breath, PulseDepth = 0.3f, Bloom = 0.55f, Saturation = 18f, Vignette = 0.26f,
        };

        // The bloodstream leans warm: vessel red, amber light behind the walls, warm plasma fading to near black.
        private static readonly LookPalette BloodstreamLook = new()
        {
            Name = "Bloodstream",
            TissueLit = ZoneLook.Hex(0xC2283F), TissueShadow = ZoneLook.Hex(0x5A0F2A), Backlight = ZoneLook.Hex(0xFF9F45), GlowThrough = ZoneLook.Hex(0xEE5A2C),
            Fluid = ZoneLook.Hex(0x6FE3FF) * 0.45f, Fog = ZoneLook.Hex(0x7A1C3A), FogDensity = 0.022f,
            Sky = ZoneLook.Hex(0xE07A88), Equator = ZoneLook.Hex(0x8A2A40), Ground = ZoneLook.Hex(0x3A0C20),
            Key = ZoneLook.Hex(0xFFD8BE), KeyIntensity = 1.0f, KeyAngles = new Vector3(55f, -20f, 0f),
            Glow = 0.7f, Pulse = ZoneLook.Pulse.Heart, PulseDepth = 0.35f, Bloom = 0.6f, Saturation = -5f, Vignette = 0.3f,
        };

        // The heart (25.5): brick-red muscle against wine-dark shadow, lit gold along its wiring, beating harder than anywhere.
        private static readonly LookPalette HeartLook = new()
        {
            Name = "Heart",
            TissueLit = ZoneLook.Hex(0xB93A46), TissueShadow = ZoneLook.Hex(0x5E1634), Backlight = ZoneLook.Hex(0xFFA56B), GlowThrough = ZoneLook.Hex(0xE0543C),
            Fluid = ZoneLook.Hex(0x6FE3FF) * 0.3f, Fog = ZoneLook.Hex(0x6A1A30), FogDensity = 0.016f,
            Sky = ZoneLook.Hex(0xD9788C), Equator = ZoneLook.Hex(0x7E2645), Ground = ZoneLook.Hex(0x330B22),
            Key = ZoneLook.Hex(0xFFD8BE), KeyIntensity = 1.0f, KeyAngles = new Vector3(55f, -20f, 0f),
            Glow = 0.75f, Pulse = ZoneLook.Pulse.Heart, PulseDepth = 0.6f, Bloom = 0.6f, Saturation = -2f, Vignette = 0.3f,
        };

        // The stomach (26.1): dark mauve folds with the acid's green light coming up from under them.
        private static readonly LookPalette StomachLook = new()
        {
            Name = "Stomach",
            TissueLit = ZoneLook.Hex(0x9A5678), TissueShadow = ZoneLook.Hex(0x4A2348), Backlight = ZoneLook.Hex(0xE8E07A), GlowThrough = ZoneLook.Hex(0xC98A7A),
            Fluid = ZoneLook.Hex(0xC8F06A) * 0.35f, Fog = ZoneLook.Hex(0x4B2C4F), FogDensity = 0.016f,
            Sky = ZoneLook.Hex(0xC39AB4), Equator = ZoneLook.Hex(0x74496B), Ground = ZoneLook.Hex(0x5E7A2A),
            Key = ZoneLook.Hex(0xFFEBD2), KeyIntensity = 0.95f, KeyAngles = new Vector3(60f, -25f, 0f),
            Glow = 0.6f, Pulse = ZoneLook.Pulse.Heart, PulseDepth = 0.15f, Bloom = 0.55f, Saturation = 4f, Vignette = 0.3f,
        };

        // The intestines (27.1): warm apricot, lit from outside like a hand over a torch, with a mossy green in the depths.
        private static readonly LookPalette IntestinesLook = new()
        {
            Name = "Intestines",
            TissueLit = ZoneLook.Hex(0xB87356), TissueShadow = ZoneLook.Hex(0x5B2F3F), Backlight = ZoneLook.Hex(0xFFD08A), GlowThrough = ZoneLook.Hex(0xF2A878),
            Fluid = ZoneLook.Hex(0xFFE0A0) * 0.3f, Fog = ZoneLook.Hex(0x4F3A33), FogDensity = 0.015f,
            Sky = ZoneLook.Hex(0xD9A98C), Equator = ZoneLook.Hex(0x8A5A4C), Ground = ZoneLook.Hex(0x4F5A35),
            Key = ZoneLook.Hex(0xFFEBD2), KeyIntensity = 0.95f, KeyAngles = new Vector3(55f, 30f, 0f),
            Glow = 0.6f, Pulse = ZoneLook.Pulse.Heart, PulseDepth = 0.12f, Bloom = 0.5f, Saturation = 4f, Vignette = 0.3f,
        };

        // The liver (28.1): deep maroon, with the olive gold of bile glowing through it.
        private static readonly LookPalette LiverLook = new()
        {
            Name = "Liver",
            TissueLit = ZoneLook.Hex(0x6B2836), TissueShadow = ZoneLook.Hex(0x2B1330), Backlight = ZoneLook.Hex(0xC9B550), GlowThrough = ZoneLook.Hex(0xB59332),
            Fluid = ZoneLook.Hex(0xE8D27A) * 0.3f, Fog = ZoneLook.Hex(0x2C1826), FogDensity = 0.016f,
            Sky = ZoneLook.Hex(0x8F525C), Equator = ZoneLook.Hex(0x552A3A), Ground = ZoneLook.Hex(0x4A4F1C),
            Key = ZoneLook.Hex(0xFFE6BE), KeyIntensity = 0.85f, KeyAngles = new Vector3(50f, -25f, 0f),
            Glow = 0.65f, Pulse = ZoneLook.Pulse.Heart, PulseDepth = 0.12f, Bloom = 0.5f, Saturation = 4f, Vignette = 0.32f,
        };

        // The kidneys (29.1): mauve and violet, with the amber of what they filter shining through.
        private static readonly LookPalette KidneyLook = new()
        {
            Name = "Kidneys",
            TissueLit = ZoneLook.Hex(0x9A5F88), TissueShadow = ZoneLook.Hex(0x34204F), Backlight = ZoneLook.Hex(0xFFC76B), GlowThrough = ZoneLook.Hex(0xF0A046),
            Fluid = ZoneLook.Hex(0xFFD98A) * 0.35f, Fog = ZoneLook.Hex(0x33224A), FogDensity = 0.014f,
            Sky = ZoneLook.Hex(0xB58AB8), Equator = ZoneLook.Hex(0x6C4A78), Ground = ZoneLook.Hex(0x7A5A2E),
            Key = ZoneLook.Hex(0xFFEBC8), KeyIntensity = 0.95f, KeyAngles = new Vector3(50f, -25f, 0f),
            Glow = 0.7f, Pulse = ZoneLook.Pulse.Heart, PulseDepth = 0.1f, Bloom = 0.5f, Saturation = 5f, Vignette = 0.3f,
        };

        // The brain (30.1): violet-grey, with cool white signal light.
        private static readonly LookPalette BrainLook = new()
        {
            Name = "Brain",
            TissueLit = ZoneLook.Hex(0x4C4568), TissueShadow = ZoneLook.Hex(0x161230), Backlight = ZoneLook.Hex(0x9CB8F0), GlowThrough = ZoneLook.Hex(0x6F86D8),
            Fluid = ZoneLook.Hex(0xD6E4FF) * 0.25f, Fog = ZoneLook.Hex(0x15122A), FogDensity = 0.013f,
            Sky = ZoneLook.Hex(0x6E6A92), Equator = ZoneLook.Hex(0x3A3558), Ground = ZoneLook.Hex(0x35284E),
            Key = ZoneLook.Hex(0xEEF3FF), KeyIntensity = 0.75f, KeyAngles = new Vector3(50f, -25f, 0f),
            Glow = 0.6f, Pulse = ZoneLook.Pulse.Heart, PulseDepth = 0.05f, Bloom = 0.6f, Saturation = 2f, Vignette = 0.3f,
        };

        // Walls, floors and chambers: coloured by the zone, glowing through in patches, no outline.
        private static readonly HashSet<string> TissueMaterials = new()
        {
            "Greybox_Tube", "Greybox_Airway", "Greybox_AirSacs", "Greybox_Junction", "Greybox_Sac",
            "Greybox_Wall", "Greybox_Floor", "Greybox_Ceiling", "Tissue_Cartilage", "Tissue_Alveoli",
            "Tissue_VesselFold", "Tissue_Valve", "Greybox_Heart", "Tissue_HeartMuscle", "Greybox_Stomach", "Tissue_Rugae",
            "Greybox_Gut", "Tissue_GutFold", "Tissue_Villi", "Greybox_Liver", "Tissue_LiverFold", "Tissue_LiverCells", "Greybox_Kidney", "Tissue_KidneyFold", "Greybox_Brain", "Tissue_BrainFold", "Tissue_KidneyCells",
        };

        // Flat things on walls: no outline.
        private static readonly HashSet<string> FlatMaterials = new()
        {
            "Greybox_Cilia", "Greybox_Marker", "Greybox_MarkerOn", "Greybox_Jet", "Greybox_Dark",
            // Face parts: pupils, mouth and blush are ink or flat colour already; an outline would only fatten them.
            "Character_Ink", "Character_Blush",
            // The dust keeper's dust: flecks pressed into its body.
            "Character_Dust",
            // Slow alarm's camouflage blotches: markings on the shell, not things stuck to it.
            "Character_Camo",
            // The kidneys' little vessels: part of the wall, and an outline would pull the eye to them.
            "Kidney_VesselRed", "Kidney_VesselViolet", "Kidney_Foam",
            // The brain's: branches, star cells and the rings along its nerves (30.5).
            "Brain_Branch", "Brain_Astrocyte", "Brain_Granule", "Brain_Node", "Brain_Vessel",
            // The heart valves' leaflets and their pale free edges: thin sheets, with nothing for a hull to go round.
            "Greybox_HeartValve", "Greybox_HeartValveEdge",
            // The strings from the pillars to the valves: too thin for an outline.
            "Tissue_HeartString",
        };

        // Soft things that wobble: (depth, ripples, speed).
        private static readonly Dictionary<string, Vector3> SoftMaterials = new()
        {
            { "Greybox_Player", new Vector3(0.012f, 3.5f, 2.2f) },
            { "Greybox_ShapeShifter", new Vector3(0.016f, 3.5f, 2.4f) },
            { "Greybox_Bacterium", new Vector3(0.014f, 4f, 1.6f) },
            { "Greybox_ImmuneBody", new Vector3(0.022f, 3f, 1.3f) },
            { "Character_Macrophage", new Vector3(0.022f, 3f, 1.3f) },
            { "Character_Neutrophil", new Vector3(0.018f, 3.5f, 1.6f) },
            { "Character_TCell", new Vector3(0.016f, 3f, 1.4f) },
            { "Character_DustKeeper", new Vector3(0.012f, 2.5f, 0.9f) },
            { "Character_Pacekeeper", new Vector3(0.012f, 2.5f, 1.1f) },
            { "Character_Grumbler", new Vector3(0.018f, 3f, 1.5f) },
            { "Character_Gardener", new Vector3(0.018f, 3f, 1.5f) },
            { "Character_Inspector", new Vector3(0.012f, 2.5f, 1f) },
            { "Character_Sifter", new Vector3(0.012f, 2.5f, 1f) },
            { "Character_Pruner", new Vector3(0.012f, 2.5f, 1f) },
            { "Character_Shears", new Vector3(0.012f, 2.5f, 1f) },
            { "Character_Sieve", new Vector3(0.012f, 2.5f, 1f) },
            { "Character_SifterVessels", new Vector3(0.012f, 2.5f, 1f) },
            { "Character_SifterCatch", new Vector3(0.012f, 2.5f, 1f) },
            { "Character_InspectorCells", new Vector3(0.012f, 2.5f, 1f) },
            { "Character_Monocle", new Vector3(0.012f, 2.5f, 1f) },
            // The same wobble as the body they sit in, or they'd come loose from it.
            { "Character_Granules", new Vector3(0.018f, 3f, 1.5f) },
            { "Character_GardenerGrains", new Vector3(0.018f, 3f, 1.5f) },
            { "Greybox_CellBody", new Vector3(0.012f, 2.5f, 0.8f) },
            { "Greybox_CellInfected", new Vector3(0.016f, 2.5f, 1.4f) },
            { "Greybox_Colony", new Vector3(0.02f, 4f, 1.1f) },
            { "Greybox_Slime", new Vector3(0.03f, 3f, 1f) },
            { "Greybox_Mucus", new Vector3(0.04f, 2.5f, 0.9f) },
            { "Blood_RedCell", new Vector3(0.012f, 2f, 1.2f) },
        };

        // The immune characters' shade colours.
        private static readonly Dictionary<string, Color> ImmuneShades = new()
        {
            { "Character_Macrophage", new Color(0.88f, 0.76f, 0.66f) },
            { "Character_Neutrophil", new Color(0.8f, 0.7f, 0.86f) },
            { "Character_TCell", new Color(0.58f, 0.7f, 0.9f) },
            { "Character_DustKeeper", new Color(0.86f, 0.74f, 0.62f) },
            { "Character_Pacekeeper", new Color(0.9f, 0.58f, 0.46f) },
            { "Character_Grumbler", new Color(0.68f, 0.56f, 0.88f) },
            { "Character_Gardener", new Color(0.4f, 0.72f, 0.62f) },
            { "Character_Inspector", new Color(0.72f, 0.54f, 0.36f) },
            { "Character_Sifter", new Color(0.46f, 0.4f, 0.72f) },
            { "Character_Pruner", new Color(0.78f, 0.5f, 0.36f) },
            { "Character_Shears", new Color(0.78f, 0.84f, 0.94f) },
        };

        /// <summary>Give a toon material its role's settings. Called for every material GetMaterial makes.</summary>
        private static void StyleToon(Material m, string name)
        {
            bool tissue = TissueMaterials.Contains(name);
            m.SetFloat("_ZoneTissue", tissue ? 1f : 0f);
            DropStaleTextures(m);
            m.SetColor("_OutlineColor", Ink);
            m.SetFloat("_OutlineWidth", 4f);
            m.SetColor("_ShadeColor", new Color(0.62f, 0.5f, 0.68f));
            m.SetFloat("_Backlight", 0.55f);
            m.SetFloat("_RimPower", 2.5f);
            m.SetFloat("_FluidRim", 0.35f);
            m.SetFloat("_GlowPatches", 0f);
            m.SetFloat("_Fibres", 0f);
            m.SetFloat("_WetStrength", 0.7f);
            m.SetColor("_EmissionColor", Color.black);
            m.SetShaderPassEnabled(OutlinePass, !tissue && !FlatMaterials.Contains(name));

            if (tissue)
            {
                // The zone sets the colour; the material keeps a faint tint so chambers differ a little from tubes.
                Color tint = name is "Greybox_AirSacs" or "Greybox_Sac" ? new Color(1f, 0.97f, 0.98f) : Color.white;
                m.SetColor("_BaseColor", tint);
                m.SetTexture("_BaseMap", null);
                m.SetFloat("_Backlight", 0.35f);
                m.SetFloat("_RimPower", 2f);
                m.SetFloat("_FluidRim", 0.12f);
                m.SetFloat("_GlowPatches", 1.2f);
                m.SetFloat("_PatchScale", 0.55f);
                m.SetFloat("_WetStrength", 0.45f);
                // More of the wall in its mauve shadow, so the light-through patches have something to glow against.
                m.SetFloat("_RampOffset", 0.6f);
                m.SetFloat("_RampSoftness", 0.22f);
            }

            if (name == "Greybox_CellBody")
            {
                // Host cells are the zone's tissue too, a little deeper, but outlined and wobbling. More of each cell
                // sits in the light than a wall does, so a cell seen from its shadow side isn't a dark blot.
                m.SetFloat("_ZoneTissue", 1f);
                m.SetColor("_BaseColor", new Color(0.92f, 0.76f, 0.82f));
                m.SetFloat("_Backlight", 0.5f);
                m.SetFloat("_RampOffset", 0.3f);
                m.SetFloat("_RampSoftness", 0.25f);
            }

            if (name == "Tissue_Cartilage")
            {
                // Cartilage is firmer and paler: fewer glow patches, a stronger wet shine on its ridges.
                m.SetColor("_BaseColor", new Color(1f, 0.95f, 0.93f));
                m.SetFloat("_GlowPatches", 0.5f);
                m.SetFloat("_WetStrength", 0.8f);
                m.SetFloat("_RampOffset", 0.5f);
            }

            if (name == "Tissue_BreathDoor")
            {
                // The right air sacs' breathing doors: the zone's tissue, deeper, outlined and glossy.
                m.SetFloat("_ZoneTissue", 1f);
                m.SetColor("_BaseColor", new Color(0.82f, 0.62f, 0.74f));
                m.SetFloat("_Backlight", 0.45f);
                m.SetFloat("_GlowPatches", 0.6f);
                m.SetFloat("_PatchScale", 0.8f);
                m.SetFloat("_WetStrength", 0.9f);
                m.SetFloat("_RampOffset", 0.35f);
            }

            if (name is "Greybox_Tube" or "Greybox_Junction")
            {
                // The vessels (20.1): fewer, broader light-through patches. The bloodstream's amber against its
                // deep red is far stronger than the lungs' peach on pink, and small patches read as camouflage.
                m.SetFloat("_GlowPatches", 0.7f);
                m.SetFloat("_PatchScale", 0.3f);
                m.SetFloat("_RampOffset", 0.5f);
            }

            if (name is "Greybox_Heart" or "Tissue_HeartMuscle")
            {
                // The heart's walls (25.5): muscle, striped along its fibres, with only a little light through it. The
                // ridges and pillars standing on them are the same muscle, a shade paler so they read against it.
                bool ridge = name == "Tissue_HeartMuscle";
                m.SetColor("_BaseColor", ridge ? new Color(1f, 0.92f, 0.88f) : Color.white);
                m.SetFloat("_Fibres", ridge ? 0.6f : 1f);
                m.SetFloat("_GlowPatches", ridge ? 0.1f : 0.25f);
                m.SetFloat("_PatchScale", 0.16f);
                m.SetFloat("_WetStrength", ridge ? 0.8f : 0.55f);
                m.SetFloat("_RampOffset", ridge ? 0.25f : 0.45f);
                m.SetFloat("_RampSoftness", 0.3f);
            }

            if (name is "Greybox_Gut" or "Tissue_GutFold" or "Tissue_Villi")
            {
                // The intestines (27.1): smooth and wet, with a few broad patches of light through the wall; the folds a shade paler.
                bool wall = name == "Greybox_Gut";
                m.SetColor("_BaseColor", wall ? Color.white : name == "Tissue_Villi" ? new Color(1f, 0.84f, 0.84f) : new Color(1f, 0.95f, 0.9f));
                m.SetFloat("_GlowPatches", wall ? 0.28f : 0f);
                m.SetFloat("_PatchScale", 0.12f);
                m.SetFloat("_WetStrength", wall ? 0.7f : 1f);
                m.SetFloat("_RampOffset", wall ? 0.05f : 0.15f);
            }

            if (name is "Greybox_Brain" or "Tissue_BrainFold")
            {
                // The brain (30.1): soft and matt, with faint light moving under it.
                bool wall = name == "Greybox_Brain";
                m.SetColor("_BaseColor", wall ? Color.white : new Color(1f, 0.92f, 0.95f));
                m.SetFloat("_GlowPatches", wall ? 0.22f : 0f);
                m.SetFloat("_PatchScale", 0.14f);
                m.SetFloat("_WetStrength", wall ? 0.4f : 0.7f);
                m.SetFloat("_RampOffset", wall ? 0.06f : 0.18f);
            }

            if (name is "Greybox_Kidney" or "Tissue_KidneyFold")
            {
                // The kidneys (29.1): smooth thin tubes, with the light of the filtrate behind them.
                bool wall = name == "Greybox_Kidney";
                m.SetColor("_BaseColor", wall ? Color.white : new Color(1f, 0.93f, 0.9f));
                m.SetFloat("_GlowPatches", wall ? 0.4f : 0f);
                m.SetFloat("_PatchScale", 0.2f);
                m.SetFloat("_WetStrength", wall ? 0.7f : 1f);
                m.SetFloat("_RampOffset", wall ? 0.08f : 0.18f);
            }

            if (name is "Greybox_Liver" or "Tissue_LiverFold")
            {
                // The liver (28.1): dense and smooth, with a lot of small patches of light between its cells.
                bool wall = name == "Greybox_Liver";
                m.SetColor("_BaseColor", wall ? Color.white : new Color(1f, 0.9f, 0.82f));
                m.SetFloat("_GlowPatches", wall ? 0.35f : 0f);
                m.SetFloat("_PatchScale", 0.3f);
                m.SetFloat("_WetStrength", wall ? 0.6f : 0.9f);
                m.SetFloat("_RampOffset", wall ? 0.08f : 0.18f);
            }

            if (name is "Greybox_Stomach" or "Tissue_Rugae")
            {
                // The stomach (26.5): thick wet lining. Few, broad patches of light through it on the wall and none on the
                // folds, which are paler so they stand out against it.
                bool wall = name == "Greybox_Stomach";
                m.SetColor("_BaseColor", wall ? Color.white : new Color(1f, 0.93f, 0.9f));
                m.SetFloat("_GlowPatches", wall ? 0.3f : 0f);
                m.SetFloat("_PatchScale", 0.14f);
                m.SetFloat("_WetStrength", wall ? 0.7f : 1f);
                m.SetFloat("_RampOffset", wall ? 0.15f : 0.2f);
            }

            if (name == "Tissue_HeartString")
            {
                // Pale cords, warm in shadow too, and no glints: on something this thin a glint is only a flicker.
                m.SetColor("_ShadeColor", new Color(0.82f, 0.6f, 0.58f));
                m.SetFloat("_WetStrength", 0f);
                m.SetFloat("_FluidRim", 0f);
                m.SetFloat("_Backlight", 0.2f);
                m.SetFloat("_RampOffset", 0.25f);
            }

            if (name == "Tissue_VesselFold")
            {
                // Folds and lips: the vessel's own wall, a little paler and glossier so each band catches the light.
                m.SetColor("_BaseColor", new Color(1f, 0.9f, 0.9f));
                m.SetFloat("_GlowPatches", 0.4f);
                m.SetFloat("_WetStrength", 0.85f);
                m.SetFloat("_RampOffset", 0.4f);
            }

            if (name == "Tissue_Valve")
            {
                // The valve's leaflets are thin: light comes straight through them.
                m.SetColor("_BaseColor", new Color(1f, 0.92f, 0.9f));
                m.SetFloat("_Backlight", 0.7f);
                m.SetFloat("_GlowPatches", 0.3f);
                m.SetFloat("_WetStrength", 0.8f);
                m.SetFloat("_RampOffset", 0.35f);
            }

            if (name == "Tissue_Sphincter")
            {
                // The ring round a gate: the zone's tissue, deeper, outlined and glossy, like the breath doors.
                m.SetFloat("_ZoneTissue", 1f);
                m.SetColor("_BaseColor", new Color(0.84f, 0.6f, 0.7f));
                m.SetFloat("_Backlight", 0.45f);
                m.SetFloat("_GlowPatches", 0.5f);
                m.SetFloat("_PatchScale", 0.8f);
                m.SetFloat("_WetStrength", 0.9f);
                m.SetFloat("_RampOffset", 0.35f);
            }

            if (name == "Blood_RedCell")
            {
                // Red blood cells (GDD 8: #E8473F): they stay red in shadow, a deep wine rather than plum.
                m.SetColor("_BaseColor", ZoneLook.Hex(0xE8473F));
                m.SetColor("_ShadeColor", new Color(0.62f, 0.3f, 0.38f));
                m.SetFloat("_Backlight", 0.5f);
                m.SetFloat("_FluidRim", 0.4f);
                m.SetFloat("_WetStrength", 0.9f);
                m.SetFloat("_RampOffset", 0.3f);
            }

            if (name == "Greybox_Cilia")
            {
                // Cilia are the airway's own lining: the zone's tissue, a little paler and glossier, their stripes
                // (the travelling wave, from the base map the builder sets) shading it rather than painting it grey.
                m.SetFloat("_ZoneTissue", 1f);
                m.SetColor("_BaseColor", new Color(1f, 0.97f, 0.98f));
                m.SetFloat("_Backlight", 0.3f);
                m.SetFloat("_GlowPatches", 0.35f);
                m.SetFloat("_PatchScale", 0.55f);
                m.SetFloat("_WetStrength", 0.9f);
                m.SetFloat("_FluidRim", 0.12f);
                m.SetFloat("_RampOffset", 0.45f);
                m.SetFloat("_RampSoftness", 0.22f);
            }

            if (name == "Tissue_Alveoli")
            {
                // Thin-walled air sacs: light comes through them more than anywhere else.
                m.SetFloat("_GlowPatches", 1.5f);
                m.SetFloat("_PatchScale", 0.7f);
                m.SetFloat("_Backlight", 0.6f);
                m.SetFloat("_WetStrength", 0.7f);
            }

            if (name == "Greybox_Player")
            {
                // The mascot's mint, with its own darker mint in shadow rather than plum.
                m.SetColor("_BaseColor", Mint);
                m.SetColor("_ShadeColor", new Color(0.5f, 0.74f, 0.78f));
                m.SetFloat("_Backlight", 0.35f);
                m.SetFloat("_FluidRim", 0.45f);
                m.SetFloat("_WetStrength", 0.9f);
            }

            if (name == "Greybox_ShapeShifter")
            {
                // Apricot falls into a warm rose shadow, never a muddy brown.
                m.SetColor("_ShadeColor", new Color(0.9f, 0.66f, 0.7f));
                m.SetFloat("_Backlight", 0.35f);
                m.SetFloat("_FluidRim", 0.4f);
                m.SetFloat("_WetStrength", 0.85f);
                m.SetFloat("_RampOffset", 0.3f);
            }

            if (name == "Greybox_Bacterium")
            {
                // Its blue-green stays blue-green in shadow (a plum shade turns it navy).
                m.SetColor("_ShadeColor", new Color(0.62f, 0.84f, 0.88f));
                m.SetFloat("_Backlight", 0.35f);
                m.SetFloat("_FluidRim", 0.45f);
                m.SetFloat("_WetStrength", 0.85f);
                m.SetFloat("_RampOffset", 0.3f);
            }

            if (ImmuneShades.TryGetValue(name, out Color immuneShade))
            {
                // The immune characters (19.4b) keep their own colour in shadow, like the species: a plum shade would
                // turn the cream macrophage and the blue T cell all the same lilac.
                m.SetColor("_ShadeColor", immuneShade);
                m.SetFloat("_Backlight", 0.35f);
                m.SetFloat("_FluidRim", 0.4f);
                m.SetFloat("_WetStrength", 0.8f);
                m.SetFloat("_RampOffset", 0.3f);
            }

            if (name == "Character_Mint")
            {
                // The collar: the head's mint, without its wobble so it stays joined to the head.
                m.SetColor("_ShadeColor", new Color(0.5f, 0.74f, 0.78f));
                m.SetFloat("_Backlight", 0.35f);
                m.SetFloat("_FluidRim", 0.45f);
                m.SetFloat("_WetStrength", 0.9f);
            }

            if (name == "Character_EyeWhite")
            {
                // Eyes stay bright in shadow (a cool grey, never mauve), with a crisp wet shine.
                m.SetColor("_ShadeColor", new Color(0.82f, 0.84f, 0.92f));
                m.SetFloat("_Backlight", 0f);
                m.SetFloat("_FluidRim", 0.1f);
                m.SetFloat("_WetStrength", 1f);
                m.SetFloat("_OutlineWidth", 3f);
            }

            if (name == "Character_Camo")
            {
                // Camouflage blotches (Slow alarm): matte, no outline of their own, so they read as markings on the shell.
                m.SetColor("_ShadeColor", new Color(0.8f, 0.72f, 0.8f));
                m.SetFloat("_Backlight", 0f);
                m.SetFloat("_FluidRim", 0.1f);
                m.SetFloat("_WetStrength", 0.15f);
            }

            if (name == "Character_Drop")
            {
                // Slick coat's drips: pale and very wet, bright in shadow like the eyes.
                m.SetColor("_ShadeColor", new Color(0.8f, 0.88f, 0.96f));
                m.SetFloat("_Backlight", 0.3f);
                m.SetFloat("_FluidRim", 0.6f);
                m.SetFloat("_WetStrength", 1f);
                m.SetFloat("_OutlineWidth", 2f);
            }

            if (name is "Character_Ink" or "Character_Blush" or "Character_Dust")
            {
                m.SetColor("_ShadeColor", new Color(0.85f, 0.82f, 0.88f));
                m.SetFloat("_Backlight", 0f);
                m.SetFloat("_FluidRim", 0f);
                m.SetFloat("_WetStrength", name == "Character_Ink" ? 0.8f : name == "Character_Dust" ? 0.2f : 0f);
            }

            if (name is "Character_MintDark" or "Character_Gold" or "Character_ApricotDark" or "Character_TealDark"
                or "Character_SpikeWedge" or "Character_SpikeBlock" or "Character_SpikeStar" or "Character_Receptor"
                or "Character_Bud" or "Receptor_Wedge" or "Receptor_Block" or "Receptor_Star")
            {
                // Trim: legs, feet, bands, nubs, hoops and spike tips. Glossy, a little rim, a thinner outline.
                m.SetColor("_ShadeColor", new Color(0.66f, 0.6f, 0.74f));
                m.SetFloat("_Backlight", 0.2f);
                m.SetFloat("_WetStrength", 0.85f);
                m.SetFloat("_OutlineWidth", 3f);
            }

            if (SoftMaterials.TryGetValue(name, out Vector3 wobble))
            {
                m.EnableKeyword("_WOBBLE");
                m.SetFloat("_Wobble", 1f);
                m.SetFloat("_WobbleAmp", wobble.x);
                m.SetFloat("_WobbleFreq", wobble.y);
                m.SetFloat("_WobbleSpeed", wobble.z);
            }
            else
            {
                m.DisableKeyword("_WOBBLE");
                m.SetFloat("_Wobble", 0f);
            }
            EditorUtility.SetDirty(m);
        }

        /// <summary>
        /// Remove texture slots the shader doesn't have, left from URP Lit (the old grid sat in _MainTex), so a
        /// material never drags an unused texture into the build.
        /// </summary>
        private static void DropStaleTextures(Material m)
        {
            var so = new SerializedObject(m);
            SerializedProperty texEnvs = so.FindProperty("m_SavedProperties.m_TexEnvs");
            bool changed = false;
            for (int i = texEnvs.arraySize - 1; i >= 0; i--)
            {
                string slot = texEnvs.GetArrayElementAtIndex(i).FindPropertyRelative("first").stringValue;
                if (m.HasProperty(slot)) continue;
                texEnvs.DeleteArrayElementAtIndex(i);
                changed = true;
            }
            if (changed) so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The zone's look and its post-processing, placed in the active scene, and its fog and ambient.</summary>
        private static ZoneLook AddZoneLook(LookPalette p, Transform parent = null)
        {
            var go = new GameObject($"Zone Look ({p.Name})");
            if (parent != null) go.transform.SetParent(parent, false);
            var look = go.AddComponent<ZoneLook>();
            look.Configure(p.TissueLit, p.TissueShadow, p.Backlight, p.GlowThrough, p.Fluid, p.Fog, p.FogDensity,
                p.Sky, p.Equator, p.Ground, p.Key, p.KeyIntensity, p.KeyAngles, p.Glow, p.Pulse, p.PulseDepth);
            look.ApplySceneSettings();
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = GetLookProfile(p);
            return look;
        }

        /// <summary>The zone's post-processing profile: rebuilt in place so its asset (and GUID) stays the same.</summary>
        private static VolumeProfile GetLookProfile(LookPalette p)
        {
            string path = $"{LookProfileDir}/Look_{p.Name}.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            foreach (Object sub in AssetDatabase.LoadAllAssetsAtPath(path))
                if (sub != null && sub != profile) Object.DestroyImmediate(sub, true);
            profile.components.Clear();

            var bloom = Add<Bloom>(profile);
            bloom.threshold.Override(0.9f);
            bloom.intensity.Override(p.Bloom);
            bloom.scatter.Override(0.62f);
            bloom.tint.Override(Color.Lerp(Color.white, p.Backlight, 0.4f));

            // No tonemapper: the shader keeps colours in range, and Neutral greyed the palette out.
            var tone = Add<Tonemapping>(profile);
            tone.mode.Override(TonemappingMode.None);

            var grade = Add<ColorAdjustments>(profile);
            grade.postExposure.Override(0f);
            grade.contrast.Override(14f);
            grade.saturation.Override(p.Saturation);

            var vignette = Add<Vignette>(profile);
            vignette.color.Override(Ink);
            vignette.intensity.Override(p.Vignette);
            vignette.smoothness.Override(0.5f);

            // Soft far focus: the near world stays sharp, the deep distance melts into the fog.
            var dof = Add<DepthOfField>(profile);
            dof.mode.Override(DepthOfFieldMode.Gaussian);
            dof.gaussianStart.Override(16f);
            dof.gaussianEnd.Override(48f);
            dof.gaussianMaxRadius.Override(0.9f);
            dof.highQualitySampling.Override(false);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static T Add<T>(VolumeProfile profile) where T : VolumeComponent
        {
            T c = profile.Add<T>(false);
            c.name = typeof(T).Name;
            c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(c, profile);
            return c;
        }

        /// <summary>Post-processing on for the game camera (bloom, grading and focus come from the zone's volume).</summary>
        private static void EnablePostProcessing(Camera cam)
        {
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            cam.allowHDR = true;
        }
    }
}
