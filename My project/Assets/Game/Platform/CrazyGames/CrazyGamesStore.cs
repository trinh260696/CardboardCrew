using CrazyGames;

namespace CardboardCrew.Game
{
    /// <summary>IKeyValueStore over CrazySDK.Data (cloud-synced on CrazyGames, localStorage elsewhere).</summary>
    public sealed class CrazyGamesStore : IKeyValueStore
    {
        public bool HasKey(string k) => CrazySDK.Data.HasKey(k);
        public string GetString(string k, string fallback) => CrazySDK.Data.GetString(k, fallback);
        public void SetString(string k, string v) => CrazySDK.Data.SetString(k, v);
        public void DeleteKey(string k) => CrazySDK.Data.DeleteKey(k);
    }
}
