using UnityEditor;
using UnityEngine;

namespace MemoryShop.EditorTools
{
    /// <summary>
    /// Import settings for files in Assets/Resources/Audio: long music tracks (music_*) stream from disk
    /// (Vorbis, no big decompressed copy in memory, loaded in the background); short sound effects (sfx_*) are mono PCM, decompressed for instant play.
    /// </summary>
    public sealed class GckAudioImporter : AssetPostprocessor
    {
        public override uint GetVersion() => 3; // bump to re-import every clip after a settings change

        void OnPreprocessAudio()
        {
            string path = assetPath.Replace('\\', '/');
            if (!path.Contains("/Resources/Audio/")) return;
            var importer = (AudioImporter)assetImporter;
            var settings = importer.defaultSampleSettings;
            string file = System.IO.Path.GetFileName(path);
            if (file.StartsWith("music_"))
            {
                settings.loadType = AudioClipLoadType.Streaming;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = .6f;
                importer.loadInBackground = true;
            }
            else
            {
                // Short SFX (2026-12-08 mobile pass): decompressed in memory for zero-latency play, PCM (ADPCM added an
                // audible hiss on the tonal blips; all 20 clips are only ~0.5 MB as PCM), mono (phone speakers), 32 kHz,
                // preloaded so the first tap is never late.
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.PCM;
                settings.sampleRateSetting = AudioSampleRateSetting.OverrideSampleRate;
                settings.sampleRateOverride = 32000;
                settings.preloadAudioData = true;
                importer.forceToMono = true;
                importer.loadInBackground = false;
            }
            importer.defaultSampleSettings = settings;
        }
    }
}
