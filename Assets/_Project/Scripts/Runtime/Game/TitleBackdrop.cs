using Lysogenic.Cameras;
using Lysogenic.Core;
using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>
    /// Behind the title (Phase 22.3): while the Title scene is loaded, the game camera leaves the player and drifts
    /// slowly between two views of the airway, swaying a little with the breath, and the virus bobs where it swims.
    /// With reduce motion on, the camera holds the first view and the virus only breathes. Hands the camera back when
    /// the scene unloads.
    /// </summary>
    public sealed class TitleBackdrop : MonoBehaviour
    {
        [SerializeField] private Vector3 cameraA, lookA, cameraB, lookB;
        [SerializeField] private Transform hero;
        [Tooltip("Seconds for the camera to drift from one view to the other and back.")]
        [SerializeField] private float driftPeriod = 46f;

        private Camera cam;
        private ThirdPersonCamera follow;
        private bool followWas;
        private Vector3 heroHome, heroScale = Vector3.one;
        private Quaternion heroTurn;
        private float startedAt;

        public static TitleBackdrop Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        public void Configure(Vector3 camA, Vector3 atA, Vector3 camB, Vector3 atB, Transform virus)
        {
            cameraA = camA;
            lookA = atA;
            cameraB = camB;
            lookB = atB;
            hero = virus;
        }

        /// <summary>
        /// The top of the virus's head in GUI coordinates (y down), for the title's "that's you" callout; false if it's
        /// off screen.
        /// </summary>
        public bool HeroOnScreen(out Vector2 gui)
        {
            gui = default;
            if (cam == null || hero == null) return false;
            Vector3 p = cam.WorldToScreenPoint(hero.position + hero.up * 0.75f * hero.localScale.y);
            if (p.z <= 0f || p.x < 0f || p.x > Screen.width || p.y < 0f || p.y > Screen.height) return false;
            gui = new Vector2(p.x, Screen.height - p.y);
            return true;
        }

        /// <summary>Where the camera is on its drift at <paramref name="seconds"/>, 0..1 (0 at the first view). Eases at both ends.</summary>
        public static float Drift(float seconds, float period) => 0.5f - 0.5f * Mathf.Cos(seconds / Mathf.Max(1f, period) * Mathf.PI * 2f);

        private void OnEnable()
        {
            Current = this;
            startedAt = Time.unscaledTime;
            if (hero != null)
            {
                heroHome = hero.position;
                heroTurn = hero.rotation;
                heroScale = hero.localScale;
            }
            cam = Camera.main;
            if (cam == null) return;
            follow = cam.GetComponent<ThirdPersonCamera>();
            if (follow != null)
            {
                followWas = follow.enabled;
                follow.enabled = false;
            }
            Place(0f);
        }

        private void OnDisable()
        {
            if (Current == this) Current = null;
            if (follow != null) follow.enabled = followWas;
        }

        private void LateUpdate()
        {
            if (cam == null) return;
            Place(Time.unscaledTime - startedAt);
        }

        private void Place(float t)
        {
            bool still = GameSettings.ReduceMotion;
            float k = still ? 0f : Drift(t, driftPeriod);
            Vector3 pos = Vector3.Lerp(cameraA, cameraB, k);
            Vector3 at = Vector3.Lerp(lookA, lookB, k);
            // A slow sway, as if carried on the air.
            if (!still) pos += new Vector3(Mathf.Sin(t * 0.37f) * 0.12f, Mathf.Sin(t * 0.53f + 1.1f) * 0.09f, 0f);
            cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(at - pos, Vector3.up));

            if (hero == null) return;
            // The virus bobs and rolls a little, as if paddling to stay put; with reduce motion it only breathes.
            float bob = still ? 0f : Mathf.Sin(t * 1.6f) * 0.12f;
            hero.SetPositionAndRotation(heroHome + Vector3.up * bob,
                heroTurn * Quaternion.Euler(still ? 0f : Mathf.Sin(t * 1.1f) * 6f, still ? 0f : Mathf.Sin(t * 0.7f) * 9f, still ? 0f : Mathf.Sin(t * 1.6f + 0.6f) * 4f));
            float breath = 1f + Mathf.Sin(t * 1.25f) * 0.015f;
            hero.localScale = heroScale * breath;
        }
    }
}
