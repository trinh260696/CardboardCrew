using System;
using CardboardCrew.Core;
using UnityEngine;
using UnityEngine.AI;

namespace CardboardCrew.Game
{
    /// <summary>
    /// A player or NPC body that monsters can see, chase and kill. Owns the cardboard-box and hiding-spot state.
    /// </summary>
    public sealed class Hideable : MonoBehaviour
    {
        public TargetKind Kind = TargetKind.Npc;
        /// <summary>Optional child shown while the box is on.</summary>
        public GameObject BoxVisual;
        /// <summary>Optional child holding the character art; hidden while inside a hiding spot.</summary>
        public GameObject BodyVisual;

        public int Id { get; private set; }
        public bool UnderBox { get; private set; }
        public bool InHiding => CurrentSpot != null;
        public bool SeenEnteringHiding { get; private set; }
        public bool IsDead { get; private set; }
        public HidingSpot CurrentSpot { get; private set; }

        public event Action Died;

        CharacterAnimator _animator;

        void Awake()
        {
            Id = ActorRegistry.NextId();
            _animator = GetComponentInChildren<CharacterAnimator>();
            if (BoxVisual != null) BoxVisual.SetActive(false);
        }

        void OnEnable() { if (!IsDead && !ActorRegistry.Hideables.Contains(this)) ActorRegistry.Hideables.Add(this); }
        void OnDisable() => ActorRegistry.Hideables.Remove(this);

        public TargetState ToTargetState() => new TargetState
        {
            Position = transform.position,
            UnderBox = UnderBox,
            InHiding = InHiding,
            SeenEnteringHiding = SeenEnteringHiding,
        };

        public void SetBox(bool on)
        {
            if (IsDead || InHiding) on = false;
            UnderBox = on;
            if (BoxVisual != null) BoxVisual.SetActive(on);
            if (BodyVisual != null && !InHiding) BodyVisual.SetActive(!on);
        }

        public bool TryEnterHiding(HidingSpot spot, bool seenByAnyMonster)
        {
            if (IsDead || InHiding || spot == null || !spot.TryOccupy(this)) return false;
            SetBox(false);
            CurrentSpot = spot;
            SeenEnteringHiding = seenByAnyMonster;
            var agent = GetComponent<NavMeshAgent>();
            if (agent != null && agent.isOnNavMesh) agent.Warp(spot.EntryPoint);
            else transform.position = spot.EntryPoint;
            if (BodyVisual != null) BodyVisual.SetActive(false);
            return true;
        }

        public void ExitHiding()
        {
            if (!InHiding) return;
            CurrentSpot.Release(this);
            CurrentSpot = null;
            SeenEnteringHiding = false;
            if (BodyVisual != null) BodyVisual.SetActive(true);
        }

        public void Die()
        {
            if (IsDead) return;
            ExitHiding();
            SetBox(false);
            IsDead = true;
            ActorRegistry.Hideables.Remove(this);
            var agent = GetComponent<NavMeshAgent>();
            if (agent != null && agent.isOnNavMesh) agent.isStopped = true;
            if (_animator != null) _animator.Play(AnimKey.Die, false);
            Died?.Invoke();
        }
    }
}
