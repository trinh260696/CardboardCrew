using System.Collections;
using CardboardCrew.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CardboardCrew.Tests.PlayMode
{
    /// <summary>Skinned Pause and Result popups on the real Level01 scene.</summary>
    public class PauseResultSkinTests
    {
        const string CatalogPath = "Assets/Game/Data/Levels/LevelCatalog.asset";

        sealed class MemoryStore : IBoosterStore
        {
            string _d = "";
            public string Load() => _d;
            public void Save(string data) => _d = data;
        }

        ManualAdPlatform _ads;
        LevelCatalog _catalog;

        [SetUp]
        public void Setup()
        {
            Time.timeScale = 1f;
            Platform.Installer = null;
            AdService.ResetForTests();
            Platform.ResetForTests();
            SaveService.ResetForTests();
            GameFlow.ResetForTests();
            _ads = new ManualAdPlatform();
            Platform.Use(_ads);
            SaveService.Invalidate();
            BoosterController.Store = new MemoryStore();
            _catalog = UnityEditor.AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
            Assert.IsNotNull(_catalog);
        }

        [UnityTearDown]
        public IEnumerator Teardown()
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

        IEnumerator StartLevelAt(int index)
        {
            GameFlow.Catalog = _catalog;
            GameFlow.StartLevel(index);
            string scene = $"Level{index + 1:00}";
            float end = Time.realtimeSinceStartup + 20f;
            while (SceneManager.GetActiveScene().name != scene && Time.realtimeSinceStartup < end) yield return null;
            yield return null;
            yield return null;
            Assert.AreEqual(scene, SceneManager.GetActiveScene().name);
        }

        static void AssertActive(bool expected, Component c, string what) =>
            Assert.AreEqual(expected, c.gameObject.activeSelf, what);

        [UnityTest]
        public IEnumerator Pause_SettingsOpen_EscClosesSettingsOnly()
        {
            yield return StartLevelAt(0);
            var pause = Object.FindAnyObjectByType<PauseMenu>();
            pause.Open();
            Assert.IsTrue(pause.IsOpen);
            pause.SettingsButton.onClick.Invoke();
            Assert.IsFalse(pause.Panel.activeSelf);
            Assert.IsTrue(pause.Settings.IsOpen);

            pause.OnEscape();
            Assert.IsFalse(pause.Settings.IsOpen);
            Assert.IsTrue(pause.Panel.activeSelf);
            Assert.IsTrue(pause.IsOpen);
            Assert.AreEqual(0f, Time.timeScale);

            pause.OnEscape();
            Assert.IsFalse(pause.IsOpen);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator Pause_Close_Resumes()
        {
            yield return StartLevelAt(0);
            var pause = Object.FindAnyObjectByType<PauseMenu>();
            pause.PauseButton.onClick.Invoke();
            Assert.IsTrue(pause.IsOpen);
            pause.CloseButton.onClick.Invoke();
            Assert.IsFalse(pause.IsOpen);
            Assert.IsFalse(pause.Panel.activeSelf);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator Pause_Retry_ReloadsLevel()
        {
            yield return StartLevelAt(0);
            var pause = Object.FindAnyObjectByType<PauseMenu>();
            pause.Open();
            pause.RetryButton.onClick.Invoke();
            float end = Time.realtimeSinceStartup + 20f;
            PauseMenu reloaded = null;
            while (Time.realtimeSinceStartup < end)
            {
                yield return null;
                var found = Object.FindAnyObjectByType<PauseMenu>();
                if (found != null && found != pause) { reloaded = found; break; }
            }
            Assert.IsNotNull(reloaded, "the level scene was not reloaded (no new PauseMenu instance)");
            yield return null;
            Assert.AreEqual("Level01", SceneManager.GetActiveScene().name);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator Win_NotLast_ShowsBannerNextReplay()
        {
            yield return StartLevelAt(0);
            var r = Object.FindAnyObjectByType<ResultPanel>();
            r.Show(true);
            Assert.IsTrue(r.WinBanner.activeSelf);
            AssertActive(true, r.NextButton, "next");
            AssertActive(true, r.ReplayButton, "replay");
            AssertActive(true, r.MenuButton, "menu");
            AssertActive(false, r.RetryButton, "retry");
            Assert.IsFalse(r.ComingSoon.activeSelf);
            AssertActive(false, r.Title, "title");
            Assert.AreEqual(r.MenuWinX, ((RectTransform)r.MenuButton.transform).anchoredPosition.x, 0.01f, "menu sits beside replay on a win");
        }

        [UnityTest]
        public IEnumerator Lose_CentresMenu_ThenWinMovesItBack()
        {
            yield return StartLevelAt(0);
            var r = Object.FindAnyObjectByType<ResultPanel>();
            var menu = (RectTransform)r.MenuButton.transform;
            float y = menu.anchoredPosition.y;
            r.Show(false);
            Assert.AreEqual(0f, menu.anchoredPosition.x, 0.01f, "replay is hidden on a lose, so menu is centred");
            Assert.AreEqual(y, menu.anchoredPosition.y, 0.01f);
            r.Show(true);
            Assert.AreEqual(r.MenuWinX, menu.anchoredPosition.x, 0.01f);
            Assert.AreEqual(y, menu.anchoredPosition.y, 0.01f);
        }

        [UnityTest]
        public IEnumerator Win_LastLevel_ShowsComingSoon_NoNext()
        {
            yield return StartLevelAt(_catalog.Count - 1);
            Assert.IsFalse(GameFlow.HasNext);
            var r = Object.FindAnyObjectByType<ResultPanel>();
            r.Show(true);
            Assert.IsTrue(r.ComingSoon.activeSelf);
            Assert.IsTrue(r.WinBanner.activeSelf);
            AssertActive(false, r.NextButton, "next");
            AssertActive(true, r.ReplayButton, "replay");
        }

        [UnityTest]
        public IEnumerator Lose_ShowsTitleRetryMenu()
        {
            yield return StartLevelAt(0);
            var r = Object.FindAnyObjectByType<ResultPanel>();
            r.Show(false);
            AssertActive(true, r.Title, "title");
            Assert.AreEqual(Loc.Get(L.ResultLose), r.Title.text);
            AssertActive(true, r.RetryButton, "retry");
            AssertActive(true, r.MenuButton, "menu");
            Assert.IsFalse(r.WinBanner.activeSelf);
            AssertActive(false, r.NextButton, "next");
            AssertActive(false, r.ReplayButton, "replay");
            Assert.IsFalse(r.ComingSoon.activeSelf);
        }

        [UnityTest]
        public IEnumerator WinBanner_LightSpinsWhilePaused()
        {
            yield return StartLevelAt(0);
            var r = Object.FindAnyObjectByType<ResultPanel>();
            r.Show(true);
            var light = r.WinBanner.GetComponentInChildren<UiSpin>().transform;
            Time.timeScale = 0f;
            float before = light.eulerAngles.z;
            float end = Time.realtimeSinceStartup + 0.2f;
            while (Time.realtimeSinceStartup < end) yield return null;
            Assert.AreNotEqual(before, light.eulerAngles.z);
        }
    }
}
