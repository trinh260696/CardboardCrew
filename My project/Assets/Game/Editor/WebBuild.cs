using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CardboardCrew.EditorTools
{
    /// <summary>
    /// Web (WebGL) builds used to track download size and to ship to CrazyGames.
    /// PlayerSettings changed for a build are restored afterwards, so the project files stay clean.
    /// </summary>
    public static class WebBuild
    {
        public const string OutputDir = "Builds/Web";
        public const string CrazyGamesOutputDir = "Builds/CrazyGamesRelease";

        [MenuItem("CardboardCrew/Build Web (all scenes)")]
        public static void BuildAll()
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0)
            {
                Debug.LogError("[WebBuild] No enabled scenes in Build Settings.");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }

            var target = NamedBuildTarget.WebGL;
            var oldCompression = PlayerSettings.WebGL.compressionFormat;
            var oldStripping = PlayerSettings.GetManagedStrippingLevel(target);
            BuildReport report;
            try
            {
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
                PlayerSettings.SetManagedStrippingLevel(target, ManagedStrippingLevel.High);
                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = OutputDir,
                    target = BuildTarget.WebGL,
                    options = BuildOptions.None,
                });
            }
            finally
            {
                PlayerSettings.WebGL.compressionFormat = oldCompression;
                PlayerSettings.SetManagedStrippingLevel(target, oldStripping);
            }

            long bytes = Directory.Exists(OutputDir)
                ? Directory.GetFiles(OutputDir, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length)
                : 0;
            Debug.Log($"[WebBuild] scenes={scenes.Length} result={report.summary.result} totalBytes={bytes}");
            if (report.summary.result != BuildResult.Succeeded && Application.isBatchMode) EditorApplication.Exit(1);
        }

        /// <summary>
        /// Runs the CrazySDK Release builder (same as CrazySDK menu, Release Build) into Builds/CrazyGamesRelease,
        /// with mobile support on (the SDK then also makes the limited-memory builds).
        /// Called through reflection because the SDK editor code lives in the default editor assembly.
        /// </summary>
        [MenuItem("CardboardCrew/Build CrazyGames Release")]
        public static void BuildCrazyGamesRelease()
        {
            var builderType = FindType("CrazyGames.Builder");
            var optionsType = FindType("CrazyGames.AdditionalBuildOptions");
            var doRelease = builderType?.GetMethod("DoReleaseBuild");
            var mobileField = optionsType?.GetField("supportsMobile");
            if (builderType == null) { Fail("type CrazyGames.Builder not found"); return; }
            if (optionsType == null) { Fail("type CrazyGames.AdditionalBuildOptions not found"); return; }
            if (doRelease == null) { Fail("method Builder.DoReleaseBuild not found"); return; }
            if (mobileField == null) { Fail("field AdditionalBuildOptions.supportsMobile not found"); return; }

            // The SDK builder swallows failures, so start from a clean folder and verify fresh output afterwards.
            if (Directory.Exists(CrazyGamesOutputDir)) Directory.Delete(CrazyGamesOutputDir, true);
            var start = DateTime.UtcNow.AddSeconds(-1);

            var options = Activator.CreateInstance(optionsType);
            mobileField.SetValue(options, true);
            doRelease.Invoke(Activator.CreateInstance(builderType), new[] { options });

            string error = VerifyFreshOutput(CrazyGamesOutputDir, start);
            if (error != null) { Fail(error); return; }
            long bytes = Directory.GetFiles(CrazyGamesOutputDir, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length);
            Debug.Log($"[WebBuild] CrazyGames release totalBytes={bytes}");
        }

        static string VerifyFreshOutput(string dir, DateTime notOlderThanUtc)
        {
            var index = Path.Combine(dir, "index.html");
            if (!File.Exists(index) || File.GetLastWriteTimeUtc(index) < notOlderThanUtc) return "index.html missing or stale";
            var buildDir = Path.Combine(dir, "Build");
            if (!Directory.Exists(buildDir)) return "Build folder missing";
            var files = Directory.GetFiles(buildDir);
            bool Fresh(string suffix) => files.Any(f => f.EndsWith(suffix) && File.GetLastWriteTimeUtc(f) >= notOlderThanUtc);
            if (!Fresh(".wasm.br")) return "no fresh .wasm.br";
            if (!Fresh(".data.br")) return "no fresh .data.br";
            return null;
        }

        static void Fail(string message)
        {
            Debug.LogError("[WebBuild] CrazyGames release failed: " + message);
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }

        static Type FindType(string name) =>
            AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name, false)).FirstOrDefault(t => t != null);
    }
}
