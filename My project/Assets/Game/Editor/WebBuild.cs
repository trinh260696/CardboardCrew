using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CardboardCrew.EditorTools
{
    /// <summary>Web (WebGL) build of the sandbox, used to track download size (Plan 1, Task 10 step 5).</summary>
    public static class WebBuild
    {
        public const string OutputDir = "Builds/Web";

        [MenuItem("CardboardCrew/Build Web (Sandbox)")]
        public static void BuildSandbox()
        {
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.SetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget.WebGL, ManagedStrippingLevel.High);
            var options = new BuildPlayerOptions
            {
                scenes = new[] { SandboxSceneBuilder.ScenePath },
                locationPathName = OutputDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            long bytes = Directory.Exists(OutputDir)
                ? Directory.GetFiles(OutputDir, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length)
                : 0;
            Debug.Log($"[WebBuild] result={report.summary.result} totalBytes={bytes}");
            if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
