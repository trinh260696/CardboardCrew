using CardboardCrew.Core;
using UnityEngine;

namespace CardboardCrew.Game
{
    [CreateAssetMenu(menuName = "CardboardCrew/NPC Skill", fileName = "NpcSkill")]
    public sealed class NpcSkillProfile : ScriptableObject
    {
        public NpcSkillData Data = NpcSkillData.Mid();
    }
}
