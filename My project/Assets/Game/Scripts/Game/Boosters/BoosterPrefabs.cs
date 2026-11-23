using System;
using System.Collections.Generic;
using CardboardCrew.Core;
using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>Prefab references used by <see cref="BoosterController"/>; later tasks add more fields.</summary>
    [CreateAssetMenu(menuName = "Cardboard Crew/Booster Prefabs", fileName = "BoosterPrefabs")]
    public sealed class BoosterPrefabs : ScriptableObject
    {
        [Serializable]
        public struct TrapEntry
        {
            public BoosterKind Kind;
            public GameObject Prefab;
        }

        public GameObject BombPrefab;
        public GameObject FoodPrefab;
        /// <summary>Turtle (Spine) shown under the player while riding.</summary>
        public GameObject TurtleRidePrefab;

        public List<TrapEntry> Traps = new List<TrapEntry>();

        public GameObject TrapFor(BoosterKind k)
        {
            foreach (var t in Traps) if (t.Kind == k) return t.Prefab;
            return null;
        }
    }
}
