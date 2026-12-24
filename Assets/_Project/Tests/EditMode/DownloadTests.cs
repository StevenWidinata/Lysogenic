using System.IO;
using NUnit.Framework;
using UnityEditor;

namespace Lysogenic.Tests
{
    /// <summary>Phase 23.2: nothing goes into the browser build at Unity's own, much larger, import defaults.</summary>
    public sealed class DownloadTests
    {
        [Test]
        public void EverySoundIsCompressed()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Project/Resources/Audio" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (AudioImporter)AssetImporter.GetAtPath(path);
                Assert.That(importer.defaultSampleSettings.quality, Is.LessThanOrEqualTo(0.7f), $"{path}: lower its Quality in the Inspector");
            }
        }

        [Test]
        public void EveryModelIsCompressed()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/_Project/Art" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is not ModelImporter importer) continue;
                Assert.That(importer.meshCompression, Is.Not.EqualTo(ModelImporterMeshCompression.Off), $"{path}: set its Mesh Compression in the Inspector");
            }
        }

        [Test]
        public void TheLoadingPageHasEverythingItAsksFor()
        {
            const string page = "Assets/WebGLTemplates/Lysogenic/";
            string html = File.ReadAllText(page + "index.html");
            foreach (string f in new[] { "grandstander.woff2", "atkinson.woff2", "gochi.woff2", "icon.svg" })
            {
                Assert.That(html, Does.Contain("loading/" + f));
                Assert.That(File.Exists(page + "loading/" + f), Is.True, f);
            }
            // The title's signal (Runtime/Core/Web/WebPage.jslib) has to find its other end.
            Assert.That(html, Does.Contain("window.lysogenicReady"));
        }
    }
}
