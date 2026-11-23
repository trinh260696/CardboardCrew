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

    /// <summary>A placed trap monsters may try to walk around.</summary>
    public interface ITrapMarker { Vector3 Position { get; } bool Armed { get; } }

    /// <summary>A placed bomb monsters may flee from.</summary>
    public interface IBombMarker { Vector3 Position { get; } bool Armed { get; } float Radius { get; } }

    /// <summary>Food that lures low-tier monsters.</summary>
    public interface IFoodMarker { Vector3 Position { get; } bool Available { get; } }

    /// <summary>Scene-wide lists of live actors. Static so actors can register from Awake without a scene object.</summary>
    public static class ActorRegistry
    {
        static int _nextId = 1;

        public static readonly List<Hideable> Hideables = new List<Hideable>();
        public static readonly List<Collectible> Items = new List<Collectible>();
        public static readonly List<HidingSpot> Spots = new List<HidingSpot>();
        public static readonly List<IMonsterSight> Monsters = new List<IMonsterSight>();

        public static readonly List<ITrapMarker> Traps = new List<ITrapMarker>();
        public static readonly List<IBombMarker> Bombs = new List<IBombMarker>();
        public static readonly List<IFoodMarker> Foods = new List<IFoodMarker>();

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
            Traps.Clear();
            Bombs.Clear();
            Foods.Clear();
            _nextId = 1;
        }
    }
}
