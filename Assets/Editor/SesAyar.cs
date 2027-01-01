using UnityEditor;
using UnityEngine;

/// <summary>Resources/Ses ice aktarma ayari: kisa sesler ADPCM/hazir, uzun ortam sesleri bellekte sikistirilmis.</summary>
public class SesAyar : AssetPostprocessor
{
    void OnPreprocessAudio()
    {
        if (!assetPath.Contains("/Resources/Ses/")) return;
        AudioImporter a = (AudioImporter)assetImporter;
        string n = System.IO.Path.GetFileName(assetPath);
        a.forceToMono = true;
        a.loadInBackground = true;
        AudioImporterSampleSettings s = a.defaultSampleSettings;
        bool uzun = n.StartsWith("uzun_");
        s.loadType = uzun ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
        s.compressionFormat = AudioCompressionFormat.Vorbis;
        s.quality = 0.7f;
        s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
        s.preloadAudioData = false;
        a.defaultSampleSettings = s;
    }
}
