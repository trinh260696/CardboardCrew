using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CardboardCrew.Game;
using NUnit.Framework;
using Spine.Unity;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CardboardCrew.Tests.PlayMode
{
    /// <summary>
    /// Regression for "a wall hides part of the player": characters stand upright, so their sprite never leans back
    /// (in depth) into a wall behind them, while still looking as tall on screen as their configured height.
    /// </summary>
    public class CharacterUprightTests
    {
        sealed class MemKv : IKeyValueStore
        {
            readonly Dictionary<string, string> _d = new Dictionary<string, string>();
            public bool HasKey(string k) => _d.ContainsKey(k);
            public string GetString(string k, string fallback) => _d.TryGetValue(k, out var v) ? v : fallback;
            public void SetString(string k, string v) => _d[k] = v;
            public void DeleteKey(string k) => _d.Remove(k);
        }

        sealed class MemoryStore : IBoosterStore
        {
            public string Data = "";
            public string Load() => Data;
            public void Save(string data) => Data = data;
        }

        [SetUp]
        public void Setup()
        {
            Time.timeScale = 1f;
            Platform.Installer = null;
            AdService.ResetForTests();
            Platform.ResetForTests();
            SaveService.ResetForTests();
            GameFlow.ResetForTests();
            ((LocalPlatform)Platform.Current).Store = new MemKv(); // never touch real PlayerPrefs
            BoosterController.Store = new MemoryStore();
        }

        [UnityTearDown]
        public IEnumerator Teardown()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            AdService.ResetForTests();
            MusicPlayer.ResetForTests();
            // Leave an empty scene behind, not "Level01": later tests wait for the active scene's name to change.
            var level = SceneManager.GetActiveScene();
            var empty = SceneManager.CreateScene("CharacterUprightTests_Empty");
            SceneManager.SetActiveScene(empty);
            if (level.IsValid() && level.isLoaded && level != empty)
            {
                var unload = SceneManager.UnloadSceneAsync(level);
                float end = Time.realtimeSinceStartup + 10f;
                while (unload != null && !unload.isDone && Time.realtimeSinceStartup < end) yield return null;
            }
            yield return null;
            ActorRegistry.ResetAll();
            UiBlocker.DestroyForTests();
            BoosterController.ResetDefaults();
            Platform.Installer = null;
            Platform.ResetForTests();
            SaveService.ResetForTests();
            GameFlow.ResetForTests();
        }

        [UnityTest]
        public IEnumerator Level01_CharactersStandUpright_AndKeepTheirScreenHeight()
        {
            var op = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Game/Scenes/Levels/Level01.unity", new LoadSceneParameters(LoadSceneMode.Single));
            float end = Time.realtimeSinceStartup + 20f;
            while (!op.isDone && Time.realtimeSinceStartup < end) yield return null;
            Assert.IsTrue(op.isDone, "Level01 did not load");
            yield return null;
            yield return null;

            var cam = Camera.main.transform;
            var bodies = Object.FindObjectsByType<SkeletonAnimation>(FindObjectsSortMode.None)
                .Where(s => s.GetComponentInParent<Hideable>() != null || s.GetComponentInParent<MonsterController>() != null)
                .ToList();
            Assert.GreaterOrEqual(bodies.Count, 1 + 4 + 2, "player, 4 NPCs and 2 monsters in Level01");

            foreach (var body in bodies)
            {
                var billboard = body.GetComponent<Billboard>();
                Assert.IsNotNull(billboard, body.name);
                Assert.IsTrue(billboard.Upright, body.transform.parent.name + " stands upright");
                // Vertical plane: no part of the sprite is further from the camera than its feet (no lean into walls).
                Assert.AreEqual(0f, Vector3.Angle(body.transform.up, Vector3.up), 0.5f, body.transform.parent.name);
                var size = body.GetComponent<MeshRenderer>().bounds.size;
                Assert.Less(size.z, 0.05f, body.transform.parent.name + " sprite has no depth");

                // On screen it is as tall as configured: projected height = world height * cos(pitch).
                float expected = body.GetComponentInParent<MonsterController>() != null ? CharacterSizes.MonsterHeight
                    : body.GetComponentInParent<PlayerController>() != null ? CharacterSizes.PlayerHeight
                    : CharacterSizes.NpcHeight;
                float onScreen = size.y * Vector3.Dot(cam.up, Vector3.up);
                Assert.AreEqual(expected, onScreen, expected * 0.08f, body.transform.parent.name + " on-screen height");
            }
        }
    }
}
