using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CardboardCrew.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CardboardCrew.Tests.PlayMode
{
    /// <summary>
    /// Ten-level progression on the real Menu and level scenes. HighestUnlockedLevel is a 0-based level index
    /// (0 = only level 1 open); winning the last level stores LevelCount (10), meaning "all done".
    /// Ads finish at once and every store is in memory, so PlayerPrefs is never touched.
    /// </summary>
    public class LevelProgressionTests
    {
        const string CatalogPath = "Assets/Game/Data/Levels/LevelCatalog.asset";

        sealed class MemoryStore : IBoosterStore
        {
            public string Data = "";
            public string Load() => Data;
            public void Save(string data) => Data = data;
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
            _ads = new ManualAdPlatform(); // midgame ads finish at once; its store is in memory
            Platform.Use(_ads);
            SaveService.Invalidate();
            BoosterController.Store = new MemoryStore();
            _catalog = UnityEditor.AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
            Assert.IsNotNull(_catalog);
            Assert.AreEqual(10, _catalog.Count);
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

        static void SetHighest(int index)
        {
            SaveService.Progress.HighestUnlockedLevel = index;
            SaveService.Progress.TutorialSeen = true;
            SaveService.SaveProgress();
        }

        static IEnumerator WaitForScene(string name, float seconds = 20f)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (SceneManager.GetActiveScene().name != name && Time.realtimeSinceStartup < end) yield return null;
            yield return null;
            yield return null;
        }

        static IEnumerator LoadMenu()
        {
            yield return SceneManager.LoadSceneAsync("Menu", LoadSceneMode.Single);
            yield return null;
            yield return null;
        }

        static List<Button> GridButtons(MenuController menu)
        {
            menu.LevelsButton.onClick.Invoke();
            Assert.IsTrue(menu.LevelSelect.IsOpen);
            return menu.LevelSelect.Grid.GetComponentsInChildren<Button>(false).Where(b => b != menu.LevelSelect.CellTemplate).ToList();
        }

        static void Click(Button b) =>
            ExecuteEvents.Execute(b.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);

        IEnumerator StartLevelAt(int index)
        {
            GameFlow.Catalog = _catalog;
            GameFlow.StartLevel(index);
            string scene = $"Level{index + 1:00}";
            yield return WaitForScene(scene);
            Assert.AreEqual(scene, SceneManager.GetActiveScene().name);
        }

        static IEnumerator WaitForResult(ResultPanel panel)
        {
            float end = Time.realtimeSinceStartup + 5f;
            while (!panel.IsVisible && Time.realtimeSinceStartup < end) yield return null;
            Assert.IsTrue(panel.IsVisible, "result panel never shown");
        }

        [UnityTest]
        public IEnumerator MenuGrid_LocksBeyondHighestUnlocked()
        {
            SetHighest(3); // levels 1..4 open
            yield return LoadMenu();
            var menu = Object.FindAnyObjectByType<MenuController>();
            Assert.IsNotNull(menu);

            var layout = menu.LevelSelect.Grid.GetComponent<GridLayoutGroup>();
            Assert.AreEqual(GridLayoutGroup.Constraint.FixedColumnCount, layout.constraint, "grid must be 5 x 2");
            Assert.AreEqual(5, layout.constraintCount);

            var buttons = GridButtons(menu);
            Assert.AreEqual(10, buttons.Count);
            Canvas.ForceUpdateCanvases();
            for (int i = 0; i < 10; i++)
            {
                var b = buttons[i];
                bool open = i <= 3;
                Assert.AreEqual("Level" + (i + 1), b.name);
                Assert.AreEqual(open, b.interactable, b.name + " interactable");
                var label = b.transform.Find("Label").GetComponent<Text>();
                Assert.AreEqual((i + 1).ToString(), label.text, b.name + " shows its number");
                Assert.AreEqual(open, label.gameObject.activeSelf, b.name + " number shown only when open");
                Assert.AreEqual(!open, b.image.sprite == menu.LevelSelect.Locked, b.name + " locked skin only when locked");
            }
            // two rows of five
            float row0 = ((RectTransform)buttons[0].transform).anchoredPosition.y;
            float row1 = ((RectTransform)buttons[5].transform).anchoredPosition.y;
            for (int i = 0; i < 5; i++) Assert.AreEqual(row0, ((RectTransform)buttons[i].transform).anchoredPosition.y, 0.01f);
            for (int i = 5; i < 10; i++) Assert.AreEqual(row1, ((RectTransform)buttons[i].transform).anchoredPosition.y, 0.01f);
            Assert.Less(row1, row0);

            Click(buttons[6]); // locked level 7
            yield return null;
            yield return null;
            Assert.AreEqual("Menu", SceneManager.GetActiveScene().name, "a locked level must not start");

            Click(buttons[3]); // open level 4
            yield return WaitForScene("Level04");
            Assert.AreEqual("Level04", SceneManager.GetActiveScene().name);
            Assert.AreEqual(3, GameFlow.CurrentLevel);
        }

        [UnityTest]
        public IEnumerator Win_Level3_UnlocksLevel4_NextLoadsLevel04()
        {
            SetHighest(2);
            yield return StartLevelAt(2);
            var panel = Object.FindAnyObjectByType<ResultPanel>();
            Assert.IsNotNull(panel);

            GameFlow.OnLevelEnded(true);
            yield return WaitForResult(panel);

            Assert.AreEqual(3, SaveService.Progress.HighestUnlockedLevel);
            Assert.IsTrue(panel.NextButton.gameObject.activeSelf, "levels 1-9 offer Next");
            panel.NextButton.onClick.Invoke();
            yield return WaitForScene("Level04");
            Assert.AreEqual("Level04", SceneManager.GetActiveScene().name);
            Assert.AreEqual(3, GameFlow.CurrentLevel);
        }

        [UnityTest]
        public IEnumerator WinLastLevel_NoNext_UnlockClamped()
        {
            SetHighest(9);
            yield return StartLevelAt(9);
            var panel = Object.FindAnyObjectByType<ResultPanel>();
            Assert.IsNotNull(panel);

            GameFlow.OnLevelEnded(true);
            yield return WaitForResult(panel);

            Assert.LessOrEqual(SaveService.Progress.HighestUnlockedLevel, 10, "unlock never passes the level count");
            Assert.AreEqual(10, SaveService.Progress.HighestUnlockedLevel, "all ten done");
            Assert.IsFalse(GameFlow.HasNext);
            Assert.IsFalse(panel.NextButton.gameObject.activeSelf, "no Next after the last level");
            Assert.IsTrue(panel.ReplayButton.gameObject.activeSelf);
            Assert.IsTrue(panel.ComingSoon.activeSelf);
            Assert.IsTrue(panel.MenuButton.gameObject.activeSelf);

            // winning again never goes past the catalog
            GameFlow.Retry();
            yield return WaitForScene("Level10");
            GameFlow.OnLevelEnded(true);
            Assert.AreEqual(10, SaveService.Progress.HighestUnlockedLevel);

            panel = Object.FindAnyObjectByType<ResultPanel>();
            yield return WaitForResult(panel);
            panel.MenuButton.onClick.Invoke();
            yield return WaitForScene("Menu");
            Assert.AreEqual("Menu", SceneManager.GetActiveScene().name);

            var menu = Object.FindAnyObjectByType<MenuController>();
            var buttons = GridButtons(menu);
            Assert.AreEqual(10, buttons.Count);
            Assert.IsTrue(buttons.All(b => b.interactable), "every level open after finishing the game");
            Assert.IsTrue(buttons.All(b => b.image.sprite == menu.LevelSelect.Passed || b.image.sprite == menu.LevelSelect.Current));

            menu.PlayButton.onClick.Invoke(); // Play clamps to the last level index (9)
            yield return WaitForScene("Level10");
            Assert.AreEqual("Level10", SceneManager.GetActiveScene().name);
            Assert.AreEqual(9, GameFlow.CurrentLevel);
        }

        [UnityTest]
        public IEnumerator Play_GoesToHighestUnlocked()
        {
            SetHighest(6);
            yield return LoadMenu();
            var menu = Object.FindAnyObjectByType<MenuController>();
            Assert.IsNotNull(menu);

            menu.PlayButton.onClick.Invoke();
            yield return WaitForScene("Level07");
            Assert.AreEqual("Level07", SceneManager.GetActiveScene().name);
            Assert.AreEqual(6, GameFlow.CurrentLevel);
        }
    }
}
