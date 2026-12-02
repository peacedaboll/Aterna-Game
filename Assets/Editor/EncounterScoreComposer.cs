using UnityEditor;
using UnityEngine;
// Compatibility entry point for existing authoring commands. Rejected synthesis is retired.
public static class EncounterScoreComposer
{
    public static void Compose()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        foreach(string path in new[]{"Assets/Resources/Audio/Music/VesperDuel.ogg","Assets/Resources/Audio/Music/NamelessHour.mp3"}){
            var importer=AssetImporter.GetAtPath(path) as AudioImporter;if(!importer)throw new System.Exception("Missing licensed music: "+path);
            var settings=importer.defaultSampleSettings;settings.loadType=AudioClipLoadType.Streaming;settings.compressionFormat=AudioCompressionFormat.Vorbis;settings.quality=.85f;importer.defaultSampleSettings=settings;importer.forceToMono=false;importer.SaveAndReimport();
        }
    }
}