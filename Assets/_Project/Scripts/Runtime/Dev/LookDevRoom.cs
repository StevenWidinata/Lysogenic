using UnityEngine;
using UnityEngine.InputSystem;

namespace Lysogenic.Dev
{
    /// <summary>
    /// The look-dev room (Phase 19.2): one shot of the airway with the Blender test models and a row of grey-box
    /// shapes, to tune the toon shader, lighting and post-processing. 1 shows the lungs' look, 2 the bloodstream's;
    /// the camera slowly drifts so the glow, gloss and wobble can be seen moving.
    /// </summary>
    public sealed class LookDevRoom : MonoBehaviour
    {
        [SerializeField] private GameObject[] looks = new GameObject[0];
        [SerializeField] private Transform cameraRig;
        [SerializeField, Range(0f, 10f)] private float drift = 3f;

        private int shown;
        private Quaternion home;

        public int Shown => shown;

        public void Configure(GameObject[] lookRoots, Transform rig)
        {
            looks = lookRoots;
            cameraRig = rig;
        }

        private void Start()
        {
            if (cameraRig != null) home = cameraRig.localRotation;
            Show(0);
        }

        /// <summary>Show one zone's look and hide the others.</summary>
        public void Show(int index)
        {
            if (looks.Length == 0) return;
            shown = Mathf.Clamp(index, 0, looks.Length - 1);
            for (int i = 0; i < looks.Length; i++) if (looks[i] != null) looks[i].SetActive(false);
            if (looks[shown] != null) looks[shown].SetActive(true);
        }

        private void Update()
        {
            Keyboard k = Keyboard.current;
            if (k != null)
            {
                if (k.digit1Key.wasPressedThisFrame) Show(0);
                if (k.digit2Key.wasPressedThisFrame) Show(1);
            }
            if (cameraRig != null && drift > 0f)
                cameraRig.localRotation = home * Quaternion.Euler(Mathf.Sin(Time.time * 0.21f) * drift * 0.4f, Mathf.Sin(Time.time * 0.13f) * drift, 0f);
        }
    }
}
