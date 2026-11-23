using CardboardCrew.Core;
using UnityEngine;

namespace CardboardCrew.Game
{
    public enum TrapTrigger { Step, Ranged, Area }

    /// <summary>Data for one kind of player-placed trap (see <see cref="Trap"/>).</summary>
    [CreateAssetMenu(menuName = "Cardboard Crew/Trap Definition", fileName = "TrapDefinition")]
    public sealed class TrapDefinition : ScriptableObject
    {
        public BoosterKind Kind;
        public TrapTrigger Trigger;
        public float Radius = BoosterTuning.TrapTriggerRadius;
        public float StunSeconds = BoosterTuning.TrapStunSeconds;
        public string IdleAnim = "idle";
        public string FireAnim = "attack";
        public bool SpawnsArrow;
        public bool SmokeEffect;
    }
}
