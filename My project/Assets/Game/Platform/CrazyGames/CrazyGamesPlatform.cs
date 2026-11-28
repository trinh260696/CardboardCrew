using System;
using CrazyGames;
using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>IGamePlatform backed by the CrazyGames SDK.</summary>
    public sealed class CrazyGamesPlatform : IGamePlatform
    {
        IKeyValueStore _store;

        public string Name => "CrazyGames";
        public bool IsReady { get; private set; }
        public bool AdblockDetected { get; private set; }
        public IKeyValueStore Store => _store ??= new CrazyGamesStore();

        public void Init(Action done)
        {
            CrazySDK.Init(() =>
            {
                IsReady = true;
                try { CrazySDK.Ad.HasAdblock(b => AdblockDetected = b); }
                catch (Exception e) { Debug.LogException(e); }
                done?.Invoke();
            });
        }

        public void GameplayStart() { if (IsReady) CrazySDK.Game.GameplayStart(); }
        public void GameplayStop() { if (IsReady) CrazySDK.Game.GameplayStop(); }
        public void HappyTime() { if (IsReady) CrazySDK.Game.HappyTime(); }

        public void RequestRewarded(Action onStarted, Action<string> onError, Action onFinished) => Request(CrazyAdType.Rewarded, onStarted, onError, onFinished);
        public void RequestMidgame(Action onStarted, Action<string> onError, Action onFinished) => Request(CrazyAdType.Midgame, onStarted, onError, onFinished);

        static void Request(CrazyAdType type, Action onStarted, Action<string> onError, Action onFinished)
        {
            try
            {
                CrazySDK.Ad.RequestAd(type, onStarted, e => onError?.Invoke(string.IsNullOrEmpty(e?.code) ? "other" : e.code), onFinished);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                onError?.Invoke("other");
            }
        }
    }
}
