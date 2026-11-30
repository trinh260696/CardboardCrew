using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CardboardCrew.EditorTools
{
    /// <summary>
    /// Reads the latest BuildReport (Library/LastBuild.buildreport) and writes the biggest assets
    /// and per-type totals to docs/superpowers/plans/build-size-breakdown.md.
    /// Sizes come from the packed (uncompressed) data file; the release folder sizes (.br) are listed too.
    /// Note: a CrazyGames release with mobile support runs several player builds; the latest report is the last one.
    /// </summary>
    public static class BuildSizeReport
    {
        public const string OutputPath = "docs/superpowers/plans/build-size-breakdown.md";
        const int TopCount = 30;

        [MenuItem("CardboardCrew/Write Build Size Report")]
        public static void WriteLatest()
        {
            var report = BuildReport.GetLatestReport();
            if (report == null)
            {
                Debug.LogError("[BuildSizeReport] no build report found (Library/LastBuild.buildreport)");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }
            Write(report, WebBuild.CrazyGamesOutputDir);
        }

        public static void Write(BuildReport report, string outputDir)
        {
            var entries = report.packedAssets
                .SelectMany(p => p.contents)
                .GroupBy(c => string.IsNullOrEmpty(c.sourceAssetPath) ? "(built-in / generated)" : c.sourceAssetPath)
                .Select(g => new Entry
                {
                    Path = g.Key,
                    Bytes = g.Sum(c => (long)c.packedSize),
                    Type = Category(g.First().type, g.Key),
                })
                .OrderByDescending(e => e.Bytes)
                .ToList();

            var sb = new StringBuilder();
            sb.AppendLine("# Build size breakdown");
            sb.AppendLine();
            sb.AppendLine($"Generated {DateTime.Now:yyyy-MM-dd HH:mm} by `BuildSizeReport.WriteLatest` from the latest BuildReport " +
                          $"(platform {report.summary.platform}, result {report.summary.result}, output `{report.summary.outputPath}`).");
            sb.AppendLine("Asset sizes are uncompressed bytes inside the data file (before Brotli); the type of the last player build of a release run " +
                          "decides the texture format (the CrazyGames mobile release builds ASTC first, DXT last).");
            sb.AppendLine();

            sb.AppendLine("## Totals by type (data file, uncompressed)");
            sb.AppendLine();
            sb.AppendLine("| Type | Size | Assets |");
            sb.AppendLine("|---|---:|---:|");
            foreach (var g in entries.GroupBy(e => e.Type).OrderByDescending(g => g.Sum(e => e.Bytes)))
                sb.AppendLine($"| {g.Key} | {Mb(g.Sum(e => e.Bytes))} | {g.Count()} |");
            sb.AppendLine($"| **All** | **{Mb(entries.Sum(e => e.Bytes))}** | {entries.Count} |");
            sb.AppendLine();

            sb.AppendLine($"## Top {TopCount} assets");
            sb.AppendLine();
            sb.AppendLine("| # | Asset | Type | Size |");
            sb.AppendLine("|---:|---|---|---:|");
            int i = 0;
            foreach (var e in entries.Take(TopCount))
                sb.AppendLine($"| {++i} | `{e.Path}` | {e.Type} | {Mb(e.Bytes)} |");
            sb.AppendLine();

            var buildDir = Path.Combine(outputDir, "Build");
            if (Directory.Exists(buildDir))
            {
                sb.AppendLine($"## Output files (`{outputDir}/Build`, Brotli)");
                sb.AppendLine();
                sb.AppendLine("| File | Kind | Size |");
                sb.AppendLine("|---|---|---:|");
                foreach (var f in Directory.GetFiles(buildDir).Select(f => new FileInfo(f)).OrderByDescending(f => f.Length))
                    sb.AppendLine($"| `{f.Name}` | {FileKind(f.Name)} | {Mb(f.Length)} |");
                sb.AppendLine();
            }

            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
            File.WriteAllText(OutputPath, sb.ToString());
            Debug.Log($"[BuildSizeReport] wrote {OutputPath}: {entries.Count} assets, {Mb(entries.Sum(e => e.Bytes))} packed");
        }

        static string FileKind(string name)
        {
            if (name.EndsWith(".wasm.br")) return name.StartsWith("max_") ? "code (wasm, low-memory variant)" : "code (wasm)";
            if (name.EndsWith(".data.br")) return name.StartsWith("astc_") ? "data (ASTC, mobile)" : "data (DXT, desktop)";
            if (name.EndsWith(".framework.js.br")) return "framework js";
            if (name.EndsWith(".loader.js")) return "loader js";
            return "other";
        }

        static string Category(Type t, string path)
        {
            if (t == null) return "Other";
            if (typeof(Texture).IsAssignableFrom(t) || t == typeof(Sprite)) return "Texture";
            if (t == typeof(Mesh)) return "Mesh";
            if (t == typeof(AudioClip)) return "Audio";
            if (t == typeof(Shader) || t.Name == "ShaderVariantCollection") return "Shader";
            if (t == typeof(MonoScript) || t.Name == "MonoScript") return "Script";
            if (t == typeof(Font) || t.Name == "TMP_FontAsset") return "Font";
            if (t == typeof(Material)) return "Material";
            if (t == typeof(TextAsset)) return "TextAsset";
            if (t == typeof(AnimationClip)) return "Animation";
            if (path.EndsWith(".unity")) return "Scene";
            return "Other (" + t.Name + ")";
        }

        static string Mb(long bytes) => (bytes / 1000000.0).ToString("0.00", CultureInfo.InvariantCulture) + " MB"; // decimal MB, same unit as build-size-log.md

        struct Entry
        {
            public string Path;
            public long Bytes;
            public string Type;
        }
    }
}
