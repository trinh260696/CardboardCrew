using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CardboardCrew.EditorTools
{
    /// <summary>Import settings for the UI sprite set in Assets/UI (sprite, no mipmaps, 9-slice borders). Only touches .meta files, never the PNGs.</summary>
    public static class UiImportSetup
    {
        public const string UiDir = "Assets/UI";

        /// <summary>File name without extension to border in pixels (left, bottom, right, top). Sprites not listed have no border.</summary>
        public static readonly IReadOnlyDictionary<string, Vector4> Borders = new Dictionary<string, Vector4>
        {
            { "Popup", new Vector4(60, 60, 60, 60) },
            { "Tittle_Box", new Vector4(60, 0, 60, 0) },
            { "bt_5", new Vector4(40, 40, 40, 40) },
            { "bt_6", new Vector4(40, 40, 40, 40) },
            { "bt_7", new Vector4(40, 40, 40, 40) },
            { "bt_8", new Vector4(40, 40, 40, 40) },
            { "Bt_cancel", new Vector4(40, 40, 40, 40) },
            { "text_box1", new Vector4(60, 0, 60, 0) },
            { "text_box2", new Vector4(46, 0, 46, 0) },
        };

        [MenuItem("CardboardCrew/Apply UI Import Settings")]
        public static void Apply()
        {
            int changed = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { UiDir }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".png") || !(AssetImporter.GetAtPath(path) is TextureImporter importer)) continue;
                var border = Borders.TryGetValue(System.IO.Path.GetFileNameWithoutExtension(path), out var b) ? b : Vector4.zero;
                bool dirty = importer.textureType != TextureImporterType.Sprite ||
                             importer.spriteImportMode != SpriteImportMode.Single ||
                             importer.mipmapEnabled ||
                             importer.filterMode != FilterMode.Bilinear ||
                             !importer.alphaIsTransparency ||
                             importer.spriteBorder != border;
                if (!dirty) continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.alphaIsTransparency = true;
                importer.spriteBorder = border;
                importer.SaveAndReimport();
                changed++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[UiImportSetup] Updated {changed} UI sprite import settings.");
        }
    }
}
