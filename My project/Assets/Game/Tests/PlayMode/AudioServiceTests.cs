using System.Collections;
using System.Collections.Generic;
using CardboardCrew.Core;
using CardboardCrew.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CardboardCrew.Tests.PlayMode
{
    public class AudioServiceTests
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
            AudioListener.pause = false;
            Platform.ResetForTests();
            SaveService.ResetForTests();
            AudioService.ResetForTests();
            _kv = new MemKv();
            var local = new LocalPlatform();
            local.Store = _kv;
            Platform.Use(local);
            AudioService.RecordPlays = true;
        }

        [TearDown]
        public void TearDown()
        {
            _world?.Dispose();
            _world = null;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            AudioService.ResetForTests();
            AdService.ResetForTests();
            SaveService.ResetForTests();
            Platform.ResetForTests();
            GameFlow.ResetForTests();
        }

        static IEnumerator Wait(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        [UnityTest]
        public IEnumerator Monster_StartChase_PlaysItsVoiceOnce()
        {
            _world = new TestWorld();
            _world.BakeNavMesh();
            var go = _world.Agent("Monster", new Vector3(0, 0, -5));
            go.transform.rotation = Quaternion.LookRotation(Vector3.forward);
            go.AddComponent<CharacterVoice>().Folder = "Enemy_4";
            var m = go.AddComponent<MonsterController>();
            m.Configure(MonsterTierDefaults.For(3));
            _world.Player(new Vector3(0, 0, 0));

            float end = Time.realtimeSinceStartup + 2f;
            while (Time.realtimeSinceStartup < end) yield return null;

            int count = 0;
            foreach (var r in AudioService.Recorded) if (r.Voice == "Enemy_4") count++;
            Assert.AreEqual(1, count);
        }

        [UnityTest]
        public IEnumerator Mute_SilencesAndPersists()
        {
            AudioService.SetMuted(true);
            yield return null;
            Assert.IsTrue(AudioListener.pause);
            Assert.IsTrue(SaveService.Progress.Muted);
            Assert.IsTrue(ProgressData.FromJson(_kv.GetString(SaveService.ProgressKey, "")).Muted);
            AudioService.SetMuted(false);
            Assert.IsFalse(AudioListener.pause);
            Assert.IsFalse(SaveService.Progress.Muted);
        }

        [UnityTest]
        public IEnumerator MissingClip_IsSilent_NoError()
        {
            AudioService.Play(AudioEvent.TimeWarning); // no catalog at all
            AudioService.Voice("Nobody", 1);
            var catalog = ScriptableObject.CreateInstance<AudioCatalog>();
            AudioService.Catalog = catalog;
            AudioService.Play(AudioEvent.TimeWarning); // catalog without an entry
            AudioService.Voice("Nobody", 2);
            yield return null;
            Object.Destroy(catalog);
            LogAssert.NoUnexpectedReceived();
            Assert.AreEqual(2, AudioService.Recorded.FindAll(r => r.Event == AudioEvent.TimeWarning).Count);
        }

        [UnityTest]
        public IEnumerator Voice_IsRateLimitedPerActor()
        {
            AudioService.Voice("Char_2", 7);
            AudioService.Voice("Char_2", 7);
            AudioService.Voice("Char_2", 8);
            yield return null;
            Assert.AreEqual(2, AudioService.Recorded.Count);
        }
    }
}
