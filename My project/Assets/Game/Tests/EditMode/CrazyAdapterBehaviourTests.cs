using System;
using System.Collections.Generic;
using System.Linq;
using CardboardCrew.Core;
using CardboardCrew.Game;
using NUnit.Framework;

namespace CardboardCrew.Tests.EditMode
{
    public class CrazyAdapterBehaviourTests
    {
        sealed class Fake : ICrazyBackend
        {
            public bool IsInitialized { get; set; }
            public Action InitDone;
            public Action<bool> AdblockCb;
            public int Starts, Stops, Happy, AdCalls;
            public Action AdStarted, AdFinished;
            public Action<string> AdError;
            public readonly Dictionary<string, string> Data = new Dictionary<string, string>();
            public void Init(Action done) => InitDone = done;
            public void HasAdblock(Action<bool> cb) => AdblockCb = cb;
            public void GameplayStart() => Starts++;
            public void GameplayStop() => Stops++;
            public void HappyTime() => Happy++;
            public void RequestAd(bool r, Action s, Action<string> e, Action f) { AdCalls++; AdStarted = s; AdError = e; AdFinished = f; }
            void Need() { if (!IsInitialized) throw new InvalidOperationException("SDK not initialized"); }
            public bool HasKey(string k) { Need(); return Data.ContainsKey(k); }
            public string GetString(string k, string fb) { Need(); return Data.TryGetValue(k, out var v) ? v : fb; }
            public void SetString(string k, string v) { Need(); Data[k] = v; }
            public void DeleteKey(string k) { Need(); Data.Remove(k); }
            public void CompleteInit() { IsInitialized = true; InitDone?.Invoke(); }
        }

        static Type Find(string name) =>
            AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
                .First(t => t.Name == name);

        static IGamePlatform NewPlatform(Fake f) => (IGamePlatform)Activator.CreateInstance(Find("CrazyGamesPlatform"), f);

        [Test]
        public void SecondAdWhileBusy_ErrorsImmediately_AndFirstStillCompletes()
        {
            var f = new Fake(); var p = NewPlatform(f); p.Init(null); f.CompleteInit();
            string err = null; int fin = 0;
            p.RequestMidgame(null, e => err = e, () => fin++);
            string err2 = null;
            p.RequestMidgame(null, e => err2 = e, null);
            Assert.AreEqual("other", err2);
            Assert.AreEqual(1, f.AdCalls);
            f.AdFinished();
            Assert.AreEqual(1, fin);
            p.RequestMidgame(null, e => err = e, () => fin++);
            Assert.AreEqual(2, f.AdCalls, "flag cleared after finish");
        }

        [Test]
        public void BusyFlagClearedOnError()
        {
            var f = new Fake(); var p = NewPlatform(f); p.Init(null); f.CompleteInit();
            p.RequestRewarded(null, e => { }, null);
            f.AdError("unfilled");
            p.RequestRewarded(null, e => { }, null);
            Assert.AreEqual(2, f.AdCalls);
        }

        [Test]
        public void AdblockErrorCode_SetsAdblockDetected()
        {
            var f = new Fake(); var p = NewPlatform(f); p.Init(null); f.CompleteInit();
            string err = null;
            p.RequestMidgame(null, e => err = e, null);
            f.AdError("adblock");
            Assert.AreEqual("adblock", err);
            Assert.IsTrue(p.AdblockDetected);
        }

        [Test]
        public void StoreBeforeInit_DoesNotThrow_AndFlushesOnInit()
        {
            var f = new Fake(); var p = NewPlatform(f);
            var s = p.Store;
            Assert.AreEqual("fb", s.GetString("a", "fb"));
            Assert.IsFalse(s.HasKey("a"));
            Assert.DoesNotThrow(() => s.SetString("a", "1"));
            Assert.IsTrue(s.HasKey("a"));
            Assert.AreEqual("1", s.GetString("a", "fb"), "read-your-writes before init");
            s.SetString("b", "2"); s.DeleteKey("b");
            Assert.IsFalse(s.HasKey("b"));
            p.Init(null); f.CompleteInit();
            Assert.AreEqual("1", f.Data["a"]);
            Assert.IsFalse(f.Data.ContainsKey("b"));
            s.SetString("c", "3");
            Assert.AreEqual("3", f.Data["c"], "direct after init");
        }

        [Test]
        public void GameplayStartBeforeInit_ReplayedOnInit()
        {
            var f = new Fake(); var p = NewPlatform(f);
            p.GameplayStart();
            Assert.AreEqual(0, f.Starts);
            p.Init(null); f.CompleteInit();
            Assert.AreEqual(1, f.Starts);
        }

