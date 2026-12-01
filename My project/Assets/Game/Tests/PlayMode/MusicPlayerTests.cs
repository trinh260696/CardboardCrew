using System.Collections;
using System.Collections.Generic;
using CardboardCrew.Core;
using CardboardCrew.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CardboardCrew.Tests.PlayMode
{
    public class MusicPlayerTests
    {
        sealed class MemKv : IKeyValueStore
        {
            readonly Dictionary<string, string> _d = new Dictionary<string, string>();
            public bool HasKey(string k) => _d.ContainsKey(k);
            public string GetString(string k, string fallback) => _d.TryGetValue(k, out var v) ? v : fallback;
            public void SetString(string k, string v) => _d[k] = v;
            public void DeleteKey(string k) => _d.Remove(k);
        }

        AudioCatalog _catalog;
        readonly List<AudioClip> _clips = new List<AudioClip>();

        AudioClip Clip(string name)
        {
            var c = AudioClip.Create(name, 441, 1, 44100, false);
            _clips.Add(c);
            return c;
        }

        [SetUp]
        public void SetUp()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            Platform.ResetForTests();
            SaveService.ResetForTests();
            AudioService.ResetForTests();
            MusicPlayer.ResetForTests();
            Platform.Use(new LocalPlatform { Store = new MemKv() });
            _catalog = ScriptableObject.CreateInstance<AudioCatalog>();
            _catalog.Events.Add(new AudioCatalog.EventEntry { Event = AudioEvent.MusicMenu, Clips = new[] { Clip("test_menu") } });
            _catalog.Events.Add(new AudioCatalog.EventEntry { Event = AudioEvent.MusicLevel, Clips = new[] { Clip("test_level") } });
            _catalog.Events.Add(new AudioCatalog.EventEntry { Event = AudioEvent.Win, Clips = new[] { Clip("test_win") } });
            AudioService.Catalog = _catalog;
        }

        [TearDown]
        public void TearDown()
        {
            AudioListener.pause = false;
            MusicPlayer.ResetForTests();
            AudioService.ResetForTests();
            SaveService.ResetForTests();
            Platform.ResetForTests();
            Object.Destroy(_catalog);
            foreach (var c in _clips) Object.Destroy(c);
            _clips.Clear();
        }

        [UnityTest]
        public IEnumerator Play_SameTrackTwice_StartsOnce()
        {
            MusicPlayer.Play(AudioEvent.MusicMenu);
            MusicPlayer.Play(AudioEvent.MusicMenu);
            yield return null;
            Assert.AreEqual(1, MusicPlayer.StartCount);
            Assert.AreEqual(AudioEvent.MusicMenu, MusicPlayer.CurrentTrack);
        }

        [UnityTest]
        public IEnumerator Play_OtherTrack_Switches()
        {
            MusicPlayer.Play(AudioEvent.MusicMenu);
            MusicPlayer.Play(AudioEvent.MusicLevel);
            yield return null;
            Assert.AreEqual(2, MusicPlayer.StartCount);
            Assert.AreEqual(AudioEvent.MusicLevel, MusicPlayer.CurrentTrack);
        }

        [UnityTest]
        public IEnumerator MusicMuted_VolumeZero_SoundUnaffected()
        {
            AudioService.SetMusicMuted(true);
            Assert.AreEqual(0f, MusicPlayer.Volume);
            int before = AudioService.StartedCount;
            AudioService.Play(AudioEvent.Win);
            yield return null;
            Assert.AreEqual(before + 1, AudioService.StartedCount);
        }

        [UnityTest]
        public IEnumerator MusicMuted_WhilePlaying_SourceVolumeIsZero()
        {
            MusicPlayer.Play(AudioEvent.MusicMenu);
            yield return null;
            var source = GameObject.Find("Music").GetComponent<AudioSource>();
            Assert.AreEqual(1f, source.volume);
            AudioService.SetMusicMuted(true);
            Assert.AreEqual(0f, source.volume);
            Assert.AreEqual(0f, MusicPlayer.Volume);
        }

        [UnityTest]
        public IEnumerator Play_SameTrack_RetriesWhenSourceHasNoClip()
        {
            AudioService.Catalog = null; // catalog missing at first
            MusicPlayer.Play(AudioEvent.MusicMenu);
            yield return null;
            Assert.AreEqual(0, MusicPlayer.StartCount);
            AudioService.Catalog = _catalog;
            MusicPlayer.Play(AudioEvent.MusicMenu);
            yield return null;
            Assert.AreEqual(1, MusicPlayer.StartCount);
        }

        [UnityTest]
        public IEnumerator Play_SameTrack_RetriesWhenSourceWasDestroyed()
        {
            MusicPlayer.Play(AudioEvent.MusicMenu);
            yield return null;
            Assert.AreEqual(1, MusicPlayer.StartCount);
            Object.Destroy(GameObject.Find("Music"));
            yield return null;
            MusicPlayer.Play(AudioEvent.MusicMenu);
            yield return null;
            Assert.AreEqual(2, MusicPlayer.StartCount);
        }

        [UnityTest]
        public IEnumerator SoundMuted_DropsEffects_MusicPlays()
        {
            AudioService.SetSoundMuted(true);
            int before = AudioService.StartedCount;
            AudioService.Play(AudioEvent.Win);
            MusicPlayer.Play(AudioEvent.MusicMenu);
            yield return null;
            Assert.AreEqual(before, AudioService.StartedCount);
            Assert.Greater(MusicPlayer.Volume, 0f);
            Assert.AreEqual(1, MusicPlayer.StartCount);
        }
    }
}
