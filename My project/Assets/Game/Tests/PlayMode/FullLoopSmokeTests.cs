using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CardboardCrew.Core;
using CardboardCrew.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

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

        sealed class MemBoosterStore : IBoosterStore
        {
            public string Data = "";
            public string Load() => Data;
            public void Save(string data) => Data = data;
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
            MusicPlayer.ResetForTests();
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

        [UnityTest]
        public IEnumerator Menu_SelectLevel10_PlayCaught_ResultMenu()
        {
            var ads = new ManualAdPlatform(); // ads finish at once, requests are counted; its store is in memory
            Platform.Use(ads);
            BoosterController.Store = new MemBoosterStore();
            SaveService.Invalidate();
            SaveService.Progress.HighestUnlockedLevel = 9; // 0-based: all ten levels open
            SaveService.Progress.TutorialSeen = true;
            SaveService.SaveProgress();

            yield return SceneManager.LoadSceneAsync("Boot", LoadSceneMode.Single);
            yield return WaitUntilScene("Menu", 10f);
            Assert.AreEqual("Menu", SceneManager.GetActiveScene().name, "a returning player boots into the menu");
            var menu = Object.FindAnyObjectByType<MenuController>();
            Assert.IsNotNull(menu);

            menu.LevelsButton.onClick.Invoke();
            var buttons = menu.LevelSelect.Grid.GetComponentsInChildren<Button>(false)
                .Where(b => b != menu.LevelSelect.CellTemplate).ToList();
            Assert.AreEqual(10, buttons.Count);
            var level10 = buttons[9];
            Assert.AreEqual("Level10", level10.name);
            Assert.IsTrue(level10.interactable, "level 10 is open at Highest = 9");

            ExecuteEvents.Execute(level10.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
            yield return WaitUntilScene("Level10", 20f);
            Assert.AreEqual("Level10", SceneManager.GetActiveScene().name);
            Assert.AreEqual(9, GameFlow.CurrentLevel);
            Assert.IsNotNull(MatchController.Instance);
            Assert.AreEqual(MatchState.Playing, MatchController.Instance.Rules.State);

            yield return new WaitForSecondsRealtime(1f); // let the AI run a moment

            var panel = Object.FindAnyObjectByType<ResultPanel>();
            Assert.IsNotNull(panel);
            MatchController.Instance.OnPlayerCaught();

            float end = Time.realtimeSinceStartup + 8f;
            while (!panel.IsVisible && Time.realtimeSinceStartup < end) yield return null;
            Assert.IsTrue(panel.IsVisible, "result panel never showed after being caught");
            Assert.AreEqual(MatchState.Lost, MatchController.Instance.Rules.State);
            Assert.AreEqual(1, ads.Requests, "exactly one midgame");
            Assert.IsFalse(AdService.Busy);
            Assert.AreEqual(9, SaveService.Progress.HighestUnlockedLevel, "a loss must not change progress");
            Assert.IsTrue(panel.RetryButton.gameObject.activeSelf);
            Assert.IsFalse(panel.NextButton.gameObject.activeSelf);

            panel.MenuButton.onClick.Invoke();
            yield return WaitUntilScene("Menu", 10f);
            Assert.AreEqual("Menu", SceneManager.GetActiveScene().name);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsNotNull(Object.FindAnyObjectByType<MenuController>());
        }
    }
}
