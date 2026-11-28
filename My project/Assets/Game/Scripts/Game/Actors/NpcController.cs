using System.Collections.Generic;
using CardboardCrew.Core;
using UnityEngine;
using UnityEngine.AI;

namespace CardboardCrew.Game
{
    /// <summary>
    /// Autonomous helper: collects items for the team, runs for cover or ducks under its box when monsters come.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(Hideable))]
    public sealed class NpcController : MonoBehaviour
    {
        public const float ThinkInterval = 0.25f;
        public const float StuckSeconds = 3f;
        public const float StuckProgress = 0.3f;
        public const float ArriveDistance = 0.5f;
        /// <summary>Seconds before an item marked unreachable is tried again.</summary>
        public const float UnreachableForgetSeconds = 10f;

        /// <summary>Which NPC (by id) is heading for which item, so two NPCs don't race for the same one.</summary>
        static readonly Dictionary<int, int> Claims = new Dictionary<int, int>();

        public NpcSkillProfile Skill;
        public float MoveSpeed = 3f;

        public NpcBrain Brain { get; private set; }
        public NpcSkillData SkillData { get; private set; }
        public int? TargetItemId { get; private set; }

        NavMeshAgent _agent;
        Hideable _body;
        CharacterAnimator _animator;
        HidingSpot _spot;
        float _thinkTimer;
        float _sinceThink;
        float _stuckTimer;
        float _bestDistance;
        /// <summary>Item id → time until which it is treated as unreachable.</summary>
        readonly Dictionary<int, float> _unreachableUntil = new Dictionary<int, float>();
        /// <summary>Hiding spot → time until which it is not considered (flee towards it went nowhere).</summary>
        readonly Dictionary<HidingSpot, float> _badSpotUntil = new Dictionary<HidingSpot, float>();
        float _fleeTimer;
        float _fleeBest = float.MaxValue;
        readonly List<ItemCandidate> _candidates = new List<ItemCandidate>();
        readonly List<Vector3> _monsterPositions = new List<Vector3>();
        NavMeshPath _path;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetClaims() => Claims.Clear();

        void Awake()
        {
            _path = new NavMeshPath();
            _agent = GetComponent<NavMeshAgent>();
            _agent.updateRotation = false;
            _agent.speed = MoveSpeed;
            _body = GetComponent<Hideable>();
            _body.Kind = TargetKind.Npc;
            _body.Died += OnDied;
            _animator = GetComponentInChildren<CharacterAnimator>();
            if (Skill != null) Configure(Skill.Data);
        }

        public void Configure(NpcSkillData skill)
        {
            SkillData = skill;
            Brain = new NpcBrain(skill);
        }

        void OnDestroy() => ReleaseClaim();

        void Update()
        {
            if (Brain == null || Brain.State == NpcState.Dead) return;
            float dt = Time.deltaTime;
            _sinceThink += dt;
            _thinkTimer -= dt;

            bool targetGone = Brain.State == NpcState.SeekItem && TargetItemId.HasValue && FindItem(TargetItemId.Value) == null;
            if (_thinkTimer <= 0f || targetGone)
            {
                Think(_sinceThink);
                _sinceThink = 0f;
                _thinkTimer = ThinkInterval;
            }

            if (Brain.State == NpcState.SeekItem) TrackStuck(dt);
            else if (Brain.State == NpcState.Flee) TrackFlee(dt);
            Animate();
        }

        void Think(float dt)
        {
            if (Brain.State == NpcState.Flee && _spot != null && !_body.InHiding &&
                FlatDistance(_spot.EntryPoint, transform.position) <= ArriveDistance)
                _body.TryEnterHiding(_spot, ActorRegistry.AnyMonsterSees(_body));

            if (!_body.InHiding && (_spot == null || !_spot.IsFree)) _spot = NearestFreeSpot();

            var situation = new NpcSituation
            {
                BeingChased = IsBeingChased(),
                NearestMonsterDistance = NearestMonsterDistance(),
                HasFreeHidingSpot = _body.InHiding || _spot != null,
                ReachedHidingSpot = _body.InHiding,
            };
            var before = Brain.State;
            Brain.Tick(dt, situation);
            if (before != NpcState.Flee && Brain.State == NpcState.Flee) CharacterVoice.Say(this, _body.Id);
            Apply();
        }

