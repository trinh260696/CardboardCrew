using System;
using System.Collections.Generic;
using CardboardCrew.Core;
using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>Per-character mapping from game states to ranked Spine animation names.</summary>
    [CreateAssetMenu(menuName = "CardboardCrew/Animation Profile", fileName = "Anim")]
    public sealed class AnimationProfile : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public AnimKey Key;
            public string[] Candidates;
        }

        public List<Entry> Entries = new List<Entry>();

        public IReadOnlyDictionary<AnimKey, string[]> ToMap()
        {
            var map = new Dictionary<AnimKey, string[]>();
            foreach (var e in Entries) map[e.Key] = e.Candidates;
            return map;
        }
    }
}
