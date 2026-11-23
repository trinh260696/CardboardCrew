using System;

namespace CardboardCrew.Core
{
    /// <summary>How smart an NPC is (design 5.3 / 7). Larger radii and weights = more careful NPC.</summary>
    [Serializable]
    public sealed class NpcSkillData
    {
        /// <summary>A monster closer than this makes the NPC run for cover even if it is not being chased.</summary>
        public float AlertRadius;
        /// <summary>A monster this close to an item makes that item look dangerous.</summary>
        public float DangerRadius;
        /// <summary>Extra cost (in metres) per monster guarding an item.</summary>
        public float DangerWeight;
        /// <summary>Seconds without danger before leaving cover.</summary>
        public float CalmDownSeconds;
        /// <summary>Items with the player this close are left to the player.</summary>
        public float YieldRadius = 2f;

        public static NpcSkillData Low() => new NpcSkillData { AlertRadius = 3f, DangerRadius = 3f, DangerWeight = 1f, CalmDownSeconds = 3f, YieldRadius = 2f };
        public static NpcSkillData Mid() => new NpcSkillData { AlertRadius = 5f, DangerRadius = 4f, DangerWeight = 4f, CalmDownSeconds = 2f, YieldRadius = 2f };
        public static NpcSkillData High() => new NpcSkillData { AlertRadius = 7f, DangerRadius = 5f, DangerWeight = 8f, CalmDownSeconds = 1.5f, YieldRadius = 2f };
    }
}
