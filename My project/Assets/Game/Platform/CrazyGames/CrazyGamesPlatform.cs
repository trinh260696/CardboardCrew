using System;
using System.Collections;
using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>IGamePlatform backed by the CrazyGames SDK (through <see cref="ICrazyBackend"/>).</summary>
    public sealed class CrazyGamesPlatform : IGamePlatform, IDisposable
    {
        readonly ICrazyBackend _b;
        readonly CrazyGamesStore _store;

        public CrazyGamesPlatform() : this(new CrazySdkBackend()) { }
        /// <summary>Real-time limit for the SDK to report the ad as started; it can stay silent (injectable for tests).</summary>
        public float AdStartTimeoutSeconds = 60f;
        sealed class Runner : MonoBehaviour { }

        Runner _runner;
        int _adToken;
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
                try { _store.Flush(); SaveService.Reload(); }
                catch (Exception e) { Debug.LogException(e); } // a failing reconcile must not stop adblock probe, replay or done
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
            int id = ++_adToken;
            bool started = false;
            // Callbacks of a request that already ended (timed out) are dropped: a newer request may be running.
            try
            {
                _b.RequestAd(rewarded,
                    () => { if (id != _adToken) return; started = true; onStarted?.Invoke(); },
                    e =>
                    {
                        if (id != _adToken) return;
                        _adBusy = false;
                        if (e == "adblock") AdblockDetected = true;
                        onError?.Invoke(e);
                    },
                    () => { if (id != _adToken) return; _adBusy = false; onFinished?.Invoke(); });
                StartWatchdog(id, () => started, onError);
            }
            catch (Exception ex)
            {
                _adBusy = false;
                _adToken++;
                Debug.LogException(ex);
                onError?.Invoke("other");
            }
        }

        // The SDK can stay silent and never call back; fail the ad when it has not started in time (never once it has started).
        void StartWatchdog(int id, Func<bool> hasStarted, Action<string> onError)
        {
            if (!Application.isPlaying || AdStartTimeoutSeconds <= 0f) return;
            if (_runner == null)
            {
                var go = new GameObject("[CrazyGamesPlatformRunner]") { hideFlags = HideFlags.HideAndDontSave };
                UnityEngine.Object.DontDestroyOnLoad(go);
                _runner = go.AddComponent<Runner>();
            }
            _runner.StartCoroutine(Watchdog(id, hasStarted, onError));
        }

        IEnumerator Watchdog(int id, Func<bool> hasStarted, Action<string> onError)
        {
            yield return new WaitForSecondsRealtime(AdStartTimeoutSeconds);
            if (id != _adToken || !_adBusy || hasStarted()) yield break;
            _adToken++; // late SDK callbacks of this request are ignored
            _adBusy = false;
            Debug.LogWarning("[CrazyGames] Ad did not start in time; giving up.");
            onError?.Invoke("other");
        }

        /// <summary>Destroys the hidden watchdog runner.</summary>
        public void Dispose()
        {
            if (_runner != null) UnityEngine.Object.Destroy(_runner.gameObject);
            _runner = null;
        }
    }
}
