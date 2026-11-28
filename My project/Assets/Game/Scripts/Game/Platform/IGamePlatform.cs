using System;

namespace CardboardCrew.Game
{
    /// <summary>Everything the game needs from the host platform (CrazyGames SDK or a local fake).</summary>
    public interface IGamePlatform
    {
        string Name { get; }
        bool IsReady { get; }
        void Init(Action done);
        void GameplayStart();
        void GameplayStop();
        void HappyTime();
        IKeyValueStore Store { get; }
        bool AdblockDetected { get; }
        void RequestRewarded(Action onStarted, Action<string> onError, Action onFinished);
        void RequestMidgame(Action onStarted, Action<string> onError, Action onFinished);
    }
}
