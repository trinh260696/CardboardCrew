using System;

namespace CardboardCrew.Core
{
    public enum NpcState { SeekItem, Flee, Hide, Boxed, Dead }

    /// <summary>What the NPC controller observed this tick.</summary>
    public struct NpcSituation
    {
        public bool BeingChased;
        public float NearestMonsterDistance;
        public bool HasFreeHidingSpot;
        public bool ReachedHidingSpot;
    }

    /// <summary>NPC survival state machine (design 5.3): collect, run for cover or duck under the box, calm down, repeat.</summary>
    public sealed class NpcBrain
    {
        readonly NpcSkillData _skill;
        float _calm;

        public NpcBrain(NpcSkillData skill)
        {
            _skill = skill ?? throw new ArgumentNullException(nameof(skill));
        }

        public NpcState State { get; private set; } = NpcState.SeekItem;

        public void Kill() => State = NpcState.Dead;

        public void Tick(float dt, NpcSituation s)
        {
            bool danger = s.BeingChased || s.NearestMonsterDistance <= _skill.AlertRadius;
            switch (State)
            {
                case NpcState.SeekItem:
                    if (danger) State = s.HasFreeHidingSpot ? NpcState.Flee : NpcState.Boxed;
                    break;

                case NpcState.Flee:
                    if (s.ReachedHidingSpot) EnterCover(NpcState.Hide);
                    else if (!s.HasFreeHidingSpot) EnterCover(NpcState.Boxed);
                    break;

                case NpcState.Hide:
                case NpcState.Boxed:
                    if (danger) _calm = 0f;
                    else
                    {
                        _calm += dt;
                        if (_calm >= _skill.CalmDownSeconds) State = NpcState.SeekItem;
                    }
                    break;
            }
        }

        void EnterCover(NpcState state)
        {
            State = state;
            _calm = 0f;
        }
    }
}
