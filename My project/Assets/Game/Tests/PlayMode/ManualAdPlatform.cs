using System;
using System.Collections.Generic;
using CardboardCrew.Game;

namespace CardboardCrew.Tests.PlayMode
{
    /// <summary>Test platform whose ads are driven by hand (or resolved at once), with an in-memory store.</summary>
    public sealed class ManualAdPlatform : IGamePlatform
    {
        public enum Mode { Finish, Error, Manual, Throw }

        sealed class MemKv : IKeyValueStore
        {
            readonly Dictionary<string, string> _d = new Dictionary<string, string>();
            public bool HasKey(string k) => _d.ContainsKey(k);
            public string GetString(string k, string fallback) => _d.TryGetValue(k, out var v) ? v : fallback;
            public void SetString(string k, string v) => _d[k] = v;
            public void DeleteKey(string k) => _d.Remove(k);
        }

        Action _started, _finished;
        Action<string> _error;

        public Mode Behaviour = Mode.Finish;
        public bool Adblock;
        public int Requests;

        public string Name => "Manual";
        public bool IsReady => true;
        public IKeyValueStore Store { get; } = new MemKv();
        public bool AdblockDetected => Adblock;
        public bool HasPending => _finished != null;

        public void Init(Action done) => done?.Invoke();
        public void GameplayStart() { }
        public void GameplayStop() { }
        public void HappyTime() { }

        public void RequestRewarded(Action onStarted, Action<string> onError, Action onFinished) => Request(onStarted, onError, onFinished);
        public void RequestMidgame(Action onStarted, Action<string> onError, Action onFinished) => Request(onStarted, onError, onFinished);

        void Request(Action onStarted, Action<string> onError, Action onFinished)
        {
            Requests++;
            switch (Behaviour)
            {
                case Mode.Throw: throw new InvalidOperationException("sdk boom");
                case Mode.Error: onError?.Invoke("unfilled"); return;
                case Mode.Finish: onStarted?.Invoke(); onFinished?.Invoke(); return;
                default: _started = onStarted; _error = onError; _finished = onFinished; return;
            }
        }

        /// <summary>Manual mode: the ad really begins.</summary>
        public void Start() => _started?.Invoke();

        /// <summary>Manual mode: the ad runs to the end.</summary>
        public void Finish()
        {
            var f = _finished;
            Clear();
            f?.Invoke();
        }

        /// <summary>Manual mode: the ad fails.</summary>
        public void Fail(string error)
        {
            var e = _error;
            Clear();
            e?.Invoke(error);
        }

        void Clear() { _started = null; _error = null; _finished = null; }
    }
}
