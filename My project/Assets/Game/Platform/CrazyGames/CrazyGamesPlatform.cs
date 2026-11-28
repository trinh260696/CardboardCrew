using System;
using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>IGamePlatform backed by the CrazyGames SDK (through <see cref="ICrazyBackend"/>).</summary>
    public sealed class CrazyGamesPlatform : IGamePlatform
    {
        readonly ICrazyBackend _b;
        readonly CrazyGamesStore _store;

        public CrazyGamesPlatform() : this(new CrazySdkBackend()) { }
        bool _adBusy;
        bool _wantGameplay;

        public CrazyGamesPlatform(ICrazyBackend backend) { _b = backend; _store = new CrazyGamesStore(backend) { Merge = SaveService.Merge }; }

        public string Name => "CrazyGames";
        public bool IsReady { get; private set; }
        public bool AdblockDetected { get; private set; }
        public IKeyValueStore Store => _store;

        public void Init(Action done)
        {
            _b.Init(() =>
            {
                IsReady = true;
                // Cloud saves are merged with whatever the game wrote before the SDK was ready, then the game reloads them.
                bool hadPending = _store.HasPending;
                _store.Flush();
                if (hadPending) SaveService.Invalidate();
                try { _b.HasAdblock(x => { if (x) AdblockDetected = true; }); }
                catch (Exception e) { Debug.LogException(e); }
                // Gameplay started before the SDK was ready (Boot timeout) is replayed now.
                if (_wantGameplay) { try { _b.GameplayStart(); } catch (Exception e) { Debug.LogException(e); } }
                done?.Invoke();
            });
        }

        public void GameplayStart() { _wantGameplay = true; if (IsReady) _b.GameplayStart(); }
        public void GameplayStop() { _wantGameplay = false; if (IsReady) _b.GameplayStop(); }
        public void HappyTime() { if (IsReady) _b.HappyTime(); }

        public void RequestRewarded(Action onStarted, Action<string> onError, Action onFinished) => Request(true, onStarted, onError, onFinished);
        public void RequestMidgame(Action onStarted, Action<string> onError, Action onFinished) => Request(false, onStarted, onError, onFinished);

        void Request(bool rewarded, Action onStarted, Action<string> onError, Action onFinished)
        {
            // The SDK silently ignores a request while one is in flight; callers wait for exactly one outcome.
            if (_adBusy) { onError?.Invoke("other"); return; }
            _adBusy = true;
            try
            {
                _b.RequestAd(rewarded, onStarted,
                    e =>
                    {
                        _adBusy = false;
                        if (e == "adblock") AdblockDetected = true;
                        onError?.Invoke(e);
                    },
                    () => { _adBusy = false; onFinished?.Invoke(); });
            }
            catch (Exception ex)
            {
                _adBusy = false;
                Debug.LogException(ex);
                onError?.Invoke("other");
            }
        }
    }
}
