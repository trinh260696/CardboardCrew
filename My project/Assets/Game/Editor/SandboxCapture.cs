using System.IO;
using Spine.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CardboardCrew.EditorTools
{
    /// <summary>Renders the sandbox scene's main camera to Logs/sandbox.png (run in batch mode with graphics) for a visual check.</summary>
    public static class SandboxCapture
    {
        public static void Capture() => CaptureScene(SandboxSceneBuilder.ScenePath, "Logs/sandbox.png");

        /// <summary>Env var CAPTURE_LEVELS="1,5,9" renders Logs/levelNN.png for each level scene.</summary>
        public static void CaptureLevels()
        {
            foreach (var part in (System.Environment.GetEnvironmentVariable("CAPTURE_LEVELS") ?? "1").Split(','))
            {
                int n = int.Parse(part.Trim());
                CaptureScene(LevelSceneBuilder.ScenePath(n), $"Logs/level{n:00}.png");
            }
        }

        static void CaptureScene(string scenePath, string outPath)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            foreach (var s in Object.FindObjectsByType<SkeletonAnimation>(FindObjectsSortMode.None))
            {
                s.Initialize(true);
                s.LateUpdate();
            }
            var cam = Camera.main;
            var player = GameObject.Find("Player");
            if (player != null)
            {
                // Pull back a little so most of the map is in frame.
                cam.transform.position = player.transform.position + new Vector3(0f, 22f, -17f);
                cam.transform.LookAt(player.transform.position + new Vector3(0f, 0f, 8f));
            }
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            Directory.CreateDirectory("Logs");
            File.WriteAllBytes(outPath, tex.EncodeToPNG());
            cam.targetTexture = null;
            RenderTexture.active = null;
            Debug.Log("[SandboxCapture] wrote " + outPath);
        }
    }
}
