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
            var stored = new ProgressData();
            stored.Unlock(6);
            _kv.SetString(SaveService.ProgressKey, stored.ToJson());
            SaveService.Progress.Unlock(2);
            SaveService.SaveProgress();
            Assert.AreEqual(6, ProgressData.FromJson(_kv.GetString(SaveService.ProgressKey, "")).HighestUnlockedLevel);
            Assert.AreEqual(6, SaveService.Progress.HighestUnlockedLevel);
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
