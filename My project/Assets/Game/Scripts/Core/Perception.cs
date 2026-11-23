using UnityEngine;

namespace CardboardCrew.Core
{
    /// <summary>What a monster needs to know about a player or NPC to decide whether it can see or catch it.</summary>
    public struct TargetState
    {
        public Vector3 Position;
        public bool UnderBox;
        public bool InHiding;
        /// <summary>True when some monster was looking at the target as it entered its hiding spot.</summary>
        public bool SeenEnteringHiding;
    }

    /// <summary>Monster sight and catch rules (design 5.2 / 5.4). Works on the XZ plane; height is ignored.</summary>
    public static class Perception
    {
        public static bool CanSee(MonsterTierData tier, Vector3 eye, Vector3 forward, TargetState target, bool lineOfSightClear)
        {
            var toTarget = Flat(target.Position - eye);
            float distance = toTarget.magnitude;
            if (distance > tier.SightRange) return false;

            var look = Flat(forward);
            if (distance > 0.001f && look.sqrMagnitude > 0f &&
                Vector3.Angle(look, toTarget) > tier.SightAngleDegrees * 0.5f)
                return false;

            if (!lineOfSightClear) return false;
            return IsExposedTo(tier, target);
        }

        public static bool CanCatch(MonsterTierData tier, TargetState target) => IsExposedTo(tier, target);

        static bool IsExposedTo(MonsterTierData tier, TargetState target)
        {
            if (target.UnderBox && tier.BlindedByBox) return false;
            if (target.InHiding) return tier.SeesThroughHiding && target.SeenEnteringHiding;
            return true;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
