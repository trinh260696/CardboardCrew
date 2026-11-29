using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CardboardCrew.Tests.EditMode
{
    /// <summary>
    /// Regression net for build-size work (removing packages / engine modules):
    /// every shipped scene must open with no missing (null) components.
    /// </summary>
    public class ShippedScenesTests
    {
        static IEnumerable<string> ShippedScenes()
        {
            yield return "Assets/Game/Scenes/Boot.unity";
            yield return "Assets/Game/Scenes/Menu.unity";
            for (int i = 1; i <= 10; i++) yield return $"Assets/Game/Scenes/Levels/Level{i:00}.unity";
        }

        [Test]
        public void AllShippedScenes_HaveNoMissingScripts()
        {
            var problems = new List<string>();
            foreach (var path in ShippedScenes())
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                Assert.IsTrue(scene.IsValid(), "cannot open " + path);
                foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    int missing = t.GetComponents<Component>().Count(c => c == null);
                    if (missing > 0) problems.Add($"{path}: {GetPath(t)} has {missing} missing component(s)");
                }
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        static string GetPath(Transform t) => t.parent == null ? t.name : GetPath(t.parent) + "/" + t.name;
    }
}
