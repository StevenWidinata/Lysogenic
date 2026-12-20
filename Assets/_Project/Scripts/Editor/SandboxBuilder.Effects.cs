using System;
using Lysogenic.World;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Lysogenic.EditorTools
{
    /// <summary>
    /// Phase 20.5: the effects object. One particle system per kind of bit (a Blender model from
    /// docs/art/effects.blend in a toon material), switched to only throw what <see cref="Effects"/> tells it to.
    /// </summary>
    public static partial class SandboxBuilder
    {
        private const string EffectsFile = "Assets/_Project/Art/Effects/FX_Kit.fbx";

        private static Mesh EffectMesh(string name)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(EffectsFile);
            if (importer == null) throw new InvalidOperationException($"Missing model {EffectsFile}");
            if (importer.materialImportMode != ModelImporterMaterialImportMode.None)
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.SaveAndReimport();
            }
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(EffectsFile))
                if (o is Mesh m && m.name == name) return m;
            throw new InvalidOperationException($"No mesh {name} in {EffectsFile}");
        }

        private static void BuildEffects(PlayerRig rig, Palette pal)
        {
            CharacterLook look = GetCharacterLook(pal);
            Material cream = GetMaterial("Fx_Cream", ZoneLook.Hex(0xFFF1DE), 0.5f);
            Material tissue = GetMaterial("Fx_Tissue", ZoneLook.Hex(0xF2777E), 0.9f);
            Material pale = GetMaterial("Fx_Pale", ZoneLook.Hex(0xF3E8F4), 0.85f);
            Material mucus = GetMaterial("Fx_Mucus", ZoneLook.Hex(0xC9D46E), 0.95f);
            Material membrane = GetMaterial("Fx_Membrane", ZoneLook.Hex(0x7BE3AE), 0.75f);
            Material air = GetMaterial("Fx_Air", ZoneLook.Hex(0xE8F6FF), 0f, "Universal Render Pipeline/Unlit");

            var root = new GameObject("Effects");
            Mesh drop = EffectMesh("FX_Droplet"), spark = EffectMesh("FX_Spark");
            var systems = new ParticleSystem[Enum.GetValues(typeof(Effects.Bits)).Length];
            void Make(Effects.Bits kind, Mesh mesh, Material m, float small, float big, float drag, bool along, int most = 120) =>
                systems[(int)kind] = BitSystem(root.transform, kind.ToString(), mesh, m, small, big, drag, along, most);
            Make(Effects.Bits.TissueDrops, drop, tissue, 0.14f, 0.42f, 3.2f, true);
            Make(Effects.Bits.MintDrops, drop, look.MintTrim, 0.12f, 0.32f, 3f, true);
            Make(Effects.Bits.PaleDrops, drop, pale, 0.12f, 0.34f, 3.2f, true, 160);
            Make(Effects.Bits.MucusDrops, drop, mucus, 0.12f, 0.3f, 2f, true);
            Make(Effects.Bits.Shreds, EffectMesh("FX_Shred"), membrane, 0.45f, 1f, 2.8f, false);
            Make(Effects.Bits.Chips, EffectMesh("FX_Plate"), look.MintTrim, 0.16f, 0.26f, 2f, false);
            Make(Effects.Bits.Beads, EffectMesh("FX_Bead"), look.Gold, 0.16f, 0.2f, 0f, false);
            Make(Effects.Bits.GoldSparks, spark, look.Gold, 0.12f, 0.26f, 2.5f, false);
            Make(Effects.Bits.MintSparks, spark, look.MintTrim, 0.12f, 0.26f, 2.5f, false);
            Make(Effects.Bits.Streaks, EffectMesh("FX_Streak"), air, 0.5f, 1f, 0f, true, 160);

            root.AddComponent<Effects>().Configure(rig.Player, systems, EffectMesh("FX_Star"), look.Wedge, look.Block, look.Gold, cream, look.MintTrim);
        }

        /// <summary>
        /// A system that waits for <see cref="Effects"/> to throw something. <paramref name="along"/>: the bit points the
        /// way it flies; otherwise it tumbles.
        /// </summary>
        private static ParticleSystem BitSystem(Transform parent, string name, Mesh mesh, Material material, float small, float big,
            float drag, bool along, int most)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var s = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = s.main;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = most;
            main.startSpeed = 0f;
            main.startLifetime = 0.8f;
            main.startSize = new ParticleSystem.MinMaxCurve(small, big);
            main.gravityModifier = 0f;
            main.scalingMode = ParticleSystemScalingMode.Local;
            ParticleSystem.EmissionModule emission = s.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = s.shape;
            shape.enabled = false;
            if (drag > 0f)
            {
                // Everything's in fluid: it shoots off, then stops.
                ParticleSystem.LimitVelocityOverLifetimeModule limit = s.limitVelocityOverLifetime;
                limit.enabled = true;
                limit.limit = 100f;
                limit.dampen = 0f;
                limit.drag = drag;
                limit.multiplyDragByParticleSize = false;
                limit.multiplyDragByParticleVelocity = false;
            }
            ParticleSystem.SizeOverLifetimeModule size = s.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.5f, 0f, 6f), new Keyframe(0.12f, 1f, 0f, 0f), new Keyframe(0.55f, 0.85f, -0.6f, -0.6f), new Keyframe(1f, 0f, -2.4f, 0f)));
            if (!along)
            {
                main.startRotation3D = true;
                var any = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startRotationX = any;
                main.startRotationY = any;
                main.startRotationZ = any;
                ParticleSystem.RotationOverLifetimeModule turn = s.rotationOverLifetime;
                turn.enabled = true;
                turn.separateAxes = true;
                var spin = new ParticleSystem.MinMaxCurve(-5f, 5f);
                turn.x = spin;
                turn.y = spin;
                turn.z = spin;
            }
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = mesh;
            r.sharedMaterial = material;
            r.alignment = along ? ParticleSystemRenderSpace.Velocity : ParticleSystemRenderSpace.World;
            r.enableGPUInstancing = false;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return s;
        }
    }
}
