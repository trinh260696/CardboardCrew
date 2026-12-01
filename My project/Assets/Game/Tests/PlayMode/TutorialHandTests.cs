using System.Collections;
using CardboardCrew.Core;
using CardboardCrew.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CardboardCrew.Tests.PlayMode
{
    public class TutorialHandTests
    {
        sealed class MemKv : IKeyValueStore
        {
            readonly System.Collections.Generic.Dictionary<string, string> _d = new System.Collections.Generic.Dictionary<string, string>();
            public bool HasKey(string k) => _d.ContainsKey(k);
            public string GetString(string k, string def) => _d.TryGetValue(k, out var v) ? v : def;
            public void SetString(string k, string v) => _d[k] = v;
            public void DeleteKey(string k) => _d.Remove(k);
        }

        LevelCatalog _catalog;

        [SetUp]
        public void SetUp()
        {
            Time.timeScale = 1f;
            Platform.Installer = null;
            AdService.ResetForTests();
            Platform.ResetForTests();
            GameFlow.ResetForTests();
            ((LocalPlatform)Platform.Current).Store = new MemKv();
            SaveService.ResetForTests();
            _catalog = ScriptableObject.CreateInstance<LevelCatalog>();
            foreach (var n in new[] { "Level01", "Level02" })
                _catalog.Levels.Add(new LevelCatalog.Entry { SceneName = n, Level = ScriptableObject.CreateInstance<LevelDefinition>() });
            GameFlow.Catalog = _catalog;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            AdService.ResetForTests();
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects()) Object.Destroy(root);
            yield return null;
            MusicPlayer.ResetForTests();
            ActorRegistry.ResetAll();
            UiBlocker.DestroyForTests();
            BoosterController.ResetDefaults();
            Platform.Installer = null;
            Platform.ResetForTests();
            SaveService.ResetForTests();
            GameFlow.ResetForTests();
            if (_catalog != null) Object.DestroyImmediate(_catalog);
        }

        IEnumerator Load(int index, string scene)
        {
            GameFlow.StartLevel(index);
            float end = Time.realtimeSinceStartup + 10f;
            while (SceneManager.GetActiveScene().name != scene && Time.realtimeSinceStartup < end) yield return null;
            for (int i = 0; i < 3; i++) yield return null;
            Assert.AreEqual(scene, SceneManager.GetActiveScene().name);
        }

        [UnityTest]
        public IEnumerator Shown_OnLevel1_FirstTime()
        {
            yield return Load(0, "Level01");
            var tutorial = Object.FindAnyObjectByType<TutorialHand>();
            Assert.IsNotNull(tutorial);
            Assert.IsTrue(tutorial.Hand.gameObject.activeInHierarchy);
        }

        [UnityTest]
        public IEnumerator Hidden_WhenTutorialSeen()
        {
            SaveService.Progress.TutorialSeen = true;
            yield return Load(0, "Level01");
            Assert.IsFalse(Object.FindAnyObjectByType<TutorialHand>().Hand.gameObject.activeInHierarchy);
        }

        [UnityTest]
        public IEnumerator Hidden_OnOtherLevels()
        {
            yield return Load(1, "Level02");
            var tutorial = Object.FindAnyObjectByType<TutorialHand>();
            Assert.IsNotNull(tutorial);
            Assert.IsFalse(tutorial.Hand.gameObject.activeInHierarchy);
            Assert.IsFalse(tutorial.Hint.gameObject.activeInHierarchy);
        }

        [UnityTest]
        public IEnumerator Dismissed_AfterPlayerMoves()
        {
            yield return Load(0, "Level01");
            var tutorial = Object.FindAnyObjectByType<TutorialHand>();
            Assert.IsTrue(tutorial.Hand.gameObject.activeInHierarchy);
            var player = Object.FindAnyObjectByType<PlayerController>();
            var agent = player.GetComponent<UnityEngine.AI.NavMeshAgent>();
            var target = player.transform.position + Vector3.right * 0.5f;
            if (agent != null && agent.isOnNavMesh) agent.Warp(target); else player.transform.position = target;
            yield return null;
            yield return null;
            Assert.IsFalse(tutorial.Hand.gameObject.activeInHierarchy);
            Assert.IsFalse(tutorial.Hint.gameObject.activeInHierarchy);
        }
    }
}
