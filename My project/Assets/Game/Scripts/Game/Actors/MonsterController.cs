using System.Collections.Generic;
using CardboardCrew.Core;
using UnityEngine;
using UnityEngine.AI;

namespace CardboardCrew.Game
{
    /// <summary>
    /// Drives a monster on the NavMesh from <see cref="MonsterBrain"/> decisions: patrol, see, chase, search, attack.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class MonsterController : MonoBehaviour, IMonsterSight
    {
        public const int DefaultWallsLayer = 8;

        public MonsterTierProfile Tier;
        public PatrolRoute Route;
        public LayerMask SightBlockers = 1 << DefaultWallsLayer;
        public float EyeHeight = 1f;
        /// <summary>NavMeshAgents (radius 0.5) keep ~1 m apart, so contact means a bit more than that.</summary>
        public float CatchDistance = 1.2f;
        public float WaypointTolerance = 0.4f;

        public MonsterBrain Brain { get; private set; }
        public MonsterTierData TierData { get; private set; }
        public Vector3 Position => transform.position;

        NavMeshAgent _agent;
        CharacterAnimator _animator;
        Vector3 _facing;
        int _waypoint;
        readonly List<SeenTarget> _seen = new List<SeenTarget>();

        void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _agent.updateRotation = false;
            _animator = GetComponentInChildren<CharacterAnimator>();
            _facing = Flat(transform.forward);
            if (Tier != null) Configure(Tier.Data);
        }

        public void Configure(MonsterTierData tier)
        {
            TierData = tier;
            if (Brain != null) Brain.AttackLanded -= OnAttackLanded;
            Brain = new MonsterBrain(tier);
            Brain.AttackLanded += OnAttackLanded;
            if (_agent != null) _agent.speed = tier.MoveSpeed;
        }

        void OnEnable() { if (!ActorRegistry.Monsters.Contains(this)) ActorRegistry.Monsters.Add(this); }
        void OnDisable() => ActorRegistry.Monsters.Remove(this);

        public bool CanSeeNow(Hideable target)
        {
            if (TierData == null || target == null || target.IsDead) return false;
            if (Brain != null && Brain.State == MonsterState.Stunned) return false;
            var eye = transform.position + Vector3.up * EyeHeight;
            var targetEye = target.transform.position + Vector3.up * EyeHeight;
            bool clear = !Physics.Linecast(eye, targetEye, SightBlockers, QueryTriggerInteraction.Ignore);
            return Perception.CanSee(TierData, eye, _facing, target.ToTargetState(), clear);
        }

        public bool IsChasing(Hideable target) =>
            target != null && Brain != null && Brain.State == MonsterState.Chase && Brain.TargetId == target.Id;

        void Update()
        {
            if (Brain == null) return;

            _seen.Clear();
            Hideable contact = null;
            foreach (var h in ActorRegistry.Hideables)
            {
                if (h.IsDead) continue;
                float distance = FlatDistance(h.transform.position, transform.position);
                bool touching = distance <= CatchDistance && Perception.CanCatch(TierData, h.ToTargetState());
                if (touching || CanSeeNow(h))
                    _seen.Add(new SeenTarget(h.Id, h.Kind, h.transform.position, distance));
                if (touching && (contact == null || h.Kind == TargetKind.Player)) contact = h;
            }

            Brain.Tick(Time.deltaTime, TargetSelector.Choose(_seen));

            bool playerSeen = false;
            foreach (var s in _seen) if (s.Kind == TargetKind.Player) { playerSeen = true; break; }

            // A monster chasing a visible player does not stop for an NPC it brushes against.
            if (Brain.State == MonsterState.Chase && contact != null && (contact.Kind == TargetKind.Player || !playerSeen))
            {
                // Hit whoever is in reach, preferring the player; the brain then commits to that victim.
                Brain.Tick(0f, new SeenTarget(contact.Id, contact.Kind, contact.transform.position, 0f));
                Brain.BeginAttack(contact.Id);
            }

            Act();
        }

        void Act()
        {
            switch (Brain.State)
            {
                case MonsterState.Patrol:
                    Move(NextWaypoint(), AnimKey.Walk);
                    break;
                case MonsterState.Chase:
                case MonsterState.Search:
                    Move(Brain.LastKnownPosition, Brain.State == MonsterState.Chase ? AnimKey.Run : AnimKey.Walk);
                    break;
                case MonsterState.Attack:
                    Stop(AnimKey.Attack, false);
                    break;
                case MonsterState.Stunned:
                    Stop(AnimKey.Stunned, true);
                    break;
            }

            var v = _agent.velocity;
            v.y = 0f;
            if (v.sqrMagnitude > 0.01f) _facing = v.normalized;
            if (_animator != null) _animator.SetFacing(v.x);
        }

        Vector3? NextWaypoint()
        {
            if (Route == null || Route.Points == null || Route.Points.Length == 0) return null;
            var point = Route.Points[_waypoint % Route.Points.Length];
            if (point == null) return null;
            if (FlatDistance(point.position, transform.position) <= WaypointTolerance)
            {
                _waypoint = (_waypoint + 1) % Route.Points.Length;
                point = Route.Points[_waypoint];
            }
            return point.position;
        }

        void Move(Vector3? destination, AnimKey anim)
        {
            if (!_agent.isOnNavMesh) return;
            if (destination == null) { Stop(AnimKey.Idle, true); return; }
            _agent.isStopped = false;
            _agent.SetDestination(destination.Value);
            if (_animator != null) _animator.Play(anim, true);
        }

        void Stop(AnimKey anim, bool loop)
        {
            if (_agent.isOnNavMesh) _agent.isStopped = true;
            if (_animator != null) _animator.Play(anim, loop);
        }

        void OnAttackLanded(int victimId)
        {
            foreach (var h in ActorRegistry.Hideables)
            {
                if (h.Id != victimId) continue;
                if (!h.IsDead && Perception.CanCatch(TierData, h.ToTargetState())) h.Die();
                return;
            }
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z).normalized;

        static float FlatDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
