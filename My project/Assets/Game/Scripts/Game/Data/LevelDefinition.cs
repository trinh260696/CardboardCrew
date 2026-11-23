using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>Rules of one level (design section 7). Map layout lives in the level's scene.</summary>
    [CreateAssetMenu(menuName = "CardboardCrew/Level", fileName = "Level")]
    public sealed class LevelDefinition : ScriptableObject
    {
        public float TimeLimitSeconds = 120f;
        public int TargetItems = 12;
        public NpcSkillProfile NpcSkill;
    }
}
