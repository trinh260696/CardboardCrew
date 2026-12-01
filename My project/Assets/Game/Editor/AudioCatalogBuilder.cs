using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using CardboardCrew.Game;
using UnityEditor;
using UnityEngine;

namespace CardboardCrew.EditorTools
{
    /// <summary>Builds Assets/Game/Data/Audio/AudioCatalog.asset from the files in Assets/Audio (spec section 8 table).</summary>
    public static class AudioCatalogBuilder
    {
        public const string CatalogPath = "Assets/Game/Data/Audio/AudioCatalog.asset";

        static readonly (string folder, string[] files)[] Voices =
        {
            ("char_1", new[] { "Voice_Player" }),
            ("Char_2", new[] { "Voice_char2_1", "Voice_char2_2" }),
            ("Char_3", new[] { "Voice_char3" }),
            ("Char_4", new[] { "Voice_char4_1", "Voice_char4_2", "Voice_char4_3", "Voice_char4_4" }),
            ("Char_5", new[] { "Voice_char5_1", "Voice_char5_2", "Voice_char5_3", "Voice_char5_4" }),
            ("Enemy_2", new[] { "Giọng Enemy_2 Enemy_4" }),
            ("Enemy_4", new[] { "Giọng Enemy_2 Enemy_4" }),
            ("Enemy_3", new[] { "Giọng Enemy_3_5" }),
            ("Enemy_5", new[] { "Giọng Enemy_3_5" }),
            ("Mad_King", new[] { "Giọng Mad King" }),
        };

        static readonly (AudioEvent e, string file)[] Events =
        {
            (AudioEvent.MonsterStunned, "fx_Quái bị choáng"),
            (AudioEvent.TrapClampHit, "Enemy dính bẫy kẹp"),
            (AudioEvent.TrapClampClose, "sfx_bẫy đóng"),
            (AudioEvent.BombExplode, "sfx_bom nổ"),
            (AudioEvent.Win, "fx_thắng"),
            (AudioEvent.Lose, "fx_thua"),
            (AudioEvent.MusicMenu, "music_menu"),
            (AudioEvent.MusicLevel, "music_level"),
        };

        [MenuItem("CardboardCrew/Build Audio Catalog")]
        public static void Build()
        {
            // Index the folder by normalized clip name so composed / decomposed diacritics both match.
            var clips = new Dictionary<string, AudioClip>();
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { AudioImportSetup.AudioDir }))
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid));
                if (clip != null) clips[Key(clip.name)] = clip;
            }

            AudioClip Find(string name)
            {
                if (clips.TryGetValue(Key(name), out var c)) return c;
                Debug.LogWarning("[AudioCatalogBuilder] Missing clip: " + name);
                return null;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(CatalogPath));
            var catalog = AssetDatabase.LoadAssetAtPath<AudioCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<AudioCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            catalog.Voices = Voices.Select(v => new AudioCatalog.VoiceEntry
            {
                Folder = v.folder,
                Clips = v.files.Select(Find).Where(c => c != null).ToArray(),
            }).ToList();
            catalog.Events = Events.Select(x => new AudioCatalog.EventEntry
            {
                Event = x.e,
                Clips = new[] { Find(x.file) }.Where(c => c != null).ToArray(),
            }).ToList();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log($"[AudioCatalogBuilder] Catalog: {catalog.Voices.Count} voices, {catalog.Events.Count} events.");
        }

        static string Key(string s) => s.Normalize(NormalizationForm.FormC);
    }
}
