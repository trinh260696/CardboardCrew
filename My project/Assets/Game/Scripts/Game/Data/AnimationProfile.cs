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

        /// <summary>
        /// Tick when this Spine art is drawn facing the other way from the player/NPC art (the enemies are), so the
        /// character is mirrored the opposite way and faces where it walks.
        /// </summary>
        [Tooltip("Spine art drawn facing the other way (enemies): mirror it the opposite way so it faces where it walks.")]
        public bool ArtFacesOpposite;

        public IReadOnlyDictionary<AnimKey, string[]> ToMap()
        {
            var map = new Dictionary<AnimKey, string[]>();
            foreach (var e in Entries) map[e.Key] = e.Candidates;
            return map;
        }
    }
}
