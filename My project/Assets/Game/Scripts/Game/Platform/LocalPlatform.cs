using System;
using System.Collections;
using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>Platform used in the Editor and tests: PlayerPrefs storage and fake ads on real time.</summary>
    public sealed class LocalPlatform : IGamePlatform, IDisposable
    {
        sealed class Runner : MonoBehaviour { }

        Runner _runner;

        public float AdSeconds = 0.5f;
        /// <summary>Null = decided by the build (ads are only faked in the Editor); tests set it explicitly.</summary>
        public bool? AdsDisabledOverride;
        /// <summary>Null = ads succeed; otherwise the error handed to onError.</summary>
        public string NextAdError;
        public int GameplayStartCount { get; private set; }
        public int GameplayStopCount { get; private set; }
        public int HappyTimeCount { get; private set; }

        public string Name => "Local";
        public bool IsReady { get; private set; }
        public IKeyValueStore Store { get; set; } = new PlayerPrefsStore();
        /// <summary>Tests set this to simulate an ad blocker.</summary>
        public bool Adblock;
        public bool AdblockDetected => Adblock;

        public void Init(Action done)
        {
            IsReady = true;
            done?.Invoke();
        }

        public void GameplayStart() => GameplayStartCount++;
        public void GameplayStop() => GameplayStopCount++;
        public void HappyTime() => HappyTimeCount++;

        public void RequestRewarded(Action onStarted, Action<string> onError, Action onFinished) => FakeAd(onStarted, onError, onFinished);
        public void RequestMidgame(Action onStarted, Action<string> onError, Action onFinished) => FakeAd(onStarted, onError, onFinished);

        bool AdsDisabled => AdsDisabledOverride ?? !Application.isEditor;

        void FakeAd(Action onStarted, Action<string> onError, Action onFinished)
        {
            // A shipped build on a non-SDK host must never hand out free rewards.
            if (AdsDisabled) { onError?.Invoke("adsDisabled"); return; }
            if (NextAdError != null)
            {
                onError?.Invoke(NextAdError);
                return;
            }
            onStarted?.Invoke();
            if (!Application.isPlaying) { onFinished?.Invoke(); return; }
            if (_runner == null)
            {
                var go = new GameObject("[LocalPlatformRunner]") { hideFlags = HideFlags.HideAndDontSave };
                UnityEngine.Object.DontDestroyOnLoad(go);
                _runner = go.AddComponent<Runner>();
            }
            _runner.StartCoroutine(Finish(onFinished));
        }

        IEnumerator Finish(Action onFinished)
        {
            yield return new WaitForSecondsRealtime(AdSeconds);
            onFinished?.Invoke();
        }

        /// <summary>Destroys the hidden runner (and any pending fake ads).</summary>
        public void Dispose()
        {
            if (_runner != null) UnityEngine.Object.Destroy(_runner.gameObject);
            _runner = null;
        }
    }
}
