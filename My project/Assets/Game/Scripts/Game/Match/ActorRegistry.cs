using System.Collections.Generic;
using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>Anything that can tell whether it currently sees a hideable (implemented by monsters).</summary>
    public interface IMonsterSight
    {
        bool CanSeeNow(Hideable target);
        bool IsChasing(Hideable target);
        Vector3 Position { get; }
    }

    /// <summary>Scene-wide lists of live actors. Static so actors can register from Awake without a scene object.</summary>
    public static class ActorRegistry
    {
        static int _nextId = 1;

        public static readonly List<Hideable> Hideables = new List<Hideable>();
        public static readonly List<Collectible> Items = new List<Collectible>();
        public static readonly List<HidingSpot> Spots = new List<HidingSpot>();
        public static readonly List<IMonsterSight> Monsters = new List<IMonsterSight>();

        public static int NextId() => _nextId++;

        public static bool AnyMonsterSees(Hideable target)
        {
            foreach (var m in Monsters) if (m.CanSeeNow(target)) return true;
            return false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetAll()
        {
            Hideables.Clear();
            Items.Clear();
            Spots.Clear();
            Monsters.Clear();
            _nextId = 1;
        }
    }
}
