using System.Collections.Generic;
using UnityEngine;

namespace CardboardCrew.Core
{
    public readonly struct ItemCandidate
    {
        public ItemCandidate(int id, Vector3 position, bool reachable, int claimedByNpcId)
        {
            Id = id; Position = position; Reachable = reachable; ClaimedByNpcId = claimedByNpcId;
        }

        public int Id { get; }
        public Vector3 Position { get; }
        public bool Reachable { get; }
        /// <summary>-1 when no NPC is heading for it.</summary>
        public int ClaimedByNpcId { get; }
    }

    /// <summary>Chooses which item an NPC should go for: close, safe, not someone else's, not next to the player.</summary>
    public static class NpcItemPicker
    {
        public static int? Choose(int npcId, Vector3 npcPos, Vector3 playerPos, IReadOnlyList<ItemCandidate> items,
            IReadOnlyList<Vector3> monsterPositions, NpcSkillData skill)
        {
            int? best = null;
            float bestScore = float.MaxValue;
            foreach (var item in items)
            {
                if (!item.Reachable) continue;
                if (item.ClaimedByNpcId != -1 && item.ClaimedByNpcId != npcId) continue;
                if (FlatDistance(item.Position, playerPos) <= skill.YieldRadius) continue;

                float score = FlatDistance(item.Position, npcPos);
                foreach (var m in monsterPositions)
                    if (FlatDistance(item.Position, m) <= skill.DangerRadius) score += skill.DangerWeight;

                if (score < bestScore) { bestScore = score; best = item.Id; }
            }
            return best;
        }

        static float FlatDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
