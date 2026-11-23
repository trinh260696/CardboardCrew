using CardboardCrew.Core;
using UnityEngine;

namespace CardboardCrew.Game
{
    [CreateAssetMenu(menuName = "CardboardCrew/Monster Tier", fileName = "Tier")]
    public sealed class MonsterTierProfile : ScriptableObject
    {
        public MonsterTierData Data = MonsterTierDefaults.For(0);
    }
}