        void Apply()
        {
            if (Brain.State != NpcState.Flee) { _fleeTimer = 0f; _fleeBest = float.MaxValue; }
            switch (Brain.State)
            {
                case NpcState.SeekItem:
                    if (_body.InHiding) _body.ExitHiding();
                    if (_body.UnderBox) _body.SetBox(false);
                    if (TargetItemId.HasValue && PlayerIsNextTo(TargetItemId.Value)) ReleaseClaim();
                    if (!TargetItemId.HasValue || FindItem(TargetItemId.Value) == null) ChooseItem();
                    var item = TargetItemId.HasValue ? FindItem(TargetItemId.Value) : null;
                    GoTo(item != null ? item.transform.position : (Vector3?)null);
                    break;

                case NpcState.Flee:
                    ReleaseClaim();
                    GoTo(_spot != null ? _spot.EntryPoint : (Vector3?)null);
                    break;

                case NpcState.Hide:
                    GoTo(null);
                    break;

                case NpcState.Boxed:
                    ReleaseClaim();
                    GoTo(null);
                    if (!_body.UnderBox) _body.SetBox(true);
                    break;
            }
        }

        void ChooseItem()
        {
            ReleaseClaim();
            _candidates.Clear();
            foreach (var c in ActorRegistry.Items)
            {
                if (c.Taken) continue;
                bool reachable = !IsMarkedUnreachable(c.Id) && IsReachable(c.transform.position);
                int claimedBy = Claims.TryGetValue(c.Id, out var npcId) ? npcId : -1;
                _candidates.Add(new ItemCandidate(c.Id, c.transform.position, reachable, claimedBy));
            }
            _monsterPositions.Clear();
            foreach (var m in ActorRegistry.Monsters) _monsterPositions.Add(m.Position);

            TargetItemId = NpcItemPicker.Choose(_body.Id, transform.position, PlayerPosition(), _candidates, _monsterPositions, SkillData);
            if (TargetItemId.HasValue)
            {
                Claims[TargetItemId.Value] = _body.Id;
                _bestDistance = float.MaxValue;
                _stuckTimer = 0f;
            }
        }

        void TrackStuck(float dt)
        {
            if (!TargetItemId.HasValue) return;
            var item = FindItem(TargetItemId.Value);
            if (item == null) return;
            if (_agent.pathPending) return;
            // Path length, not straight-line distance: walking around a wall is still progress.
            float d = _agent.hasPath ? RemainingPathLength() : FlatDistance(item.transform.position, transform.position);
            if (d < _bestDistance - StuckProgress)
            {
                _bestDistance = d;
                _stuckTimer = 0f;
                return;
            }
            _stuckTimer += dt;
            if (_stuckTimer >= StuckSeconds)
            {
                _unreachableUntil[TargetItemId.Value] = Time.time + UnreachableForgetSeconds;
                ReleaseClaim();
                ChooseItem();
                var next = TargetItemId.HasValue ? FindItem(TargetItemId.Value) : null;
                GoTo(next != null ? next.transform.position : (Vector3?)null);
            }
        }

        /// <summary>Gives up on a hiding spot it is not getting closer to; with no spot the brain ducks under the box.</summary>
        void TrackFlee(float dt)
        {
            if (_spot == null || _body.InHiding || _agent.pathPending) return;
            float d = _agent.hasPath ? RemainingPathLength() : FlatDistance(_spot.EntryPoint, transform.position);
            if (d < _fleeBest - StuckProgress)
            {
                _fleeBest = d;
                _fleeTimer = 0f;
                return;
            }
            _fleeTimer += dt;
            if (_fleeTimer >= StuckSeconds)
            {
                _badSpotUntil[_spot] = Time.time + UnreachableForgetSeconds;
                _spot = null;
                _fleeTimer = 0f;
                _fleeBest = float.MaxValue;
                _thinkTimer = 0f;
            }
        }

        /// <summary>Length of the agent's current path from where it stands (NavMeshAgent.remainingDistance is Infinity on multi-corner paths).</summary>
        float RemainingPathLength()
        {
            var corners = _agent.path.corners;
            if (corners.Length == 0) return 0f;
            float length = Vector3.Distance(transform.position, corners[0]);
            for (int i = 1; i < corners.Length; i++) length += Vector3.Distance(corners[i - 1], corners[i]);
            return length;
        }

