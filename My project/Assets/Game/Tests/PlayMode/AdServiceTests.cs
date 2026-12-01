using System.Collections;
using CardboardCrew.Core;
using CardboardCrew.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CardboardCrew.Tests.PlayMode
{
    public class AdServiceTests
    {
        sealed class MemoryBoosterStore : IBoosterStore
        {
            string _d = "";
            public string Load() => _d;
            public void Save(string data) => _d = data;
        }

        ManualAdPlatform _manual;
        GameObject _barRoot, _holder;
        TestWorld _world;

        [SetUp]
        public void SetUp()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            Platform.ResetForTests();
            SaveService.ResetForTests();
            AdService.ResetForTests();
            _manual = new ManualAdPlatform { Behaviour = ManualAdPlatform.Mode.Manual };
            Platform.Use(_manual);
        }

        [TearDown]
        public void TearDown()
        {
            if (_barRoot != null) Object.Destroy(_barRoot);
            if (_holder != null) Object.Destroy(_holder);
            _barRoot = _holder = null;
            _world?.Dispose();
            _world = null;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            AdService.ResetForTests();
            MusicPlayer.ResetForTests();
            UiBlocker.DestroyForTests();
            BoosterController.ResetDefaults();
            SaveService.ResetForTests();
            Platform.ResetForTests();
        }

        static IEnumerator WaitUntilRealtime(System.Func<bool> cond, float maxSeconds)
        {
            float end = Time.realtimeSinceStartup + maxSeconds;
            while (!cond() && Time.realtimeSinceStartup < end) yield return null;
        }

        [UnityTest]
        public IEnumerator Rewarded_Success_BlocksUiPausesThenRewards()
        {
            bool? reward = null;
            AdService.ShowRewarded(r => reward = r);
            Assert.IsTrue(AdService.Busy);
            Assert.IsTrue(UiBlocker.IsShown);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsNull(reward);
            yield return null;
            Assert.IsTrue(UiBlocker.IsShown, "blocker must stay up while the ad runs");

            _manual.Start();
            _manual.Finish();
            Assert.AreEqual(true, reward);
            Assert.IsFalse(UiBlocker.IsShown);
            Assert.IsFalse(AdService.Busy);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator Rewarded_Error_NoReward_UnblocksAndResumes()
        {
            var local = new LocalPlatform { NextAdError = "unfilled" };
            Platform.Use(local);
            bool? reward = null;
            AdService.ShowRewarded(r => reward = r);
            yield return WaitUntilRealtime(() => reward.HasValue, 5f);
            Assert.AreEqual(false, reward);
            Assert.IsFalse(UiBlocker.IsShown);
            Assert.IsFalse(AdService.Busy);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(AudioListener.pause);
        }

        [UnityTest]
        public IEnumerator Rewarded_WhileBusy_Rejected()
        {
            AdService.ShowRewarded(null);
            bool? second = null;
            AdService.ShowRewarded(r => second = r);
            Assert.AreEqual(false, second);
            Assert.AreEqual(1, _manual.Requests);
            Assert.IsTrue(AdService.Busy);
            Assert.AreEqual(0f, Time.timeScale);
            _manual.Finish();
            Assert.AreEqual(1f, Time.timeScale);
            yield return null;
        }

        [UnityTest]
        public IEnumerator AdStart_MutesOnlyWhenStarted()
        {
            AdService.ShowRewarded(null);
            Assert.IsFalse(AudioListener.pause, "must not mute before the ad starts");
            yield return null;
            Assert.IsFalse(AudioListener.pause);
            _manual.Start();
            Assert.IsTrue(AudioListener.pause);
            _manual.Finish();
            Assert.IsFalse(AudioListener.pause);
        }

        [UnityTest]
        public IEnumerator AdStart_ErrorBeforeStart_NeverMutes()
        {
            AdService.ShowRewarded(null);
            _manual.Fail("unfilled");
            Assert.IsFalse(AudioListener.pause);
            yield return null;
            Assert.IsFalse(AudioListener.pause);
        }

        [UnityTest]
        public IEnumerator AdEnd_SoundMutedUser_ListenerResumes_MuteKept()
        {
            SaveService.Progress.SoundMuted = true;
            AdService.ShowRewarded(null);
            _manual.Start();
            _manual.Finish();
            Assert.IsFalse(AudioListener.pause, "mute never uses the listener");
            Assert.IsTrue(SaveService.Progress.SoundMuted, "user mute lost after the ad");
            yield return null;
        }

        [UnityTest]
        public IEnumerator MusicMutedDuringAd_ListenerResumes_MusicStaysSilent()
        {
            AdService.ShowRewarded(null);
            _manual.Start();
            Assert.IsTrue(AudioListener.pause);
            AudioService.SetMusicMuted(true);
            _manual.Finish();
            Assert.IsFalse(AudioListener.pause);
            Assert.AreEqual(0f, MusicPlayer.Volume);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Ad_PlayerUnmuted_ListenerPausedOnlyWhileAdRuns()
        {
            Assert.IsFalse(AudioListener.pause);
            AdService.ShowRewarded(null);
            _manual.Start();
            Assert.IsTrue(AudioListener.pause);
            _manual.Finish();
            Assert.IsFalse(AudioListener.pause);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Midgame_Error_ContinuesFlow()
        {
            var local = new LocalPlatform { NextAdError = "adCooldown" };
            Platform.Use(local);
            bool called = false;
            AdService.ShowMidgame(() => called = true);
            yield return WaitUntilRealtime(() => called, 5f);
            Assert.IsTrue(called);
            Assert.IsFalse(AdService.Busy);
            Assert.IsFalse(UiBlocker.IsShown);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator Midgame_Finish_CallsDoneOnce()
        {
            int calls = 0;
            AdService.ShowMidgame(() => calls++);
            _manual.Start();
            _manual.Finish();
            Assert.AreEqual(1, calls);
            yield return null;
            Assert.AreEqual(1, calls);
        }

        [UnityTest]
        public IEnumerator PlatformReset_MidAd_FailsAdAndUnblocks()
        {
            bool? reward = null;
            AdService.ShowRewarded(r => reward = r);
            _manual.Start();
            Assert.AreEqual(0f, Time.timeScale);
            Platform.Use(new LocalPlatform());
            Assert.AreEqual(false, reward);
            Assert.IsFalse(AdService.Busy);
            Assert.IsFalse(UiBlocker.IsShown);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(AudioListener.pause);
            _manual.Finish(); // the old platform answering late must change nothing
            Assert.AreEqual(false, reward);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Adblock_RejectsAtOnce_WithoutPausing()
        {
            _manual.Adblock = true;
            bool? reward = null;
            AdService.ShowRewarded(r => reward = r);
            Assert.AreEqual(false, reward);
            Assert.AreEqual(0, _manual.Requests);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(UiBlocker.IsShown);
            yield return null;
        }

        [UnityTest]
        public IEnumerator UiBlocker_IsTopmostRaycastCatcher()
        {
            UiBlocker.Show();
            var canvas = Object.FindAnyObjectByType<UiBlocker>().GetComponent<Canvas>();
            Assert.AreEqual(short.MaxValue, canvas.sortingOrder);
            var img = canvas.GetComponentInChildren<Image>();
            Assert.IsTrue(img.raycastTarget);
            Assert.AreEqual(0f, img.color.a);
            UiBlocker.Hide();
            Assert.IsFalse(UiBlocker.IsShown);
            yield return null;
        }

        BoosterBar BuildBar(int n)
        {
            BoosterController.Store = new MemoryBoosterStore();
            _holder = new GameObject("PlayerHolder");
            _holder.AddComponent<BoosterController>();
            _barRoot = new GameObject("Bar", typeof(RectTransform));
            var bar = _barRoot.AddComponent<BoosterBar>();
            bar.Buttons = new Button[n];
            bar.Captions = new Text[n];
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("B" + i, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(_barRoot.transform, false);
                bar.Buttons[i] = go.AddComponent<Button>();
                var t = new GameObject("T", typeof(RectTransform)).AddComponent<Text>();
                t.transform.SetParent(go.transform, false);
                bar.Captions[i] = t;
            }
            return bar;
        }

        [UnityTest]
        public IEnumerator Adblock_FlippingAfterStart_UpdatesBarLive()
        {
            var local = new LocalPlatform();
            Platform.Use(local);
            int n = BoosterCatalog.RewardedKinds.Count;
            var bar = BuildBar(n);
            yield return null;
            yield return null;
            foreach (var b in bar.Buttons) Assert.IsTrue(b.interactable);
            Assert.IsTrue(bar.AdblockNotice == null || !bar.AdblockNotice.gameObject.activeInHierarchy);

            local.Adblock = true;
            yield return null;
            yield return null;
            foreach (var b in bar.Buttons) Assert.IsFalse(b.interactable, "still clickable after adblock detected");
            Assert.IsNotNull(bar.AdblockNotice);
            Assert.IsTrue(bar.AdblockNotice.gameObject.activeInHierarchy);

            local.Adblock = false;
            yield return null;
            yield return null;
            foreach (var b in bar.Buttons) Assert.IsTrue(b.interactable, "not restored after adblock cleared");
            Assert.IsFalse(bar.AdblockNotice.gameObject.activeInHierarchy);
        }

        [UnityTest]
        public IEnumerator Gameplay_StopsOnRequest_StartsAfterAd_WhenMatchPlaying()
        {
            var local = new LocalPlatform { AdSeconds = 0.1f };
            Platform.Use(local);
            _world = new TestWorld();
            _world.Match();
            yield return null;
            Assert.AreEqual(1, local.GameplayStartCount);
            Assert.IsTrue(Platform.Gameplay.Playing);

            bool done = false;
            AdService.ShowRewarded(_ => done = true);
            Assert.IsFalse(Platform.Gameplay.Playing);
            Assert.AreEqual(1, local.GameplayStopCount);
            yield return WaitUntilRealtime(() => done, 5f);
            Assert.IsTrue(done);
            Assert.IsTrue(Platform.Gameplay.Playing);
            Assert.AreEqual(2, local.GameplayStartCount);
            Assert.AreEqual(1, local.GameplayStopCount);
        }

        [UnityTest]
        public IEnumerator Gameplay_NotRestarted_WhenMatchEndedDuringAd()
        {
            var local = new LocalPlatform { AdSeconds = 0.1f };
            Platform.Use(local);
            _world = new TestWorld();
            var match = _world.Match();
            yield return null;
            bool done = false;
            AdService.ShowRewarded(_ => done = true);
            match.Rules.Tick(1000f);
            yield return WaitUntilRealtime(() => done, 5f);
            Assert.IsTrue(done);
            Assert.IsFalse(Platform.Gameplay.Playing);
            Assert.AreEqual(1, local.GameplayStartCount);
            Assert.AreEqual(0f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator PlatformSwapMidAd_MatchPlaying_RestartsGameplayOnNewPlatform()
        {
            Platform.Use(new LocalPlatform());
            _world = new TestWorld();
            _world.Match();
            yield return null;
            AdService.ShowRewarded(null);
            Assert.IsFalse(Platform.Gameplay.Playing);
            var fresh = new LocalPlatform();
            Platform.Use(fresh);
            Assert.IsTrue(Platform.Gameplay.Playing, "tracker left stopped while the match is playing");
            Assert.AreEqual(1, fresh.GameplayStartCount);
        }

        [UnityTest]
        public IEnumerator Mute_ErrorAfterStart_ListenerResumes_MuteKept()
        {
            SaveService.Progress.SoundMuted = true;
            AdService.ShowRewarded(null);
            _manual.Start();
            _manual.Fail("late error");
            Assert.IsFalse(AudioListener.pause);
            Assert.IsTrue(SaveService.Progress.SoundMuted);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Mute_ListenerResumes_WhenPlatformSwappedMidAd()
        {
            AdService.ShowRewarded(null);
            _manual.Start();
            Assert.IsTrue(AudioListener.pause);
            Platform.Use(new ManualAdPlatform()); // the old platform will never answer: the ad ends as failed
            Assert.IsFalse(AudioListener.pause, "listener stuck paused after a platform swap");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Mute_ErrorAfterStart_UnmutedUser_Resumes()
        {
            AdService.ShowRewarded(null);
            _manual.Start();
            Assert.IsTrue(AudioListener.pause);
            _manual.Fail("late error");
            Assert.IsFalse(AudioListener.pause);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Adblock_HidesRewardButtons_ShowsNotice()
        {
            _manual.Adblock = true;
            BoosterController.Store = new MemoryBoosterStore();
            _holder = new GameObject("PlayerHolder");
            _holder.AddComponent<BoosterController>();
            _barRoot = new GameObject("Bar", typeof(RectTransform));
            var bar = _barRoot.AddComponent<BoosterBar>();
            int n = BoosterCatalog.RewardedKinds.Count;
            bar.Buttons = new Button[n];
            bar.Captions = new Text[n];
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("B" + i, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(_barRoot.transform, false);
                bar.Buttons[i] = go.AddComponent<Button>();
                var t = new GameObject("T", typeof(RectTransform)).AddComponent<Text>();
                t.transform.SetParent(go.transform, false);
                bar.Captions[i] = t;
            }
            yield return null; // BoosterBar.Start runs here
            yield return null;
            for (int i = 0; i < n; i++) Assert.IsFalse(bar.Buttons[i].interactable, "button " + i + " still clickable");
            Assert.IsNotNull(bar.AdblockNotice);
            Assert.IsTrue(bar.AdblockNotice.gameObject.activeInHierarchy);
            Assert.AreEqual(Loc.Get(L.BoosterAdsUnavailable), bar.AdblockNotice.text);
        }
    }
}
