using Lysogenic.Progression;
using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>
    /// A small turning copy of your virus for the mutation screen. It's a clone of the player's visual, parked far
    /// below the zone with its own camera that draws into a texture. Its <see cref="MutationLook"/> follows the genome,
    /// so a part you buy pops in right there. Turns with unscaled time, because time stands still while you choose.
    /// </summary>
    public sealed class MutationPreview : MonoBehaviour
    {
        private static readonly Vector3 Parking = new(0f, -5000f, 0f);
        private const float TurnSpeed = 28f;

        private Transform model;
        private Camera cam;
        private float angle = 200f;

        public RenderTexture Texture { get; private set; }
        public MutationLook Look { get; private set; }

        /// <summary>Make a preview of <paramref name="source"/> (the player's visual). Null if there's nothing to copy.</summary>
        public static MutationPreview Create(MutationLook source, Color background)
        {
            if (source == null) return null;
            var root = new GameObject("Mutation Preview");
            root.transform.position = Parking;
            var preview = root.AddComponent<MutationPreview>();

            GameObject clone = Instantiate(source.gameObject, root.transform);
            clone.name = "Preview Virus";
            // Only the looks stay: no body language, no hiding inside cells.
            foreach (MonoBehaviour b in clone.GetComponents<MonoBehaviour>())
                if (b is not MutationLook && b is not Infection.SpikeLook) b.enabled = false;
            clone.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            clone.transform.localScale = Vector3.one;
            foreach (Renderer r in clone.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
            // A calm swimming pose: fibers trailing behind.
            int leg = 0;
            foreach (Transform t in clone.GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.StartsWith("Leg ")) continue;
                float side = leg++ % 2 == 0 ? 1f : -1f;
                t.localRotation = Quaternion.Euler(145f, side * 22f, 0f);
            }
            // Whatever face you were pulling when you opened the screen, the model smiles.
            if (clone.TryGetComponent(out Species.FaceLook face)) face.Show(Species.Mood.Calm);
            preview.model = clone.transform;
            preview.Look = clone.GetComponent<MutationLook>();

            preview.Texture = new RenderTexture(512, 512, 24) { name = "Mutation Preview", antiAliasing = 4 };
            var camGo = new GameObject("Preview Camera");
            camGo.transform.SetParent(root.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 0.55f, 1.9f);
            camGo.transform.LookAt(root.transform.position + Vector3.up * 0.08f);
            preview.cam = camGo.AddComponent<Camera>();
            preview.cam.clearFlags = CameraClearFlags.SolidColor;
            preview.cam.backgroundColor = background;
            preview.cam.fieldOfView = 34f;
            preview.cam.nearClipPlane = 0.1f;
            preview.cam.farClipPlane = 6f;
            preview.cam.targetTexture = preview.Texture;
            preview.cam.enabled = false;
            return preview;
        }

        /// <summary>Step the camera back (above 1), so the whole germ is in the picture, spike and all.</summary>
        public void StepBack(float by)
        {
            if (cam == null) return;
            cam.transform.localPosition = new Vector3(0f, 0.62f, 1.9f * by);
            cam.transform.LookAt(transform.position + Vector3.up * 0.14f);
        }

        /// <summary>Draw only while the screen is open.</summary>
        public void Show(bool on)
        {
            if (cam != null) cam.enabled = on;
        }

        private void Update()
        {
            if (cam == null || !cam.enabled || model == null) return;
            angle += TurnSpeed * Time.unscaledDeltaTime;
            model.localRotation = Quaternion.Euler(0f, angle, 0f);
        }

        private void OnDestroy()
        {
            if (Texture != null)
            {
                Texture.Release();
                Destroy(Texture);
            }
        }
    }
}
