using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace CardboardCrew.EditorTools
{
    /// <summary>One-off project configuration steps that are easier to do from code than by hand.</summary>
    public static class ProjectSetup
    {
        const string PipelineAssetPath = "Assets/Settings/UniversalRP.asset";
        const string RendererPath = "Assets/Settings/UniversalRenderer.asset";

        /// <summary>Makes the project's URP asset use a 3D Universal Renderer (the game world is 3D).</summary>
        [MenuItem("CardboardCrew/Setup/Use Universal Renderer")]
        public static void UseUniversalRenderer()
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelineAssetPath);
            if (pipeline == null) { Debug.LogError($"Missing {PipelineAssetPath}"); return; }

            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (renderer == null) renderer = CreateRenderer();

            var so = new SerializedObject(pipeline);
            var list = so.FindProperty("m_RendererDataList");
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == renderer) { list.DeleteArrayElementAtIndex(i); break; }
            list.InsertArrayElementAtIndex(0);
            list.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
            so.FindProperty("m_DefaultRendererIndex").intValue = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);
            AssetDatabase.SaveAssets();
            Debug.Log("[ProjectSetup] UniversalRP now uses UniversalRenderer as default renderer.");
        }

        static UniversalRendererData CreateRenderer()
        {
            // URP's own factory fills in default resources (post-process data etc.); it is internal, so use reflection.
            var factory = typeof(UniversalRenderPipelineAsset).GetMethod("CreateRendererAsset",
                BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (factory != null)
            {
                var args = new object[factory.GetParameters().Length];
                args[0] = RendererPath.Replace("Renderer.asset", ".asset");
                args[1] = RendererType.UniversalRenderer;
                for (int i = 2; i < args.Length; i++) args[i] = factory.GetParameters()[i].DefaultValue;
                if (args.Length > 2) args[2] = false; // relativePath
                if (factory.Invoke(null, args) is UniversalRendererData created)
                {
                    var createdPath = AssetDatabase.GetAssetPath(created);
                    if (createdPath != RendererPath) AssetDatabase.MoveAsset(createdPath, RendererPath);
                    return created;
                }
            }
            var data = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(data, RendererPath);
            return data;
        }
    }
}
