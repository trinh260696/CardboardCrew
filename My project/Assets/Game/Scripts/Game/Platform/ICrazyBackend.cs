using System;

namespace CardboardCrew.Game
{
    /// <summary>Thin facade over the CrazyGames SDK calls the adapter uses, so the adapter is testable without the SDK.</summary>
    public interface ICrazyBackend
    {
        bool IsInitialized { get; }
        void Init(Action done);
        void HasAdblock(Action<bool> callback);
        void GameplayStart();
        void GameplayStop();
        void HappyTime();
        /// <summary>Errors arrive as the SDK error code string.</summary>
        void RequestAd(bool rewarded, Action onStarted, Action<string> onError, Action onFinished);
        bool HasKey(string k);
        string GetString(string k, string fallback);
        void SetString(string k, string v);
        void DeleteKey(string k);
    }
}
