using System;
using UnityEngine;

namespace Lysogenic.Species
{
    /// <summary>
    /// One cartoon eye, made to move: the ball, its pupil and shine from the character's model, with a shared eyelid
    /// (and, for the immune cells, a dizzy swirl) fitted on by the builder. The player's face and the immune cells'
    /// use the same one, so everybody blinks alike.
    /// </summary>
    [Serializable]
    public sealed class EyeRig
    {
        public Transform ball, pupil, shine, lidHolder, lid, swirl;
        public Renderer lidSkin;
        /// <summary>1 or -1: which side of the nose.</summary>
        public float side;
        public Vector3 radii, ballScale, pupilRest, pupilScale, shineRest, lidSize;

        /// <summary>Fit a lid over <paramref name="ball"/>, in the skin of <paramref name="shell"/>. <paramref name="swirl"/> is optional.</summary>
        public static EyeRig Make(string name, Transform ball, Transform pupil, Transform shine, Renderer shell, Mesh lid, Mesh lidEdge,
            Material ink, Mesh swirl = null)
        {
            Vector3 radii = ball.GetComponent<MeshFilter>().sharedMesh.bounds.extents;
            var holder = new GameObject("Lid " + name).transform;
            holder.SetParent(ball.parent, false);
            holder.localPosition = ball.localPosition;
            // A little proud of the eye, and deep enough to pass over the pupil and its shine.
            Vector3 size = Vector3.Scale(Vector3.Scale(radii, ball.localScale), new Vector3(1.07f, 1.07f, 1.38f));
            holder.localScale = size;
            MeshRenderer skin = Part("Lid Skin", holder, lid, shell.sharedMaterial);
            Part("Lid Edge", skin.transform, lidEdge, ink);
            holder.gameObject.SetActive(false);

            Transform dizzy = null;
            if (swirl != null)
            {
                // On the front of the ball, about as big as it.
                dizzy = Part("Swirl", ball, swirl, ink).transform;
                dizzy.localPosition = new Vector3(0f, 0f, radii.z * 0.93f);
                dizzy.localScale = new Vector3(radii.x * 0.74f, radii.y * 0.74f, radii.z * 0.5f);
                dizzy.gameObject.SetActive(false);
            }
            return new EyeRig
            {
                ball = ball, pupil = pupil, shine = shine, lidHolder = holder, lid = skin.transform, lidSkin = skin, swirl = dizzy,
                side = ball.localPosition.x >= 0f ? 1f : -1f, radii = radii, ballScale = ball.localScale,
                pupilRest = pupil.localPosition, pupilScale = pupil.localScale, shineRest = shine.localPosition, lidSize = size,
            };
        }

        private static MeshRenderer Part(string name, Transform parent, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return r;
        }

        /// <summary>
        /// Hold the eye as <paramref name="pose"/>, the lid at least as shut as <paramref name="shut"/> (a blink), looking
        /// <paramref name="look"/>. <paramref name="lids"/> off hides the lid (the eyes are squeezed shut instead).
        /// </summary>
        public void Pose(EyePose pose, float shut, Vector2 look, bool lids = true)
        {
            ball.localScale = ballScale * pose.Eye;
            pupil.localPosition = FaceMath.PupilAt(pupilRest, radii, look);
            pupil.localScale = Vector3.Scale(pupilScale, new Vector3(pose.Pupil, pose.Pupil, 1f));
            // The shine rides along, a little less, as a reflection does.
            Vector3 slid = pupil.localPosition - pupilRest;
            shine.localPosition = shineRest + new Vector3(slid.x * 0.8f, slid.y * 0.8f, slid.z);
            float closed = Mathf.Max(pose.Lid, shut);
            lids &= closed > 0.02f;
            Show(lidHolder, lids);
            if (!lids) return;
            lidHolder.localRotation = Quaternion.Euler(0f, 0f, pose.Slope * side);
            lidHolder.localScale = lidSize * pose.Eye;
            lid.localRotation = Quaternion.Euler(FaceMath.LidAngle(closed), 0f, 0f);
        }

        /// <summary>Swap the pupil for a turning swirl, or back.</summary>
        public void Dizzy(bool on, float time)
        {
            if (swirl == null) return;
            Show(swirl, on);
            Show(pupil, !on);
            Show(shine, !on);
            if (on) swirl.localRotation = Quaternion.Euler(0f, 0f, -time * 420f * side);
        }

        private static void Show(Transform t, bool on)
        {
            if (t != null && t.gameObject.activeSelf != on) t.gameObject.SetActive(on);
        }
    }
}