        bool IsMarkedUnreachable(int itemId) =>
            _unreachableUntil.TryGetValue(itemId, out var until) && Time.time < until;

        bool PlayerIsNextTo(int itemId)
        {
            var item = FindItem(itemId);
            return item != null && FlatDistance(item.transform.position, PlayerPosition()) <= SkillData.YieldRadius;
        }

        float PathLength(Vector3 target)
        {
            if (!_agent.isOnNavMesh || !NavMesh.CalculatePath(transform.position, target, NavMesh.AllAreas, _path) ||
                _path.status != NavMeshPathStatus.PathComplete)
                return float.MaxValue;
            float length = 0f;
            var corners = _path.corners;
            for (int i = 1; i < corners.Length; i++) length += Vector3.Distance(corners[i - 1], corners[i]);
            return length;
        }

        void GoTo(Vector3? destination)
        {
            if (!_agent.isOnNavMesh) return;
            if (destination == null) { _agent.isStopped = true; return; }
            _agent.isStopped = false;
            _agent.SetDestination(destination.Value);
        }

        bool IsReachable(Vector3 position) =>
            _agent.isOnNavMesh && NavMesh.CalculatePath(transform.position, position, NavMesh.AllAreas, _path) &&
            _path.status == NavMeshPathStatus.PathComplete;

        bool IsBeingChased()
        {
            foreach (var m in ActorRegistry.Monsters) if (m.IsChasing(_body)) return true;
            return false;
        }

        float NearestMonsterDistance()
        {
            float best = float.MaxValue;
            foreach (var m in ActorRegistry.Monsters)
                best = Mathf.Min(best, FlatDistance(m.Position, transform.position));
            return best;
        }

        HidingSpot NearestFreeSpot()
        {
            // Walking distance along the NavMesh: a spot behind a long wall or on an island is no refuge.
            HidingSpot best = null;
            float bestDist = SkillData.AlertRadius * 2f;
            foreach (var s in ActorRegistry.Spots)
            {
                if (!s.IsFree) continue;
                if (_badSpotUntil.TryGetValue(s, out var until) && Time.time < until) continue;
                if (FlatDistance(s.EntryPoint, transform.position) > bestDist) continue;
                float d = PathLength(s.EntryPoint);
                if (d <= bestDist) { best = s; bestDist = d; }
            }
            if (best != null && best != _spot) { _fleeTimer = 0f; _fleeBest = float.MaxValue; }
            return best;
        }

        static Vector3 PlayerPosition()
        {
            foreach (var h in ActorRegistry.Hideables)
                if (h.Kind == TargetKind.Player && !h.IsDead) return h.transform.position;
            return new Vector3(float.MaxValue / 4f, 0f, float.MaxValue / 4f);
        }

        static Collectible FindItem(int id)
        {
            foreach (var c in ActorRegistry.Items) if (c.Id == id && !c.Taken) return c;
            return null;
        }

        void ReleaseClaim()
        {
            if (TargetItemId.HasValue && Claims.TryGetValue(TargetItemId.Value, out var owner) && owner == _body.Id)
                Claims.Remove(TargetItemId.Value);
            TargetItemId = null;
        }

        /// <summary>Minimum time a dead NPC stays visible (assets without a death animation still show the hit).</summary>
        public const float MinCorpseSeconds = 0.8f;

        void OnDied()
        {
            Brain?.Kill();
            ReleaseClaim();
            if (_agent.isOnNavMesh) _agent.isStopped = true;
            float wait = Mathf.Max(MinCorpseSeconds, _animator != null ? _animator.DurationOf(AnimKey.Die) : 0f);
            StartCoroutine(DisappearAfter(wait));
        }

        // Design 5.3: the NPC dies and disappears; removing the body also frees the path for other agents.
        System.Collections.IEnumerator DisappearAfter(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            gameObject.SetActive(false);
        }

        void Animate()
        {
            if (_animator == null) return;
            var v = _agent.velocity;
            v.y = 0f;
            bool moving = v.sqrMagnitude > 0.01f;
            var key = Brain.State == NpcState.Flee ? AnimKey.Scared : moving ? AnimKey.Run : AnimKey.Idle;
            _animator.Play(key, true);
            _animator.SetFacing(v.x);
        }

        static float FlatDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
