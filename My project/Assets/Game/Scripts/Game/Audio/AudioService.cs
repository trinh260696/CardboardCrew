using System.Collections.Generic;
using CardboardCrew.Core;
using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>
    /// Shared 2D sound playback: a pool of 8 sources, random pick among an event's clips, per-actor voice rate limit.
    /// Missing clips are silent. Music and sound mute live in <see cref="SaveService.Progress"/>; sound mute drops effects here, music mute lives in <see cref="MusicPlayer"/>.
    /// </summary>
    public static class AudioService
    {
        public const int PoolSize = 8;
        public const float VoiceCooldownSeconds = 2.5f;

        public struct PlayRecord
        {
            public AudioEvent? Event; // null for character voices
            public string Voice;      // character folder for voices
        }

        public static AudioCatalog Catalog;

        /// <summary>Test hook: when on, every accepted play request is appended to <see cref="Recorded"/> (even with no clip).</summary>
        public static bool RecordPlays;
        public static readonly List<PlayRecord> Recorded = new List<PlayRecord>();

        /// <summary>Test hook: how many times a pooled source was actually started.</summary>
        public static int StartedCount { get; private set; }

        static readonly VoiceLimiter Limiter = new VoiceLimiter(VoiceCooldownSeconds);
        static AudioSource[] _pool;
        static int _next;

        public static void Play(AudioEvent e, Vector3? at = null)
        {
            if (RecordPlays) Recorded.Add(new PlayRecord { Event = e });
            if (Catalog == null) return;
            Emit(Catalog.ClipsFor(e));
        }

        public static void Voice(string characterFolder, int actorId)
        {
            if (string.IsNullOrEmpty(characterFolder)) return;
            if (!Limiter.TryUse(actorId, Time.unscaledTime)) return;
            if (RecordPlays) Recorded.Add(new PlayRecord { Voice = characterFolder });
            if (Catalog == null) return;
            Emit(Catalog.VoicesFor(characterFolder));
        }

        /// <summary>Applies and saves the player's music mute choice (music volume only; the listener is never touched).</summary>
        public static void SetMusicMuted(bool muted)
        {
            SaveService.Progress.MusicMuted = muted;
            SaveService.NoteMusicMutedChanged();
            SaveService.SaveProgress();
            MusicPlayer.ApplyMute();
        }

        /// <summary>Applies and saves the player's sound-effect mute choice (effects are dropped while it is on).</summary>
        public static void SetSoundMuted(bool muted)
        {
            SaveService.Progress.SoundMuted = muted;
            SaveService.NoteSoundMutedChanged();
            SaveService.SaveProgress();
            MusicPlayer.ApplyMute();
        }

        static void Emit(AudioClip[] clips)
        {
            if (clips == null || clips.Length == 0 || !Application.isPlaying) return;
            // Muted / paused listener: drop the sound, a paused source would fire on unpause and hog the pool.
            if (AudioListener.pause || SaveService.Progress.SoundMuted) return;
            var clip = clips[clips.Length == 1 ? 0 : Random.Range(0, clips.Length)];
            if (clip == null) return;
            var source = NextSource();
            source.clip = clip;
            source.Play();
            StartedCount++;
        }

        static AudioSource NextSource()
        {
            if (_pool == null || _pool[0] == null)
            {
                var go = new GameObject("AudioService");
                Object.DontDestroyOnLoad(go);
                _pool = new AudioSource[PoolSize];
                for (int i = 0; i < PoolSize; i++)
                {
                    var s = go.AddComponent<AudioSource>();
                    s.playOnAwake = false;
                    s.spatialBlend = 0f;
                    _pool[i] = s;
                }
            }
            for (int i = 0; i < PoolSize; i++)
            {
                var s = _pool[(_next + i) % PoolSize];
                if (!s.isPlaying) { _next = (_next + i + 1) % PoolSize; return s; }
            }
            var steal = _pool[_next];
            _next = (_next + 1) % PoolSize;
            return steal;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnLoad() => ResetForTests();

        public static void ResetForTests()
        {
            Catalog = null;
            RecordPlays = false;
            Recorded.Clear();
            StartedCount = 0;
            Limiter.Clear();
            if (_pool != null && _pool[0] != null) Object.Destroy(_pool[0].gameObject);
            _pool = null;
            _next = 0;
        }
    }
}
