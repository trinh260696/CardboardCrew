using System;
using System.Collections.Generic;

namespace CardboardCrew.Game
{
    /// <summary>
    /// IKeyValueStore over the SDK data module. Before the SDK is initialized (the SDK throws then) writes and deletes
    /// are kept in memory, reads see them (read-your-writes, so SaveService's read-merge-write holds), and Flush()
    /// replays them into the SDK store once it is ready. Kept in memory rather than PlayerPrefs so cloud data
    /// is never split across two stores.
    /// </summary>
    public sealed class CrazyGamesStore : IKeyValueStore
    {
        readonly ICrazyBackend _b;
        // value null = deleted
        readonly Dictionary<string, string> _pending = new Dictionary<string, string>();

        public CrazyGamesStore() : this(new CrazySdkBackend()) { }
        public CrazyGamesStore(ICrazyBackend backend) { _b = backend; }

        /// <summary>(key, cloudValue, localValue) -> value to store. Used on flush when the cloud already holds the key.</summary>
        public Func<string, string, string, string> Merge;

        public bool HasPending => _pending.Count > 0;

        public void Flush()
        {
            if (!_b.IsInitialized || _pending.Count == 0) return;
            foreach (var kv in _pending)
            {
                if (kv.Value == null) { _b.DeleteKey(kv.Key); continue; }
                var v = kv.Value;
                if (Merge != null && _b.HasKey(kv.Key)) v = Merge(kv.Key, _b.GetString(kv.Key, ""), v) ?? v;
                _b.SetString(kv.Key, v);
            }
            _pending.Clear();
        }

        public bool HasKey(string k)
        {
            if (_b.IsInitialized) { Flush(); return _b.HasKey(k); }
            return _pending.TryGetValue(k, out var v) && v != null;
        }

        public string GetString(string k, string fallback)
        {
            if (_b.IsInitialized) { Flush(); return _b.GetString(k, fallback); }
            return _pending.TryGetValue(k, out var v) && v != null ? v : fallback;
        }

        public void SetString(string k, string v)
        {
            if (_b.IsInitialized) { Flush(); _b.SetString(k, v); } else _pending[k] = v;
        }

        public void DeleteKey(string k)
        {
            if (_b.IsInitialized) { Flush(); _b.DeleteKey(k); } else _pending[k] = null;
        }
    }
}
