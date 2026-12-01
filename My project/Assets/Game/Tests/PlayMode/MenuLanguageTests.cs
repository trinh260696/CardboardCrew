using System.Collections;
using CardboardCrew.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CardboardCrew.Tests.PlayMode
{
    /// <summary>Menu language: picked from the locale (English fallback), switched by the language button, saved in progress.</summary>
    public class MenuLanguageTests
    {
        ManualAdPlatform _platform;

        [SetUp]
        public void Setup()
        {
            Time.timeScale = 1f;
            Platform.Installer = null;
            Platform.ResetForTests();
            SaveService.ResetForTests();
            GameFlow.ResetForTests();
            Loc.ResetForTests();
            _platform = new ManualAdPlatform(); // in-memory store: PlayerPrefs is never touched
            Platform.Use(_platform);
            SaveService.Invalidate();
        }

        [UnityTearDown]
        public IEnumerator Teardown()
        {
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects()) Object.Destroy(root);
            yield return null;
            MusicPlayer.ResetForTests();
            Loc.ResetForTests();
            Platform.ResetForTests();
            SaveService.ResetForTests();
            GameFlow.ResetForTests();
        }

        static IEnumerator LoadMenu()
        {
            yield return SceneManager.LoadSceneAsync("Menu", LoadSceneMode.Single);
            yield return null;
            yield return null;
        }

        static void Click(Button b) =>
            ExecuteEvents.Execute(b.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);

        static string LevelsText(MenuController m) => m.LevelsButton.GetComponentInChildren<Text>().text;

        static string PlayText(MenuController m) => m.PlayButton.GetComponentInChildren<Text>().text;

        [UnityTest]
        public IEnumerator VietnameseLocale_ShowsVietnamese_ButtonSwitchesToEnglish_AndSaves()
        {
            Loc.LocaleSource = () => "vi-VN";
            Loc.Refresh();
            yield return LoadMenu();
            var menu = Object.FindAnyObjectByType<MenuController>();
            menu.Settings.Open();
            Assert.IsNotNull(menu.Settings.LanguageButton, "settings has a language button");
            Assert.AreEqual("Chơi", PlayText(menu));
            Assert.AreEqual("Màn chơi", LevelsText(menu));
            Assert.AreEqual("Tiếng Việt", menu.Settings.LanguageLabel.text);

            Click(menu.Settings.LanguageButton);
            yield return null;
            Assert.AreEqual("en", Loc.Current);
            Assert.AreEqual("Play", PlayText(menu));
            Assert.AreEqual("Levels", LevelsText(menu));
            Assert.AreEqual("English", menu.Settings.LanguageLabel.text);
            Assert.AreEqual("en", SaveService.Progress.Language, "the choice is saved");
            StringAssert.Contains("\"Language\":\"en\"", _platform.Store.GetString(SaveService.ProgressKey, ""));
        }

        [UnityTest]
        public IEnumerator UnsupportedLocale_FallsBackToEnglish()
        {
            Loc.LocaleSource = () => "de-DE";
            Loc.Refresh();
            yield return LoadMenu();
            var menu = Object.FindAnyObjectByType<MenuController>();
            Assert.AreEqual("Play", PlayText(menu));
        }

        [UnityTest]
        public IEnumerator SavedChoice_BeatsLocale()
        {
            SaveService.Progress.Language = "vi";
            SaveService.SaveProgress();
            Loc.LocaleSource = () => "en-US";
            Loc.Refresh();
            yield return LoadMenu();
            Assert.AreEqual("Chơi", PlayText(Object.FindAnyObjectByType<MenuController>()));
        }

        [UnityTest]
        public IEnumerator MenuTexts_UseTheVietnameseCapableFont()
        {
            yield return LoadMenu();
            foreach (var t in Object.FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Assert.AreEqual("Roboto-Bold", t.font != null ? t.font.name : "(none)", t.name);
        }
    }
}
