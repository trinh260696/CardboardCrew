using System.Collections;
using System.Collections.Generic;
using CardboardCrew.Core;
using CardboardCrew.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CardboardCrew.Tests.PlayMode
{
    public class SaveServiceTests
    {
        sealed class MemKv : IKeyValueStore
        {
            public readonly Dictionary<string, string> D = new Dictionary<string, string>();
            public bool HasKey(string k) => D.ContainsKey(k);
            public string GetString(string k, string fallback) => D.TryGetValue(k, out var v) ? v : fallback;
            public void SetString(string k, string v) => D[k] = v;
            public void DeleteKey(string k) => D.Remove(k);
        }

        MemKv _kv;
        TestWorld _world;

        [SetUp]
        public void SetUp()
        {
            Time.timeScale = 1f;
            Platform.ResetForTests();
            SaveService.ResetForTests();
            BoosterController.ResetDefaults();
            _kv = new MemKv();
            var local = new LocalPlatform();
            local.Store = _kv;
            Platform.Use(local);
        }

        [TearDown]
        public void TearDown()
        {
            _world?.Dispose();
            _world = null;
            Time.timeScale = 1f;
            BoosterController.ResetDefaults();
            SaveService.ResetForTests();
            Platform.ResetForTests();
        }

        [UnityTest]
        public IEnumerator Save_MergesWithStoredHigherUnlock()
        {
            SaveService.Load(); // store empty -> 0
            Assert.AreEqual(0, SaveService.Progress.HighestUnlockedLevel);
            var stored = new ProgressData();
            stored.Unlock(6);
            _kv.SetString(SaveService.ProgressKey, stored.ToJson()); // another session wrote 6 after our load
            SaveService.Progress.Unlock(2);
            SaveService.SaveProgress();
            Assert.AreEqual(6, ProgressData.FromJson(_kv.GetString(SaveService.ProgressKey, "")).HighestUnlockedLevel);
            Assert.AreEqual(6, SaveService.Progress.HighestUnlockedLevel);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Save_MergesTutorialSeenWithOr()
        {
            SaveService.Load();
            var stored = new ProgressData { TutorialSeen = true };
            _kv.SetString(SaveService.ProgressKey, stored.ToJson());
            Assert.IsFalse(SaveService.Progress.TutorialSeen);
            SaveService.SaveProgress();
            Assert.IsTrue(ProgressData.FromJson(_kv.GetString(SaveService.ProgressKey, "")).TutorialSeen);
            yield return null;
        }

        [UnityTest]
        public IEnumerator PlatformSwap_ReloadsProgressFromNewStore()
        {
            var a = new ProgressData();
            a.Unlock(4);
            _kv.SetString(SaveService.ProgressKey, a.ToJson());
            Assert.AreEqual(4, SaveService.Progress.HighestUnlockedLevel);
            var kv2 = new MemKv();
            var b = new ProgressData();
            b.Unlock(9);
            kv2.SetString(SaveService.ProgressKey, b.ToJson());
            var local2 = new LocalPlatform();
            local2.Store = kv2;
            Platform.Use(local2);
            Assert.AreEqual(9, SaveService.Progress.HighestUnlockedLevel);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Boosters_PersistThroughPlatformStore()
        {
            _world = new TestWorld();
            _world.BakeNavMesh();
            _world.Match();
            var player = _world.Player(Vector3.zero);
            var boosters = player.gameObject.AddComponent<BoosterController>();
            BoosterController.Ads = new FakeRewardedAds();
            boosters.WatchAdFor(BoosterKind.TrapBat, null);
            float end = Time.realtimeSinceStartup + 5f;
            while (!_kv.HasKey(SaveService.BoostersKey) && Time.realtimeSinceStartup < end) yield return null;
            StringAssert.Contains("TrapBat=1", _kv.GetString(SaveService.BoostersKey, ""));
        }
    }
}
