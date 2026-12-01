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
    /// <summary>Boot / Menu / level flow on the real scenes, with an in-memory store so PlayerPrefs is never touched.</summary>
    public class GameFlowTests
    {
        sealed class MemKv : IKeyValueStore
        {
            readonly Dictionary<string, string> _d = new Dictionary<string, string>();
            public bool HasKey(string k) => _d.ContainsKey(k);
            public string GetString(string k, string fallback) => _d.TryGetValue(k, out var v) ? v : fallback;
            public void SetString(string k, string v) => _d[k] = v;
            public void DeleteKey(string k) => _d.Remove(k);
        }

        LocalPlatform _local;
        LevelCatalog _catalog;

        [SetUp]
        public void Setup()
        {
            Time.timeScale = 1f;
            Platform.Installer = null;
            AdService.ResetForTests();
            Platform.ResetForTests();
            GameFlow.ResetForTests();
            _local = (LocalPlatform)Platform.Current;
            _local.Store = new MemKv();
            _catalog = ScriptableObject.CreateInstance<LevelCatalog>();
            _catalog.Levels.Add(new LevelCatalog.Entry { SceneName = "Level01", Level = ScriptableObject.CreateInstance<LevelDefinition>() });
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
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

        static IEnumerator WaitForScene(string name, float seconds = 10f)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (SceneManager.GetActiveScene().name != name && Time.realtimeSinceStartup < end) yield return null;
            yield return null;
            yield return null;
        }

        IEnumerator LoadLevel()
        {
            GameFlow.Catalog = _catalog;
            GameFlow.StartLevel(0);
            yield return WaitForScene("Level01");
            Assert.AreEqual("Level01", SceneManager.GetActiveScene().name);
            Assert.IsNotNull(MatchController.Instance);
        }

        [UnityTest]
        public IEnumerator FirstRun_GoesStraightToLevel1()
        {
            yield return SceneManager.LoadSceneAsync("Boot", LoadSceneMode.Single);
            yield return WaitForScene("Level01");
            Assert.AreEqual("Level01", SceneManager.GetActiveScene().name);
            Assert.GreaterOrEqual(_local.GameplayStartCount, 1);
        }

        [UnityTest]
        public IEnumerator ReturningPlayer_GoesToMenu()
        {
            SaveService.Progress.TutorialSeen = true;
            SaveService.SaveProgress();
            yield return SceneManager.LoadSceneAsync("Boot", LoadSceneMode.Single);
            yield return WaitForScene("Menu");
            Assert.AreEqual("Menu", SceneManager.GetActiveScene().name);
            Assert.AreEqual(0, _local.GameplayStartCount);
        }

        [UnityTest]
        public IEnumerator Win_UnlocksNext_ShowsMidgameThenResult()
        {
            var ads = new ManualAdPlatform { Behaviour = ManualAdPlatform.Mode.Manual };
            Platform.Use(ads);
            yield return LoadLevel();
            var panel = Object.FindAnyObjectByType<ResultPanel>();
            Assert.IsNotNull(panel);

            GameFlow.OnLevelEnded(true);

            Assert.AreEqual(1, SaveService.Progress.HighestUnlockedLevel); // clamped to the catalog size (1 level)
            Assert.AreEqual(1, ads.Requests);
            Assert.IsTrue(AdService.Busy);
            Assert.IsFalse(panel.IsVisible, "result must wait for the ad");

            ads.Start();
            ads.Finish();

            Assert.IsTrue(panel.IsVisible);
            Assert.AreEqual(1, ads.Requests, "no second ad");
            Assert.IsFalse(AdService.Busy);
            Assert.IsFalse(panel.NextButton.gameObject.activeSelf, "single level catalog has no next");
            Assert.IsTrue(panel.ReplayButton.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator MatchEnded_TriggersResultPanel()
        {
            var ads = new ManualAdPlatform(); // ads finish at once, requests are counted
            Platform.Use(ads);
            yield return LoadLevel();
            var panel = Object.FindAnyObjectByType<ResultPanel>();
            Assert.IsFalse(SaveService.Progress.TutorialSeen);

            MatchController.Instance.OnPlayerCaught(); // real end: Ended fires after the 1 s death delay

            float end = Time.realtimeSinceStartup + 8f;
            while (!panel.IsVisible && Time.realtimeSinceStartup < end) yield return null;

            Assert.IsTrue(panel.IsVisible, "Ended -> ResultPanel -> GameFlow never showed the result");
            Assert.AreEqual(MatchState.Lost, MatchController.Instance.Rules.State);
            Assert.AreEqual(0, SaveService.Progress.HighestUnlockedLevel);
            Assert.IsTrue(SaveService.Progress.TutorialSeen);
            Assert.IsTrue(ProgressData.FromJson(Platform.Current.Store.GetString(SaveService.ProgressKey, "")).TutorialSeen);
            Assert.IsTrue(panel.RetryButton.gameObject.activeSelf);
            Assert.IsFalse(panel.NextButton.gameObject.activeSelf);
            Assert.IsFalse(AdService.Busy);
            Assert.AreEqual(1, ads.Requests, "exactly one midgame");
        }

        [UnityTest]
        public IEnumerator Lose_NoUnlock_ShowsRetry()
        {
            yield return LoadLevel();
            var panel = Object.FindAnyObjectByType<ResultPanel>();

            GameFlow.OnLevelEnded(false);
            float end = Time.realtimeSinceStartup + 5f;
            while (!panel.IsVisible && Time.realtimeSinceStartup < end) yield return null;

            Assert.AreEqual(0, SaveService.Progress.HighestUnlockedLevel);
            Assert.IsTrue(panel.IsVisible);
            Assert.IsTrue(panel.RetryButton.gameObject.activeSelf);
            Assert.IsFalse(panel.NextButton.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Pause_StopsGameplay_ResumeStarts()
        {
            yield return LoadLevel();
            var pause = Object.FindAnyObjectByType<PauseMenu>();
            Assert.IsNotNull(pause);
            int stops = _local.GameplayStopCount;
            int starts = _local.GameplayStartCount;

            pause.Open();
            Assert.IsTrue(pause.IsOpen);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.AreEqual(stops + 1, _local.GameplayStopCount);

            pause.Resume();
            Assert.IsFalse(pause.IsOpen);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(starts + 1, _local.GameplayStartCount);
        }

        [UnityTest]
        public IEnumerator Pause_DisabledDuringAd()
        {
            var ads = new ManualAdPlatform { Behaviour = ManualAdPlatform.Mode.Manual };
            Platform.Use(ads);
            yield return LoadLevel();
            var pause = Object.FindAnyObjectByType<PauseMenu>();

            Assert.AreEqual(MatchState.Playing, MatchController.Instance.Rules.State);
            AdService.ShowMidgame(() => { });
            Assert.IsTrue(AdService.Busy);
            float scaleBefore = Time.timeScale;
            pause.Open();

            Assert.IsFalse(pause.IsOpen);
            Assert.AreEqual(scaleBefore, Time.timeScale);
            Assert.IsFalse(pause.Panel.activeSelf);
            ads.Finish();
        }

        [UnityTest]
        public IEnumerator QuitToMenu_KeepsSpentBoosters_NoUnlock()
        {
            var ads = new ManualAdPlatform();
            Platform.Use(ads);
            yield return LoadLevel();
            var booster = Object.FindAnyObjectByType<BoosterController>();
            booster.Inventory.Add(BoosterKind.SpeedBoost);
            booster.Inventory.Add(BoosterKind.SpeedBoost);
            Assert.IsTrue(booster.Use(BoosterKind.SpeedBoost));

            GameFlow.GoToMenu();
            yield return WaitForScene("Menu");

            Assert.AreEqual("Menu", SceneManager.GetActiveScene().name);
            Assert.AreEqual(1, BoosterInventory.Deserialize(SaveService.LoadBoosters()).Count(BoosterKind.SpeedBoost));
            Assert.AreEqual(0, SaveService.Progress.HighestUnlockedLevel);
            Assert.AreEqual(0, ads.Requests, "no midgame when quitting");
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator FinishingLevel1_MarksTutorialSeen_And_QuitToo()
        {
            yield return LoadLevel();
            GameFlow.OnLevelEnded(false);
            Assert.IsTrue(SaveService.Progress.TutorialSeen);

            SaveService.Progress.TutorialSeen = false;
            SaveService.SaveProgress();
            _local.Store = new MemKv();
            SaveService.Invalidate();
            GameFlow.StartLevel(0);
            yield return WaitForScene("Level01");
            GameFlow.GoToMenu();
            yield return WaitForScene("Menu");
            Assert.IsTrue(SaveService.Progress.TutorialSeen);
        }

        [UnityTest]
        public IEnumerator Menu_SettingsPopup_TogglesMusicAndSoundSeparately()
        {
            GameFlow.Catalog = _catalog;
            yield return SceneManager.LoadSceneAsync("Menu", LoadSceneMode.Single);
            yield return null;
            var menu = Object.FindAnyObjectByType<MenuController>();
            Assert.IsFalse(menu.Settings.IsOpen);
            menu.SettingsButton.onClick.Invoke();
            Assert.IsTrue(menu.Settings.IsOpen);

            menu.Settings.MusicButton.onClick.Invoke();
            Assert.IsTrue(SaveService.Progress.MusicMuted);
            Assert.IsFalse(SaveService.Progress.SoundMuted);
            Assert.IsFalse(AudioListener.pause);
            var saved = ProgressData.FromJson(_local.Store.GetString(SaveService.ProgressKey, ""));
            Assert.IsTrue(saved.MusicMuted);
            Assert.IsFalse(saved.SoundMuted);

            menu.Settings.SoundButton.onClick.Invoke();
            Assert.IsTrue(SaveService.Progress.SoundMuted);
            menu.Settings.MusicButton.onClick.Invoke();
            Assert.IsFalse(SaveService.Progress.MusicMuted);
            Assert.IsTrue(SaveService.Progress.SoundMuted);
            Assert.IsFalse(AudioListener.pause);

            menu.Settings.CloseButton.onClick.Invoke();
            Assert.IsFalse(menu.Settings.IsOpen);
        }

        [UnityTest]
        public IEnumerator Menu_HasMusicCueForMenuTrack()
        {
            GameFlow.Catalog = _catalog;
            yield return SceneManager.LoadSceneAsync("Menu", LoadSceneMode.Single);
            yield return null;
            var cue = Object.FindAnyObjectByType<MusicCue>();
            Assert.IsNotNull(cue);
            Assert.AreEqual(AudioEvent.MusicMenu, cue.Track);
            Assert.AreEqual(AudioEvent.MusicMenu, MusicPlayer.CurrentTrack);
        }
    }
}
