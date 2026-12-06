using System.Collections;
using UnityEngine.SceneManagement;

namespace Lysogenic.Tests
{
    /// <summary>
    /// Leaves nothing behind after a test that loads the real game: an empty scene stays, every other one is unloaded,
    /// so the next test's hand-built rooms don't share the world with a zone left over from this one.
    /// </summary>
    public static class SceneReset
    {
        public static IEnumerator ToEmpty()
        {
            Scene empty = SceneManager.CreateScene("Empty " + System.Guid.NewGuid().ToString("N"));
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (s != empty && s.isLoaded) yield return SceneManager.UnloadSceneAsync(s);
            }
        }
    }
}
