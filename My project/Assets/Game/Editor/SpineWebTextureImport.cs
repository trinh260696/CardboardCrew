using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CardboardCrew.EditorTools
{
    /// <summary>
    /// Web import overrides for the Spine atlas PNGs in Assets/MyAsset (approved by the user in Plan 4, Task 6):
    /// WebGL max size 1024 and default (automatic) compression, so the CrazyGames release gets DXT on desktop and ASTC on mobile.
    /// Only the .meta import settings change; the PNG files are untouched.
    /// Spine stays correct because atlas regions are read as UVs normalised by the page size written in each .atlas.txt,
    /// not by the imported texture size.
    /// </summary>
    public static class SpineWebTextureImport
    {
        public const string Root = "Assets/MyAsset";
        public const string WebPlatform = "WebGL";
        public const int WebMaxSize = 1024;

        public static IEnumerable<string> SpinePngPaths() =>
            AssetDatabase.FindAssets("t:Texture2D", new[] { Root })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase))
                .Distinct()
                .OrderBy(p => p);

        public static bool HasWebOverride(TextureImporter importer)
        {
            var s = importer.GetPlatformTextureSettings(WebPlatform);
            return s.overridden && s.maxTextureSize == WebMaxSize && s.format == TextureImporterFormat.Automatic
                   && s.textureCompression == TextureImporterCompression.Compressed && !s.crunchedCompression;
        }

        [MenuItem("CardboardCrew/Apply Spine Web Texture Overrides")]
        public static void Apply()
        {
            int changed = 0, total = 0;
            foreach (var path in SpinePngPaths())
            {
                total++;
                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer) || HasWebOverride(importer)) continue;
                var s = importer.GetPlatformTextureSettings(WebPlatform);
                s.overridden = true;
                s.maxTextureSize = WebMaxSize;
                s.format = TextureImporterFormat.Automatic;
                s.textureCompression = TextureImporterCompression.Compressed;
                s.crunchedCompression = false;
                importer.SetPlatformTextureSettings(s);
                importer.SaveAndReimport();
                changed++;
            }
            Debug.Log($"[SpineWebTextureImport] {changed} of {total} Spine PNGs updated (WebGL max {WebMaxSize}, compressed)");
        }
    }
}
