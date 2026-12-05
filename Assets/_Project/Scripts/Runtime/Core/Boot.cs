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
        [SerializeField] private string firstScene = "Sandbox";

        private void Start()
        {
            Application.targetFrameRate = 60;
            SceneManager.LoadSceneAsync(firstScene, LoadSceneMode.Single);
        }
    }
}
