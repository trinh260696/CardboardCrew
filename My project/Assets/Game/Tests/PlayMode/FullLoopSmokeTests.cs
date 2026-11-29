using System.Collections;
using System.Collections.Generic;
using CardboardCrew.Core;
using CardboardCrew.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CardboardCrew.Tests.PlayMode
{
    /// <summary>The whole player loop on the real scenes: Boot, level 1, a win, midgame ad, result panel, Menu. Any error log fails it.</summary>
    public class FullLoopSmokeTests
    {
        sealed class MemKv : IKeyValueStore
        {
            readonly Dictionary<string, string> _d = new Dictionary<string, string>();
            public bool HasKey(string k) => _d.ContainsKey(k);
            public string GetString(string k, string fallback) => _d.TryGetValue(k, out var v) ? v : fallback;
            public void SetString(string k, string v) => _d[k] = v;
            public void DeleteKey(string k) => _d.Remove(k);
        }

        [SetUp]
        public void Setup()
        {
            Time.timeScale = 1f;
            Platform.Installer = null; // the CrazyGames SDK reports IsAvailable in the Editor; keep the local fake
            AdService.ResetForTests();
            Platform.ResetForTests();
            GameFlow.ResetForTests();
            ((LocalPlatform)Platform.Current).Store = new MemKv();
            SaveService.ResetForTests();
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            AdService.ResetForTests();
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects()) Object.Destroy(root);
            yield return null;
            ActorRegistry.ResetAll();
            UiBlocker.DestroyForTests();
            BoosterController.ResetDefaults();
            Platform.Installer = null;
            Platform.ResetForTests();
            SaveService.ResetForTests();
            GameFlow.ResetForTests();
        }

        static IEnumerator WaitUntilScene(string name, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (SceneManager.GetActiveScene().name != name && Time.realtimeSinceStartup < end) yield return null;
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Boot_Play_Win_Midgame_Result_Menu()
        {
            var ads = new ManualAdPlatform(); // ads finish at once, requests are counted
            Platform.Use(ads);

            yield return SceneManager.LoadSceneAsync("Boot", LoadSceneMode.Single);
            yield return WaitUntilScene("Level01", 10f);
            Assert.AreEqual("Level01", SceneManager.GetActiveScene().name, "first run goes straight to level 1");
            Assert.IsNotNull(MatchController.Instance);
            Assert.AreEqual(MatchState.Playing, MatchController.Instance.Rules.State);

            yield return new WaitForSecondsRealtime(1f); // let the AI run a moment

            var panel = Object.FindAnyObjectByType<ResultPanel>();
            Assert.IsNotNull(panel);
            int target = MatchController.Instance.Rules.TargetItems;
            for (int i = 0; i < target; i++) MatchController.Instance.OnPickup();
            Assert.AreEqual(MatchState.Won, MatchController.Instance.Rules.State);

            float end = Time.realtimeSinceStartup + 8f;
            while (!panel.IsVisible && Time.realtimeSinceStartup < end) yield return null;
            Assert.IsTrue(panel.IsVisible, "result panel never showed after the win");
            Assert.AreEqual(1, ads.Requests, "exactly one midgame");
            Assert.IsFalse(AdService.Busy);
            Assert.IsTrue(SaveService.Progress.TutorialSeen);

            panel.MenuButton.onClick.Invoke();
            yield return WaitUntilScene("Menu", 10f);
            Assert.AreEqual("Menu", SceneManager.GetActiveScene().name);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsNotNull(Object.FindAnyObjectByType<MenuController>());
        }

        [UnityTest]
        public IEnumerator Boot_Play_Caught_Midgame_Retry_NoUnlock()
        {
            var ads = new ManualAdPlatform();
            Platform.Use(ads);

            yield return SceneManager.LoadSceneAsync("Boot", LoadSceneMode.Single);
            yield return WaitUntilScene("Level01", 10f);
            Assert.AreEqual("Level01", SceneManager.GetActiveScene().name);
            var panel = Object.FindAnyObjectByType<ResultPanel>();
            Assert.IsNotNull(panel);

            MatchController.Instance.OnPlayerCaught();

            float end = Time.realtimeSinceStartup + 8f;
            while (!panel.IsVisible && Time.realtimeSinceStartup < end) yield return null;
            Assert.IsTrue(panel.IsVisible, "result panel never showed after being caught");
            Assert.AreEqual(MatchState.Lost, MatchController.Instance.Rules.State);
            Assert.AreEqual(1, ads.Requests, "exactly one midgame");
            Assert.IsFalse(AdService.Busy);
            Assert.AreEqual(0, SaveService.Progress.HighestUnlockedLevel, "a loss must not unlock");
            Assert.IsTrue(panel.RetryButton.gameObject.activeSelf);
            Assert.IsFalse(panel.NextButton.gameObject.activeSelf);
        }
    }
}
