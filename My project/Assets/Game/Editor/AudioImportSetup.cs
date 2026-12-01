using UnityEditor;
using UnityEngine;

namespace CardboardCrew.EditorTools
{
    /// <summary>Compact web-friendly import settings for every clip in Assets/Audio. Only touches .meta import settings.</summary>
    public static class AudioImportSetup
    {
        public const string AudioDir = "Assets/Audio";
        public const string MusicDir = "Assets/Audio/Music";

        [MenuItem("CardboardCrew/Apply Audio Import Settings")]
        public static void Apply()
        {
            int changed = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { AudioDir }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is AudioImporter importer)) continue;
                var s = importer.defaultSampleSettings;
                bool music = path.StartsWith(MusicDir + "/");
                bool dirty = (music && !importer.loadInBackground) ||
                             !importer.forceToMono ||
                             s.loadType != AudioClipLoadType.CompressedInMemory ||
                             s.compressionFormat != AudioCompressionFormat.Vorbis ||
                             !Mathf.Approximately(s.quality, 0.5f);
                if (!dirty) continue;
                importer.forceToMono = true;
                if (music) importer.loadInBackground = true;
                s.loadType = AudioClipLoadType.CompressedInMemory;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.5f;
                importer.defaultSampleSettings = s;
                importer.SaveAndReimport();
                changed++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[AudioImportSetup] Updated {changed} clip import settings.");
        }
    }
}
