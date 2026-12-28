using System.Collections;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.World;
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
            // What taking an organ changes for good: skipping ahead to a later one switches these on.
            Zone.AlertGain = 1f;
            Zone.Calming = 1f;
            FoodChest.Worth = 1;
            ImmuneTarget.Quiet = 1f;
            Lysogenic.Species.SpeciesAbilities.SkillWait = 1f;
            BodySize.Everywhere = false;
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
