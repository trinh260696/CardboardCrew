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
        readonly HashSet<IFoodMarker> _eaten = new HashSet<IFoodMarker>();
        IFoodMarker _eatingFood;
        readonly List<Vector3> _trapScratch = new List<Vector3>();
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
            _eaten.Clear();
            _eatingFood = null;
            Brain = new MonsterBrain(tier);
            Brain.AttackLanded += OnAttackLanded;
            if (_agent != null) _agent.speed = tier.MoveSpeed;
        }

        void OnEnable() { if (!ActorRegistry.Monsters.Contains(this)) ActorRegistry.Monsters.Add(this); }
        void OnDisable() => ActorRegistry.Monsters.Remove(this);

        public const float KnockbackDistance = 1.5f;
        public const float EatReachDistance = 0.8f;

        public bool IsStunned => Brain != null && Brain.State == MonsterState.Stunned;

        public void Stun(float seconds)
        {
            if (Brain == null) return;
            bool wasStunned = IsStunned;
            Brain.Stun(seconds);
            if (!wasStunned && IsStunned) AudioService.Play(AudioEvent.MonsterStunned);
            if (_agent != null && _agent.isOnNavMesh)
            {
                _agent.isStopped = true;
                _agent.velocity = Vector3.zero;
            }
            var visual = GetComponent<StunVisual>();
            if (visual == null) visual = gameObject.AddComponent<StunVisual>();
            visual.Show();
            if (_animator != null) _animator.Play(AnimKey.Stunned, true);
        }

        /// <summary>Shove the monster 1.5 m away from <paramref name="from"/> (onto the NavMesh), then stun it.</summary>
        public void Knockback(Vector3 from, float seconds)
        {
            var away = Flat(transform.position - from);
            if (away.sqrMagnitude < 1e-6f || float.IsNaN(away.x)) away = -_facing;
            var target = transform.position + away * KnockbackDistance;
            if (_agent != null && _agent.isOnNavMesh && NavMesh.SamplePosition(target, out var hit, 2f, NavMesh.AllAreas))
                _agent.Warp(hit.position);
            Stun(seconds);
        }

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

        MonsterState _lastState = MonsterState.Patrol;

        /// <summary>Calls out once when the monster goes from not chasing to chasing.</summary>
        void NoteState()
        {
            var now = Brain.State;
            if (now == MonsterState.Chase && _lastState != MonsterState.Chase) CharacterVoice.Say(this, GetInstanceID());
            _lastState = now;
        }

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

            // The meal is over as soon as the food is gone (expired or destroyed).
            if (_eatingFood != null && Brain.IsEating && FoodGone(_eatingFood)) Brain.EndEat();
            TryLure();
            Brain.Tick(Time.deltaTime, TargetSelector.Choose(_seen));
            NoteState();
            // A finished meal never lures this monster again; one interrupted by a stun does not count, so the food still lures it afterwards.
            if (_eatingFood != null && !Brain.IsEating)
            {
                if (Brain.State != MonsterState.Stunned) _eaten.Add(_eatingFood);
                _eatingFood = null;
            }

            bool playerSeen = false;
            foreach (var s in _seen) if (s.Kind == TargetKind.Player) { playerSeen = true; break; }

            // A turtle rider rams any monster it touches (even one that is eating), unless it is already stunned.
            if (!IsStunned && contact != null && IsRidingTurtle(contact))
            {
                Knockback(contact.transform.position, BoosterTuning.TurtleStunSeconds);
                return;
            }

            // A monster chasing a visible player does not stop for an NPC it brushes against.
            if (Brain.State == MonsterState.Chase && contact != null && (contact.Kind == TargetKind.Player || !playerSeen))
            {
                // Hit whoever is in reach, preferring the player; the brain then commits to that victim.
                Brain.Tick(0f, new SeenTarget(contact.Id, contact.Kind, contact.transform.position, 0f));
                Brain.BeginAttack(contact.Id);
            }

            NoteState();
            Act();
        }

        static bool FoodGone(IFoodMarker food) => !food.Available || !ActorRegistry.Foods.Contains(food);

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
                case MonsterState.Eat:
                    if (FlatDistance(Brain.LastKnownPosition, transform.position) <= EatReachDistance) Stop(AnimKey.Eat, true);
                    else Move(Brain.LastKnownPosition, AnimKey.Walk);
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

        /// <summary>Low-tier monsters drop everything for available food within lure range.</summary>
        void TryLure()
        {
            if (!TierData.LuredByFood || Brain.IsEating) return;
            if (Brain.State == MonsterState.Stunned || Brain.State == MonsterState.Attack) return;
            IFoodMarker best = null;
            float bestDist = BoosterTuning.FoodLureRadius;
            foreach (var f in ActorRegistry.Foods)
            {
                if (!f.Available || _eaten.Contains(f)) continue;
                float d = FlatDistance(f.Position, transform.position);
                if (d <= bestDist) { bestDist = d; best = f; }
            }
            if (best == null) return;
            Brain.Lure(best.Position, BoosterTuning.FoodSeconds);
            if (Brain.IsEating) _eatingFood = best;
        }

        /// <summary>Applies booster avoidance on top of the brain's destination: bombs first, then trap detours.</summary>
        Vector3? Avoid(Vector3? destination)
        {
            if (TierData.AvoidsBombs)
            {
                foreach (var b in ActorRegistry.Bombs)
                {
                    if (!b.Armed) continue;
                    var escape = BombAvoidance.EscapePoint(transform.position, b.Position, b.Radius);
                    if (escape.HasValue) return escape;
                }
            }
            if (!TierData.FooledByTraps && destination.HasValue)
            {
                _trapScratch.Clear();
                foreach (var t in ActorRegistry.Traps) if (t.Armed) _trapScratch.Add(t.Position);
                var detour = TrapAvoidance.Detour(transform.position, destination.Value, _trapScratch, BoosterTuning.TrapTriggerRadius + 0.3f);
                if (detour.HasValue) return detour;
            }
            return destination;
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
            destination = Avoid(destination);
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
                if (!h.IsDead && IsRidingTurtle(h)) { Knockback(h.transform.position, BoosterTuning.TurtleStunSeconds); return; }
                if (!h.IsDead && Perception.CanCatch(TierData, h.ToTargetState())) h.Die();
                return;
            }
        }

        static bool IsRidingTurtle(Hideable h)
        {
            var ride = h.GetComponent<TurtleRide>();
            return ride != null && ride.Riding;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z).normalized;

        static float FlatDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
