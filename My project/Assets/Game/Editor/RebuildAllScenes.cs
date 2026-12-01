using UnityEditor;

namespace CardboardCrew.EditorTools
{
    /// <summary>Rebuilds every generated scene in the order they depend on each other (Sandbox, levels, then Boot/Menu and Build Settings).</summary>
    public static class RebuildAllScenes
    {
        [MenuItem("CardboardCrew/Rebuild All Scenes")]
        public static void Run()
        {
            UiImportSetup.Apply();
            AudioImportSetup.Apply();
            AudioCatalogBuilder.Build();
            SandboxSceneBuilder.Build();
            LevelSceneBuilder.BuildAll();
            FlowSceneBuilder.Build(); // last: it owns the Build Settings order
        }
    }
}
