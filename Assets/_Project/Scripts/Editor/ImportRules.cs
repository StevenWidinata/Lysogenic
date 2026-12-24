using UnityEditor;

namespace Lysogenic.EditorTools
{
    /// <summary>
    /// How a new sound or model is imported (Phase 23.2), so the browser build stays inside its download budget. Unity's
    /// own defaults are 100% quality sound and uncompressed meshes. Only for files Unity hasn't seen before: change one in
    /// the Inspector and it stays changed.
    /// </summary>
    public sealed class ImportRules : AssetPostprocessor
    {
        public const string Sounds = "Assets/_Project/Resources/Audio/", Models = "Assets/_Project/Art/";
        /// <summary>
        /// Browser sound is AAC, and Windows' encoder has four steps, whatever the slider says: 192 kbps from 1, 160 from
        /// 0.7, 128 from 0.5 and 96 from 0.2. 96 is plenty for one channel, but some sounds clip or stop looping cleanly
        /// there: if the sound tests complain about a new one, give it the next step up in the Inspector.
        /// (Unity takes no separate setting for the web. A desktop build is Vorbis, so give Standalone its own then.)
        /// </summary>
        public const float SoundQuality = 0.2f;
        public const ModelImporterMeshCompression MeshCompression = ModelImporterMeshCompression.Medium;

        private void OnPreprocessAudio()
        {
            if (!assetImporter.importSettingsMissing || !assetPath.StartsWith(Sounds)) return;
            var importer = (AudioImporter)assetImporter;
            AudioImporterSampleSettings s = importer.defaultSampleSettings;
            s.quality = SoundQuality;
            importer.defaultSampleSettings = s;
        }

        private void OnPreprocessModel()
        {
            if (!assetImporter.importSettingsMissing || !assetPath.StartsWith(Models)) return;
            ((ModelImporter)assetImporter).meshCompression = MeshCompression;
        }
    }
}
