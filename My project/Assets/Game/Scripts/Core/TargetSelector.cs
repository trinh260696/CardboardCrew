using System.Collections.Generic;
using UnityEngine;

namespace CardboardCrew.Core
{
    public enum TargetKind { Player, Npc }

    /// <summary>A target a monster can see this frame.</summary>
    public readonly struct SeenTarget
    {
        public SeenTarget(int id, TargetKind kind, Vector3 position, float distance)
        {
            Id = id; Kind = kind; Position = position; Distance = distance;
        }

        public int Id { get; }
        public TargetKind Kind { get; }
        public Vector3 Position { get; }
        public float Distance { get; }
    }

    /// <summary>Monsters always go for the player when they can see them; otherwise the nearest NPC.</summary>
    public static class TargetSelector
    {
        public static SeenTarget? Choose(IReadOnlyList<SeenTarget> seen)
        {
            SeenTarget? best = null;
            foreach (var t in seen)
            {
                if (best == null || Better(t, best.Value)) best = t;
            }
            return best;
        }

        static bool Better(SeenTarget a, SeenTarget b)
        {
            if (a.Kind != b.Kind) return a.Kind == TargetKind.Player;
            return a.Distance < b.Distance;
        }
    }
}
