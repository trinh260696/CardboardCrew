using UnityEngine;

namespace CardboardCrew.Game
{
    public sealed class PlayerPrefsBoosterStore : IBoosterStore
    {
        public const string Key = "cc.boosters";

        public string Load() => PlayerPrefs.GetString(Key, "");

        public void Save(string data)
        {
            PlayerPrefs.SetString(Key, data ?? "");
            PlayerPrefs.Save();
        }
    }
}
