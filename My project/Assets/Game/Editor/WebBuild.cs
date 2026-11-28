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
            if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        /// <summary>
        /// Runs the CrazySDK Release builder (same as CrazySDK menu, Release Build) into Builds/CrazyGamesRelease.
        /// Called through reflection because the SDK editor code lives in the default editor assembly.
        /// </summary>
        [MenuItem("CardboardCrew/Build CrazyGames Release")]
        public static void BuildCrazyGamesRelease()
        {
            var builderType = FindType("CrazyGames.Builder");
            var optionsType = FindType("CrazyGames.AdditionalBuildOptions");
            if (builderType == null || optionsType == null)
            {
                Debug.LogError("[WebBuild] CrazySDK builder not found.");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }
            var options = Activator.CreateInstance(optionsType);
            optionsType.GetField("supportsMobile").SetValue(options, false);
            var builder = Activator.CreateInstance(builderType);
            builderType.GetMethod("DoReleaseBuild").Invoke(builder, new[] { options });

            long bytes = Directory.Exists(CrazyGamesOutputDir)
                ? Directory.GetFiles(CrazyGamesOutputDir, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length)
                : 0;
            Debug.Log($"[WebBuild] CrazyGames release totalBytes={bytes}");
            if (bytes == 0) EditorApplication.Exit(1);
        }

        static Type FindType(string name) =>
            AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name, false)).FirstOrDefault(t => t != null);
    }
}
