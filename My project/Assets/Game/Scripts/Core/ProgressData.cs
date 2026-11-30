using System;
using UnityEngine;

namespace CardboardCrew.Core
{
    /// <summary>Persistent player progress (JSON). Unlocking never goes backwards; corrupt data falls back to defaults.</summary>
    [Serializable]
    public sealed class ProgressData
    {
        public int Version = 1;
        /// <summary>0-based index of the highest open level (0 = level 1 only). Winning the last level stores the level count ("all done").</summary>
        public int HighestUnlockedLevel = 0;
        public bool TutorialSeen;
        public bool Muted;
        /// <summary>Language the player picked in the menu (e.g. "vi"); empty = automatic from the locale.</summary>
        public string Language = "";

        public string ToJson() => JsonUtility.ToJson(this);

        public static ProgressData FromJson(string json)
        {
            var p = new ProgressData();
            if (!string.IsNullOrEmpty(json))
            {
                try { JsonUtility.FromJsonOverwrite(json, p); }
                catch (Exception) { p = new ProgressData(); }
            }
            if (p.HighestUnlockedLevel < 0) p.HighestUnlockedLevel = 0;
            return p;
        }

        public void Unlock(int levelIndex)
        {
            if (levelIndex > HighestUnlockedLevel) HighestUnlockedLevel = levelIndex;
        }
    }
}
