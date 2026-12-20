using System;
using Lysogenic.Species;
using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>
    /// An immune cell's moving face parts (Phase 20.4): eyes with lids and dizzy swirls, the mouth and tongue, and the
    /// T cell's receptors. Found and fitted by the builder; <see cref="AgentLook"/> moves them.
    /// </summary>
    [Serializable]
    public sealed class AgentFace
    {
        [SerializeField] private EyeRig[] eyes = new EyeRig[0];
        [SerializeField] private Transform mouth, tongue;
        [SerializeField] private Vector3 mouthRest, tongueRest;
        [Tooltip("The T cell's receptors, and the dust keeper's dust, which has to move with its arms.")]
        [SerializeField] private Renderer receptors, dust;

        private static readonly int BristleId = Shader.PropertyToID("_Bristle");
        private MaterialPropertyBlock skin, bristle;
        private float blinkAt = -10f, nextBlink = -1f, nextGlance;
        private Vector2 look, glance;

        public bool HasEyes => eyes.Length > 0;
        /// <summary>Where the pupils are, -1 to 1 each way.</summary>
        public Vector2 Looking => look;
        /// <summary>Flecks on the body's surface that have to stretch as it does, or null.</summary>
        public Renderer Dust => dust;

        /// <summary>Find the parts under <paramref name="body"/> (named as in the model, <c>MA_EyeL</c> and so on) and fit the lids.</summary>
        public static AgentFace Fit(Renderer body, Mesh lid, Mesh lidEdge, Mesh swirl, Material ink)
        {
            var face = new AgentFace();
            Transform Part(string name)
            {
                foreach (Transform t in body.GetComponentsInChildren<Transform>(true))
                    if (t.name.Length > 3 && t.name[2] == '_' && t.name.Substring(3) == name) return t;
                return null;
            }
            if (Part("EyeL") != null && Part("EyeR") != null)
                face.eyes = new[]
                {
                    EyeRig.Make("L", Part("EyeL"), Part("PupilL"), Part("ShineL"), body, lid, lidEdge, ink, swirl),
                    EyeRig.Make("R", Part("EyeR"), Part("PupilR"), Part("ShineR"), body, lid, lidEdge, ink, swirl),
                };
            face.mouth = Part("Mouth");
            face.tongue = Part("Tongue");
            if (Part("Receptors") != null) face.receptors = Part("Receptors").GetComponent<Renderer>();
            if (Part("Dust") != null) face.dust = Part("Dust").GetComponent<Renderer>();
            // Clear of the wobbling skin, as the player's are.
            if (face.mouth != null) face.mouth.localPosition += Vector3.forward * 0.014f;
            if (face.tongue != null) face.tongue.localPosition += Vector3.forward * 0.014f;
            if (face.mouth != null) face.mouthRest = face.mouth.localScale;
            if (face.tongue != null) face.tongueRest = face.tongue.localScale;
            return face;
        }

        /// <summary>
        /// Hold the face as <paramref name="pose"/>. <paramref name="at"/> is which way it's looking (in the body's own
        /// frame), or null to glance about; <paramref name="tint"/> is the body's colour right now, for the lids.
        /// </summary>
        public void Move(AgentPose pose, Vector3? at, Color tint, int baseColorId, float time, float dt)
        {
            if (nextBlink < 0f) nextBlink = time + UnityEngine.Random.Range(0.5f, 4f);
            if (time >= nextBlink)
            {
                // Not while it's frowning at you down an attack's line.
                if (pose.Eyes.Lid < 0.35f) blinkAt = time;
                nextBlink = time + UnityEngine.Random.Range(2.4f, 6f);
            }
            if (time >= nextGlance)
            {
                nextGlance = time + UnityEngine.Random.Range(1f, 3.2f);
                glance = UnityEngine.Random.value < 0.4f ? Vector2.zero
                    : new Vector2(UnityEngine.Random.Range(-0.8f, 0.8f), UnityEngine.Random.Range(-0.4f, 0.4f));
            }
            look = Vector2.Lerp(look, at.HasValue ? FaceMath.Look(at.Value) : glance, 1f - Mathf.Exp(-9f * dt));

            skin ??= new MaterialPropertyBlock();
            skin.SetColor(baseColorId, tint);
            foreach (EyeRig e in eyes)
            {
                e.Dizzy(pose.Dizzy, time);
                e.Pose(pose.Eyes, pose.Dizzy ? 0f : FaceMath.Blink(time - blinkAt), look, !pose.Dizzy);
                e.lidSkin.SetPropertyBlock(skin);
            }
            if (mouth != null)
            {
                // A mouth opens up and down more than it widens.
                float wide = Mathf.Lerp(1f, pose.Mouth, 0.45f);
                mouth.localScale = Vector3.Scale(mouthRest, new Vector3(wide, pose.Mouth, 1f));
                // Shut, the tongue's inside.
                if (tongue != null) tongue.localScale = tongueRest * Mathf.Clamp(Mathf.InverseLerp(0.35f, 0.85f, pose.Mouth) * wide, 0.001f, 1.5f);
            }
            if (receptors != null)
            {
                bristle ??= new MaterialPropertyBlock();
                bristle.SetFloat(BristleId, (pose.Bristle - 1f) * 4f);
                receptors.SetPropertyBlock(bristle);
            }
        }

        /// <summary>Popped: the lids and swirls go with the rest of it.</summary>
        public void Hide()
        {
            foreach (EyeRig e in eyes)
            {
                e.Dizzy(false, 0f);
                if (e.lidHolder != null) e.lidHolder.gameObject.SetActive(false);
            }
        }
    }
}
