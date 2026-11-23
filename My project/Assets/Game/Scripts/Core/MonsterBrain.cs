using System;
using UnityEngine;

namespace CardboardCrew.Core
{
    public enum MonsterState { Patrol, Chase, Search, Attack, Stunned, Eat }

    /// <summary>
    /// Monster decision state machine (design 5.4). The controller feeds it the target chosen this frame
    /// (or null) and moves the NavMeshAgent according to <see cref="State"/>.
    /// </summary>
    public sealed class MonsterBrain
    {
        public const float AttackSeconds = 0.6f;

        readonly MonsterTierData _tier;
        float _timer;
        int _attackTargetId;

        public MonsterBrain(MonsterTierData tier)
        {
            _tier = tier ?? throw new ArgumentNullException(nameof(tier));
        }

        public MonsterState State { get; private set; } = MonsterState.Patrol;
        public int? TargetId { get; private set; }
        public Vector3 LastKnownPosition { get; private set; }

        public event Action<int> AttackLanded;

        public void Tick(float dt, SeenTarget? target)
        {
            switch (State)
            {
                case MonsterState.Stunned:
                    _timer -= dt;
                    if (_timer <= 0f) EnterPatrol();
                    return;

                case MonsterState.Eat:
                    _timer -= dt;
                    if (_timer <= 0f) EnterPatrol();
                    return;

                case MonsterState.Attack:
                    _timer -= dt;
                    if (_timer <= 0f)
                    {
                        int victim = _attackTargetId;
                        EnterPatrol();
                        AttackLanded?.Invoke(victim);
                    }
                    return;
            }

            if (target.HasValue)
            {
                State = MonsterState.Chase;
                TargetId = target.Value.Id;
                LastKnownPosition = target.Value.Position;
                return;
            }

            switch (State)
            {
                case MonsterState.Chase:
                    TargetId = null;
                    if (_tier.SearchSeconds > 0f)
                    {
                        State = MonsterState.Search;
                        _timer = _tier.SearchSeconds;
                    }
                    else EnterPatrol();
                    break;

                case MonsterState.Search:
                    _timer -= dt;
                    if (_timer <= 0f) EnterPatrol();
                    break;
            }
        }

        public void BeginAttack(int targetId)
        {
            if (State != MonsterState.Chase) return;
            State = MonsterState.Attack;
            _attackTargetId = targetId;
            _timer = AttackSeconds;
        }

        public bool IsEating => State == MonsterState.Eat;

        public void Lure(Vector3 food, float seconds)
        {
            if (!_tier.LuredByFood) return;
            if (State == MonsterState.Stunned || State == MonsterState.Attack) return;
            State = MonsterState.Eat;
            LastKnownPosition = food;
            TargetId = null;
            _timer = seconds;
        }

        /// <summary>Ends a meal early (the food is gone): back to patrol. No effect in any other state.</summary>
        public void EndEat()
        {
            if (State == MonsterState.Eat) EnterPatrol();
        }

        public void Stun(float seconds)
        {
            _timer = State == MonsterState.Stunned ? Math.Max(_timer, seconds) : seconds;
            State = MonsterState.Stunned;
            TargetId = null;
        }

        void EnterPatrol()
        {
            State = MonsterState.Patrol;
            TargetId = null;
            _timer = 0f;
        }
    }
}
