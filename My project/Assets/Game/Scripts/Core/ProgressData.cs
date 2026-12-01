using System;
using UnityEngine;

namespace CardboardCrew.Core
{
    /// <summary>Persistent player progress (JSON). Unlocking never goes backwards; corrupt data falls back to defaults.</summary>
    [Serializable]
    public sealed class ProgressData
    {
        public int Version = 2;
        /// <summary>0-based index of the highest open level (0 = level 1 only). Winning the last level stores the level count ("all done").</summary>
        public int HighestUnlockedLevel = 0;
        public bool TutorialSeen;
        public bool MusicMuted;
        public bool SoundMuted;
        /// <summary>Legacy v1 single mute flag; only read when Version &lt; 2 to migrate old saves, never written by the game.</summary>
        public bool Muted;
        /// <summary>Language the player picked in the menu (e.g. "vi"); empty = automatic from the locale.</summary>
        public string Language = "";

        public string ToJson() => JsonUtility.ToJson(this);

        public static ProgressData FromJson(string json)
        {
            var p = new ProgressData();
            if (!string.IsNullOrEmpty(json))
            {
                p = new ProgressData { Version = 0 };
                try { JsonUtility.FromJsonOverwrite(json, p); }
                catch (Exception) { p = new ProgressData(); }
                if (p.Version < 2)
                {
                    p.MusicMuted = p.SoundMuted = p.Muted;
                    p.Version = 2;
                }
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
