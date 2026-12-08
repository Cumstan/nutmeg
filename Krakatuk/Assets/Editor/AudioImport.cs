using UnityEditor;
using UnityEngine;

/// <summary>Import rules for Resources/Audio: music streams compressed, short effects decompress on load.</summary>
public sealed class AudioImport : AssetPostprocessor
{
    void OnPreprocessAudio()
    {
        if (!assetPath.Contains("/Resources/Audio/")) return;
        var importer = (AudioImporter)assetImporter;
        importer.forceToMono = true;
        bool music = System.IO.Path.GetFileName(assetPath).StartsWith("music_");
        var s = importer.defaultSampleSettings;
        s.loadType = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
        s.compressionFormat = AudioCompressionFormat.Vorbis;
        s.quality = music ? 0.6f : 0.8f;
        importer.defaultSampleSettings = s;
    }
}
