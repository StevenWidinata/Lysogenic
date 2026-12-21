using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lysogenic.Core
{
    /// <summary>
    /// Lives in the Boot scene (build index 0). Sets up anything global, then loads the first playable scene.
    /// Later phases hang save loading, settings and the zone loader off this.
    /// </summary>
    public sealed class Boot : MonoBehaviour
    {
        [SerializeField] private string firstScene = "Game";

        private void Start()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            // In the browser, -1 hands the frame pacing to requestAnimationFrame. A number makes Unity time frames
            // with setTimeout instead, which came out uneven in Phase 20.6's check (frames of 15 to 25 ms on the title).
            Application.targetFrameRate = -1;
#else
            Application.targetFrameRate = 60;
#endif
            SceneManager.LoadSceneAsync(firstScene, LoadSceneMode.Single);
        }
    }
}
