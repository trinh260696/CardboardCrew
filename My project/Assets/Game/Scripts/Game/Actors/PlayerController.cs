using CardboardCrew.Core;
using UnityEngine;
using UnityEngine.AI;

namespace CardboardCrew.Game
{
    /// <summary>Moves the player on the NavMesh, toggles the cardboard box and enters/leaves hiding spots.</summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(Hideable))]
    public sealed class PlayerController : MonoBehaviour
    {
        public const float BaseSpeed = 3.5f;
        public const float BoxSpeedFactor = 0.5f;

        NavMeshAgent _agent;
        Hideable _body;
        CharacterAnimator _animator;
        GameControls _controls;

        readonly System.Collections.Generic.List<ISpeedModifier> _modifiers = new System.Collections.Generic.List<ISpeedModifier>();

        /// <summary>Product of every <see cref="ISpeedModifier"/> on this player (1 when there are none).</summary>
        public float SpeedMultiplier
        {
            get
            {
                GetComponents(_modifiers);
                float m = 1f;
                foreach (var mod in _modifiers) m *= mod.SpeedMultiplier;
                return m;
            }
        }

        public float CurrentSpeed => BaseSpeed * SpeedMultiplier * (_body.UnderBox ? BoxSpeedFactor : 1f);

        /// <summary>True when standing next to a free hiding spot (or already hiding, so the button means "come out").</summary>
        public bool CanHide => _body.InHiding || NearestFreeSpot() != null;

        void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _body = GetComponent<Hideable>();
            _body.Kind = TargetKind.Player;
            _animator = GetComponentInChildren<CharacterAnimator>();
            _agent.updateRotation = false;
            _controls = new GameControls();
            _body.Died += OnDied;
        }

        void OnEnable() => _controls.Enable();
        void OnDisable() => _controls.Disable();
        void OnDestroy() => _controls.Dispose();

        void Update()
        {
            if (_body.IsDead) return;
            if (_controls.ToggleBox.WasPressedThisFrame()) ToggleBox();
            if (_controls.Hide.WasPressedThisFrame()) ToggleHide();
            if (_controls.UseSlot.WasPressedThisFrame()) { var b = GetComponent<BoosterController>(); if (b != null) b.UseSlot(); }
            if (_body.InHiding) { Animate(Vector3.zero); return; }

            // Web builds also read raw browser key events, which survive keyboard tools like UniKey (Telex).
            var raw = WebKeyInput.Combine(_controls.Move.ReadValue<Vector2>(), WebKeyInput.Move);
            var input = Vector2.ClampMagnitude(raw, 1f);
            var move = CameraRelative(input) * (CurrentSpeed * Time.deltaTime);
            if (move.sqrMagnitude > 0f && _agent.isOnNavMesh) _agent.Move(move);
            Animate(move);
        }

        public void ToggleBox()
        {
            if (_body.IsDead || _body.InHiding || IsRiding) return;
            _body.SetBox(!_body.UnderBox);
        }

        bool IsRiding { get { var r = GetComponent<TurtleRide>(); return r != null && r.Riding; } }

        public void ToggleHide()
        {
            if (_body.IsDead || (IsRiding && !_body.InHiding)) return;
            if (_body.InHiding) { _body.ExitHiding(); return; }
            var spot = NearestFreeSpot();
            if (spot != null) _body.TryEnterHiding(spot, ActorRegistry.AnyMonsterSees(_body));
        }

        HidingSpot NearestFreeSpot()
        {
            HidingSpot best = null;
            float bestDist = float.MaxValue;
            foreach (var s in ActorRegistry.Spots)
            {
                if (!s.IsFree) continue;
                var d = s.transform.position - transform.position;
                d.y = 0f;
                float dist = d.magnitude;
                if (dist <= s.UseRadius && dist < bestDist) { best = s; bestDist = dist; }
            }
            return best;
        }

        static Vector3 CameraRelative(Vector2 input)
        {
            var cam = Camera.main;
            if (cam == null) return new Vector3(input.x, 0f, input.y);
            var forward = cam.transform.forward; forward.y = 0f; forward.Normalize();
            var right = cam.transform.right; right.y = 0f; right.Normalize();
            return right * input.x + forward * input.y;
        }

        void Animate(Vector3 move)
        {
            if (_animator == null) return;
            if (IsRiding && _animator.Has(AnimKey.Ride)) _animator.Play(AnimKey.Ride, true);
            else _animator.Play(move.sqrMagnitude > 0.0001f ? (_body.UnderBox ? AnimKey.Walk : AnimKey.Run) : AnimKey.Idle, true);
            _animator.SetFacing(move.x);
        }

        // The match is lost at once (so a later pickup cannot win it); MatchController delays only the freeze.
        void OnDied()
        {
            if (MatchController.Instance != null) MatchController.Instance.OnPlayerCaught();
        }
    }
}
