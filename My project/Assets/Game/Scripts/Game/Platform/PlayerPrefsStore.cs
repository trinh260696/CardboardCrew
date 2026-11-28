using UnityEngine;

namespace CardboardCrew.Game
{
    public sealed class PlayerPrefsStore : IKeyValueStore
    {
        public bool HasKey(string k) => PlayerPrefs.HasKey(k);
        public string GetString(string k, string fallback) => PlayerPrefs.GetString(k, fallback);

        public void SetString(string k, string v)
        {
            PlayerPrefs.SetString(k, v);
            PlayerPrefs.Save();
        }

        public void DeleteKey(string k)
        {
            PlayerPrefs.DeleteKey(k);
            PlayerPrefs.Save();
        }
    }
}