        [Test]
        public void GameplayStartThenStopBeforeInit_ReplaysNothing()
        {
            var f = new Fake(); var p = NewPlatform(f);
            p.GameplayStart(); p.GameplayStop();
            p.Init(null); f.CompleteInit();
            Assert.AreEqual(0, f.Starts);
            Assert.AreEqual(0, f.Stops);
        }

        [TearDown] public void Reset() { Platform.ResetForTests(); SaveService.ResetForTests(); }

        [Test]
        public void LateInit_ReconcilesCloudSaves_NeverOverwritesThem()
        {
            var f = new Fake();
            f.Data[SaveService.ProgressKey] = new ProgressData { HighestUnlockedLevel = 4, TutorialSeen = true, MusicMuted = true, SoundMuted = true }.ToJson();
            f.Data[SaveService.BoostersKey] = "TrapBat=3";
            var p = NewPlatform(f);
            Platform.Use(p);
            p.Init(null); // SDK not answered yet: Boot timed out and the game runs on defaults
            Assert.AreEqual(0, SaveService.Progress.HighestUnlockedLevel);
            SaveService.Progress.Unlock(1);
            SaveService.SaveProgress();
            SaveService.SaveBoosters("TrapBat=1;TimeFreeze=2");

            f.CompleteInit();

            var cloud = ProgressData.FromJson(f.Data[SaveService.ProgressKey]);
            Assert.AreEqual(4, cloud.HighestUnlockedLevel);
            Assert.IsTrue(cloud.TutorialSeen);
            Assert.IsTrue(cloud.MusicMuted && cloud.SoundMuted, "mute untouched this session -> cloud value");
            var inv = BoosterInventory.Deserialize(f.Data[SaveService.BoostersKey]);
            Assert.AreEqual(3, inv.Count(BoosterKind.TrapBat));
            Assert.AreEqual(2, inv.Count(BoosterKind.TimeFreeze));
            Assert.AreEqual(4, SaveService.Progress.HighestUnlockedLevel, "SaveService reloaded after merge");
            Assert.IsTrue(SaveService.Progress.TutorialSeen);
        }

        [Test]
        public void LateInit_KeepsLocalMuteChoice()
        {
            var f = new Fake();
            f.Data[SaveService.ProgressKey] = new ProgressData { HighestUnlockedLevel = 2, MusicMuted = true, SoundMuted = true }.ToJson();
            var p = NewPlatform(f);
            Platform.Use(p);
            p.Init(null);
            SaveService.Progress.SoundMuted = false;
            SaveService.NoteSoundMutedChanged();
            SaveService.SaveProgress();
            f.CompleteInit();
            Assert.IsFalse(ProgressData.FromJson(f.Data[SaveService.ProgressKey]).SoundMuted);
            Assert.AreEqual(2, ProgressData.FromJson(f.Data[SaveService.ProgressKey]).HighestUnlockedLevel);
        }

        [Test]
        public void Merge_KeepsOnlyTheFlagChangedThisSession()
        {
            var cloud = new ProgressData { MusicMuted = true, SoundMuted = true }.ToJson();
            var local = new ProgressData { MusicMuted = false, SoundMuted = false }.ToJson();
            SaveService.NoteSoundMutedChanged();
            var merged = ProgressData.FromJson(SaveService.Merge(SaveService.ProgressKey, cloud, local));
            Assert.IsTrue(merged.MusicMuted, "music untouched this session -> cloud value");
            Assert.IsFalse(merged.SoundMuted, "sound changed this session -> local value");
        }

        [Test]
        public void Merge_KeepsOnlyTheMusicFlagChangedThisSession()
        {
            var cloud = new ProgressData { MusicMuted = true, SoundMuted = true }.ToJson();
            var local = new ProgressData { MusicMuted = false, SoundMuted = false }.ToJson();
            SaveService.NoteMusicMutedChanged();
            var merged = ProgressData.FromJson(SaveService.Merge(SaveService.ProgressKey, cloud, local));
            Assert.IsFalse(merged.MusicMuted, "music changed this session -> local value");
            Assert.IsTrue(merged.SoundMuted, "sound untouched this session -> cloud value");
        }

        [Test]
        public void LateAdblockProbeFalse_DoesNotClearAdblockFromAdError()
        {
            var f = new Fake(); var p = NewPlatform(f); p.Init(null); f.CompleteInit();
            p.RequestMidgame(null, e => { }, null);
            f.AdError("adblock");
            f.AdblockCb(false);
            Assert.IsTrue(p.AdblockDetected);
        }
    }
}
