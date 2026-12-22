using System.Linq;
using Lysogenic.Game;
using NUnit.Framework;
using UnityEditor;

namespace Lysogenic.Tests
{
    /// <summary>Phase 22.3: the title's backdrop is built and in the game, and its camera drifts gently.</summary>
    public sealed class TitleTests
    {
        [Test]
        public void TheTitleBackdropIsInTheBuild()
        {
            Assert.That(EditorBuildSettings.scenes.Any(s => s.enabled && s.path.EndsWith("/Title.unity")), Is.True);
            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/_Project/Scenes/Title.unity"), Is.Not.Null);
        }

        [Test]
        public void TheCameraDriftsOutAndBackSmoothly()
        {
            Assert.That(TitleBackdrop.Drift(0f, 40f), Is.EqualTo(0f).Within(1e-5f), "starts at the first view");
            Assert.That(TitleBackdrop.Drift(20f, 40f), Is.EqualTo(1f).Within(1e-5f), "the second view half way");
            Assert.That(TitleBackdrop.Drift(40f, 40f), Is.EqualTo(0f).Within(1e-5f), "and back");
            // Eased: it barely moves at the ends.
            Assert.That(TitleBackdrop.Drift(1f, 40f), Is.LessThan(0.01f));
        }
    }
}
