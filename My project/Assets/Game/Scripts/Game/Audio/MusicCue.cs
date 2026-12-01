using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>Scene component that asks <see cref="MusicPlayer"/> to play this scene's track (a track already playing carries on).</summary>
    public sealed class MusicCue : MonoBehaviour
    {
        public AudioEvent Track;

        void Start() => MusicPlayer.Play(Track);
    }
}
