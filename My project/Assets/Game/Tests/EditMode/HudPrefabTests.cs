using System.IO;
using CardboardCrew.EditorTools;
using CardboardCrew.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CardboardCrew.Tests.EditMode
{
    /// <summary>
    /// The HUD (and the EventSystem) live in one shared prefab: every level holds an unmodified instance of it, so an edit
    /// to the prefab reaches all levels, and rebuilding the scenes never overwrites the prefab.
    /// </summary>
    public class HudPrefabTests
    {
        SceneSetup[] _sceneSetup;

        [SetUp]
        public void SaveScenes() => _sceneSetup = EditorSceneManager.GetSceneManagerSetup();

        [TearDown]
        public void RestoreScenes()
        {
            if (_sceneSetup != null && _sceneSetup.Length > 0 && System.Array.TrueForAll(_sceneSetup, s => !string.IsNullOrEmpty(s.path)))
                EditorSceneManager.RestoreSceneManagerSetup(_sceneSetup);
            else
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        static GameObject Load(string path) => AssetDatabase.LoadAssetAtPath<GameObject>(path);

        [Test]
        public void HudPrefab_HoldsTheWholeHud()
        {
            var prefab = Load(LevelSceneKit.HudPrefabPath);
            Assert.IsNotNull(prefab, LevelSceneKit.HudPrefabPath);
            Assert.IsNotNull(prefab.GetComponent<Canvas>());
            Assert.IsNotNull(prefab.GetComponent<Hud>());
            Assert.IsNotNull(prefab.GetComponent<ResultPanel>());
            Assert.IsNotNull(prefab.GetComponent<TutorialHand>());
            Assert.IsNotNull(prefab.GetComponentInChildren<BoosterBar>(true));
        }

        [Test]
        public void EventSystemPrefab_Exists()
        {
            var prefab = Load(LevelSceneKit.EventSystemPrefabPath);
            Assert.IsNotNull(prefab, LevelSceneKit.EventSystemPrefabPath);
            Assert.IsNotNull(prefab.GetComponent<EventSystem>());
        }

        static void AssertUnmodifiedInstance<T>(string prefabPath, string scene) where T : Component
        {
            var found = Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.AreEqual(1, found.Length, typeof(T).Name + " count in " + scene);
            var go = found[0].gameObject;
            Assert.IsTrue(PrefabUtility.IsOutermostPrefabInstanceRoot(go), go.name + " is a prefab instance in " + scene);
            Assert.AreEqual(prefabPath, PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go), scene);
            Assert.IsFalse(PrefabUtility.HasPrefabInstanceAnyOverrides(go, false), go.name + " has overrides in " + scene);
        }

        [Test]
        public void EachLevel_UsesTheSharedPrefabs([NUnit.Framework.Range(1, 10)] int n)
        {
            var scene = $"Assets/Game/Scenes/Levels/Level{n:00}.unity";
            EditorSceneManager.OpenScene(scene, OpenSceneMode.Single);
            AssertUnmodifiedInstance<Hud>(LevelSceneKit.HudPrefabPath, scene);
            AssertUnmodifiedInstance<EventSystem>(LevelSceneKit.EventSystemPrefabPath, scene);
        }

        [Test]
        public void Sandbox_UsesTheSharedHud()
        {
            EditorSceneManager.OpenScene(SandboxSceneBuilder.ScenePath, OpenSceneMode.Single);
            AssertUnmodifiedInstance<Hud>(LevelSceneKit.HudPrefabPath, SandboxSceneBuilder.ScenePath);
        }

        [Test]
        public void PlacingTheHud_DoesNotRewriteThePrefab()
        {
            string before = File.ReadAllText(LevelSceneKit.HudPrefabPath);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var hud = LevelSceneKit.BuildHud();
            Assert.AreEqual(LevelSceneKit.HudPrefabPath, PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(hud));
            Assert.AreEqual(before, File.ReadAllText(LevelSceneKit.HudPrefabPath));
        }
    }
}
