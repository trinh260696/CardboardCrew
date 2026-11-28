using System;
using CrazyGames;

namespace CardboardCrew.Game
{
    /// <summary>Default backend: forwards to the real CrazySDK.</summary>
    public sealed class CrazySdkBackend : ICrazyBackend
    {
        public bool IsInitialized => CrazySDK.IsInitialized;
        public void Init(Action done) => CrazySDK.Init(done);
        public void HasAdblock(Action<bool> callback) => CrazySDK.Ad.HasAdblock(callback);
        public void GameplayStart() => CrazySDK.Game.GameplayStart();
        public void GameplayStop() => CrazySDK.Game.GameplayStop();
        public void HappyTime() => CrazySDK.Game.HappyTime();

        public void RequestAd(bool rewarded, Action onStarted, Action<string> onError, Action onFinished) =>
            CrazySDK.Ad.RequestAd(rewarded ? CrazyAdType.Rewarded : CrazyAdType.Midgame, onStarted,
                e => onError?.Invoke(string.IsNullOrEmpty(e?.code) ? "other" : e.code), onFinished);

        public bool HasKey(string k) => CrazySDK.Data.HasKey(k);
        public string GetString(string k, string fallback) => CrazySDK.Data.GetString(k, fallback);
        public void SetString(string k, string v) => CrazySDK.Data.SetString(k, v);
        public void DeleteKey(string k) => CrazySDK.Data.DeleteKey(k);
    }
}
