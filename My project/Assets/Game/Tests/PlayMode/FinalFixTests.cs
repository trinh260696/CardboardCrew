using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CardboardCrew.Core;
using CardboardCrew.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CardboardCrew.Tests.PlayMode
{
    sealed class FfMemKv : IKeyValueStore
    {
        public readonly Dictionary<string, string> D = new Dictionary<string, string>();
        public bool HasKey(string k) => D.ContainsKey(k);
        public string GetString(string k, string fallback) => D.TryGetValue(k, out var v) ? v : fallback;
        public void SetString(string k, string v) => D[k] = v;
        public void DeleteKey(string k) => D.Remove(k);
    }

    sealed class FfMemBoosterStore : IBoosterStore
    {
        public string Data = "";
        public string Load() => Data;
        public void Save(string data) => Data = data;
    }

    /// <summary>Platform that never answers Init (SDK silent).</summary>
    sealed class SilentPlatform : IGamePlatform
    {
        public string Name => "Silent";
        public bool IsReady => false;
        public IKeyValueStore Store { get; } = new FfMemKv();
        public bool AdblockDetected => false;
        public void Init(Action done) { }
        public void GameplayStart() { }
        public void GameplayStop() { }
        public void HappyTime() { }
        public void RequestRewarded(Action s, Action<string> e, Action f) { }
        public void RequestMidgame(Action s, Action<string> e, Action f) { }
    }

    public class FinalFixTests
    {
        TestWorld _world;
        LocalPlatform _local;

        [SetUp]
        public void SetUp()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            Platform.Installer = null;
            AdService.ResetForTests();
            Platform.ResetForTests();
            SaveService.ResetForTests();
            GameFlow.ResetForTests();
            _local = (LocalPlatform)Platform.Current;
            _local.Store = new FfMemKv();
            _local.AdSeconds = 0.1f;
            BoosterController.Store = new FfMemBoosterStore();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            AdService.ResetForTests();
            MusicPlayer.ResetForTests();
            _world?.Dispose();
            _world = null;
            // Only the game scenes loaded by the Boot test; the test runner's own scene must never be emptied (it hangs the run).
            var sceneName = SceneManager.GetActiveScene().name;
            if (sceneName == "Menu" || sceneName == "Level01")
                foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects()) UnityEngine.Object.Destroy(root);
            yield return null;
            ActorRegistry.ResetAll();
            UiBlocker.DestroyForTests();
            BoosterController.ResetDefaults();
            Platform.Installer = null;
            Platform.ResetForTests();
            SaveService.ResetForTests();
            GameFlow.ResetForTests();
        }

        static IEnumerator Wait(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        // 1 ---------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Paused_RefusesWatchAdAndUse_NoAdNoGameplayStart()
        {
            _world = new TestWorld();
            _world.BakeNavMesh();
            _world.Match();
            var player = _world.Player(Vector3.zero);
            var boosters = player.gameObject.AddComponent<BoosterController>();
            boosters.Inventory.Add(BoosterKind.SpeedBoost);
            var pause = player.gameObject.AddComponent<PauseMenu>();
            pause.Open();
            Assert.IsTrue(pause.IsOpen);
            Assert.AreEqual(0f, Time.timeScale);
            int starts = _local.GameplayStartCount;

            bool? ad = null;
            boosters.WatchAdFor(BoosterKind.TrapBat, ok => ad = ok);
            bool used = boosters.Use(BoosterKind.SpeedBoost);
            yield return Wait(0.4f); // a wrongly started fake ad would finish within AdSeconds

            Assert.AreEqual(false, ad, "WatchAdFor must refuse while paused");
            Assert.IsFalse(used, "Use must refuse while paused");
            Assert.AreEqual(1, boosters.Inventory.Count(BoosterKind.SpeedBoost), "nothing spent");
            Assert.AreEqual(0, boosters.Inventory.Count(BoosterKind.TrapBat));
            Assert.IsFalse(AdService.Busy);
            Assert.IsFalse(UiBlocker.IsShown, "no ad was requested");
            Assert.AreEqual(starts, _local.GameplayStartCount, "gameplayStart must not be sent while paused");
            Assert.AreEqual(0f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator AdRequestedWhilePaused_DoesNotSendGameplayStart_AndStaysPaused()
        {
            _world = new TestWorld();
            _world.BakeNavMesh();
            _world.Match();
            var player = _world.Player(Vector3.zero);
            var pause = player.gameObject.AddComponent<PauseMenu>();
            pause.Open();
            int starts = _local.GameplayStartCount;
            bool done = false;

            AdService.ShowMidgame(() => done = true);
            float end = Time.realtimeSinceStartup + 3f;
            while (!done && Time.realtimeSinceStartup < end) yield return null;

            Assert.IsTrue(done);
            Assert.AreEqual(starts, _local.GameplayStartCount);
            Assert.AreEqual(0f, Time.timeScale, "game stays paused");
        }

        // 3 ---------------------------------------------------------------------------------------------

        sealed class AdFake : ICrazyBackend
        {
            public bool IsInitialized => true;
            public int AdCalls;
            public Action Started, Finished;
            public Action<string> Error;
            public void Init(Action done) => done?.Invoke();
            public void HasAdblock(Action<bool> cb) { }
            public void GameplayStart() { }
            public void GameplayStop() { }
            public void HappyTime() { }
            public void RequestAd(bool r, Action s, Action<string> e, Action f) { AdCalls++; Started = s; Error = e; Finished = f; }
            public bool HasKey(string k) => false;
            public string GetString(string k, string fb) => fb;
            public void SetString(string k, string v) { }
            public void DeleteKey(string k) { }
        }

        static IGamePlatform NewCrazy(AdFake f, float timeout)
        {
            var t = AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
                .First(x => x.Name == "CrazyGamesPlatform");
            var p = (IGamePlatform)Activator.CreateInstance(t, f);
            t.GetField("AdStartTimeoutSeconds").SetValue(p, timeout);
            p.Init(null);
            return p;
        }

        [UnityTest]
        public IEnumerator Watchdog_AdNeverStarts_FailsWithOther_AndClearsBusy()
        {
            var f = new AdFake();
            var p = NewCrazy(f, 0.4f);
            string err = null; int fin = 0;
            p.RequestRewarded(null, e => err = e, () => fin++);
            Assert.IsNull(err);
            float end = Time.realtimeSinceStartup + 4f;
            while (err == null && Time.realtimeSinceStartup < end) yield return null;
            Assert.AreEqual("other", err);

            string err2 = null;
            p.RequestMidgame(null, e => err2 = e, null);
            Assert.IsNull(err2, "busy flag cleared -> new request accepted");
            Assert.AreEqual(2, f.AdCalls);

            f.Finished?.Invoke(); // the SDK was only late; (callbacks of the second request)
            (p as IDisposable)?.Dispose();
        }

        [UnityTest]
        public IEnumerator Watchdog_StaleCallbacksOfTimedOutRequest_AreIgnored()
        {
            var f = new AdFake();
            var p = NewCrazy(f, 0.3f);
            int fin = 0;
            p.RequestRewarded(null, e => { }, () => fin++);
            var staleFinished = f.Finished;
            yield return Wait(0.9f);
            staleFinished();
            Assert.AreEqual(0, fin, "stale finish of the timed-out request is ignored");
            (p as IDisposable)?.Dispose();
        }

        [UnityTest]
        public IEnumerator Watchdog_NeverFiresAfterAdStarted()
        {
            var f = new AdFake();
            var p = NewCrazy(f, 0.3f);
            string err = null; int fin = 0;
            p.RequestRewarded(() => { }, e => err = e, () => fin++);
            f.Started();
            yield return Wait(0.9f);
            Assert.IsNull(err, "an ad that started may run as long as it likes");
            f.Finished();
            Assert.AreEqual(1, fin);
            (p as IDisposable)?.Dispose();
        }

        // 4 ---------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator BootTimeout_PlatformNotReady_RoutesToMenuNotLevel1()
        {
            var catalog = ScriptableObject.CreateInstance<LevelCatalog>();
            catalog.Levels.Add(new LevelCatalog.Entry { SceneName = "Level01", Level = ScriptableObject.CreateInstance<LevelDefinition>() });
            try
            {
                Platform.Use(new SilentPlatform());
                var go = new GameObject("BootTest");
                var boot = go.AddComponent<BootController>();
                boot.InitTimeoutSeconds = 0.4f;
                boot.Catalog = catalog;

                float end = Time.realtimeSinceStartup + 10f;
                while (SceneManager.GetActiveScene().name != "Menu" && SceneManager.GetActiveScene().name != "Level01" &&
                       Time.realtimeSinceStartup < end) yield return null;
                yield return Wait(0.3f);

                Assert.AreEqual("Menu", SceneManager.GetActiveScene().name, "empty pre-init store must not send a returning player into level 1");
            }
            finally { UnityEngine.Object.DestroyImmediate(catalog); }
        }

        // 5 ---------------------------------------------------------------------------------------------

        [Test]
        public void LateReload_ReappliesMusicMute()
        {
            _local.Store.SetString(SaveService.ProgressKey, new ProgressData { MusicMuted = true }.ToJson());
            SaveService.Reload();
            Assert.AreEqual(0f, MusicPlayer.Volume, "cloud music mute must reach the music after reconcile");
            Assert.IsFalse(AudioListener.pause, "mute never uses the listener");

            _local.Store.SetString(SaveService.ProgressKey, new ProgressData { MusicMuted = false }.ToJson());
            SaveService.Reload();
            Assert.Greater(MusicPlayer.Volume, 0f);
        }

        [Test]
        public void LateReload_DuringAd_LeavesListenerToAdService()
        {
            var ads = new ManualAdPlatform { Behaviour = ManualAdPlatform.Mode.Manual };
            Platform.Use(ads);
            AdService.ShowMidgame(() => { });
            ads.Start();
            Assert.IsTrue(AudioListener.pause);
            ads.Store.SetString(SaveService.ProgressKey, new ProgressData { SoundMuted = false }.ToJson());
            SaveService.Reload();
            Assert.IsTrue(AudioListener.pause, "ad owns the listener");
            ads.Finish();
            Assert.IsFalse(AudioListener.pause);
        }
    }
}
