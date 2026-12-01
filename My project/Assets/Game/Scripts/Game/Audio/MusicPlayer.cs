using CardboardCrew.Core;
using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>
    /// Looping background music on one persistent source. Mute only changes the source volume (never the listener),
    /// so an ad ending can always unpause the listener without un-muting the music.
    /// </summary>
    public static class MusicPlayer
    {
        static AudioSource _source;
        static float _volume = 1f;

        public static AudioEvent? CurrentTrack { get; private set; }

        /// <summary>Test hook: the music volume currently applied (0 while music is muted).</summary>
        public static float Volume => _source != null ? _source.volume : _volume;

        /// <summary>Test hook: how many times a track was actually started.</summary>
        public static int StartCount { get; private set; }

        /// <summary>Starts <paramref name="track"/> unless it is already the current one. A track without a clip silences the source.</summary>
        public static void Play(AudioEvent track)
        {
            // Same track carries on, unless the source is gone or never got a clip (catalog was missing earlier): then try again.
            if (CurrentTrack == track && _source != null && _source.clip != null) return;
            CurrentTrack = track;
            if (!Application.isPlaying) return;
            var source = Source();
            ApplyMute();
            var clips = AudioService.Catalog != null ? AudioService.Catalog.ClipsFor(track) : null;
            if (clips == null || clips.Length == 0 || clips[0] == null)
            {
                source.Stop();
                source.clip = null;
                return;
            }
            source.clip = clips[0];
            source.Play();
            StartCount++;
        }

        /// <summary>Applies the saved music mute choice to the source volume.</summary>
        public static void ApplyMute()
        {
            _volume = SaveService.Progress.MusicMuted ? 0f : 1f;
            if (_source != null) _source.volume = _volume;
        }

        static AudioSource Source()
        {
            if (_source == null)
            {
                var go = new GameObject("Music");
                Object.DontDestroyOnLoad(go);
                _source = go.AddComponent<AudioSource>();
                _source.loop = true;
                _source.spatialBlend = 0f;
                _source.playOnAwake = false;
            }
            return _source;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnLoad() => ResetForTests();

        public static void ResetForTests()
        {
            if (_source != null) Object.Destroy(_source.gameObject);
            _source = null;
            _volume = 1f;
            CurrentTrack = null;
            StartCount = 0;
        }
    }
}
