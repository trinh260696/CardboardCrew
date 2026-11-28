using System;
using System.Collections.Generic;
using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>Ordered list of playable levels: the scene to load and the rules for each.</summary>
    [CreateAssetMenu(menuName = "CardboardCrew/Level Catalog", fileName = "LevelCatalog")]
    public sealed class LevelCatalog : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public string SceneName;
            public LevelDefinition Level;
        }

        public List<Entry> Levels = new List<Entry>();

        public int Count => Levels != null ? Levels.Count : 0;
    }
}
