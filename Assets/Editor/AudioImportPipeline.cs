using UnityEditor;
using UnityEngine;

namespace Studio.Editor
{
    /// <summary>
    /// Configures audio clips in Assets/Audio/ and Assets/Resources/Audio/ for mobile & WebGL:
    /// forces Mono, DecompressOnLoad for short SFX, CompressedInMemory for ambient loops.
    /// </summary>
    public class AudioImportPipeline : AssetPostprocessor
    {
        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/Audio/") && !assetPath.StartsWith("Assets/Resources/Audio/"))
            {
                return;
            }

            var importer = (AudioImporter)assetImporter;
            importer.forceToMono = true;
            importer.loadInBackground = false;

            bool isAmbient = assetPath.Contains("amb_");
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = isAmbient ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = isAmbient ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            settings.quality = 0.7f;
            importer.defaultSampleSettings = settings;
        }
    }
}
