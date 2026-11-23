using System.Collections;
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
        /// <summary>Time for the death animation to play before the match is lost.</summary>
        public const float DeathDelaySeconds = 1f;

        NavMeshAgent _agent;
        Hideable _body;
        CharacterAnimator _animator;
        GameControls _controls;

        public float CurrentSpeed => _body.UnderBox ? BaseSpeed * BoxSpeedFactor : BaseSpeed;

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
            if (_body.InHiding) { Animate(Vector3.zero); return; }

            var input = Vector2.ClampMagnitude(_controls.Move.ReadValue<Vector2>(), 1f);
            var move = CameraRelative(input) * (CurrentSpeed * Time.deltaTime);
            if (move.sqrMagnitude > 0f && _agent.isOnNavMesh) _agent.Move(move);
            Animate(move);
        }

        public void ToggleBox()
        {
            if (_body.IsDead || _body.InHiding) return;
            _body.SetBox(!_body.UnderBox);
        }

        public void ToggleHide()
        {
            if (_body.IsDead) return;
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
            _animator.Play(move.sqrMagnitude > 0.0001f ? (_body.UnderBox ? AnimKey.Walk : AnimKey.Run) : AnimKey.Idle, true);
            _animator.SetFacing(move.x);
        }

        void OnDied() => StartCoroutine(LoseAfterDeathAnimation());

        IEnumerator LoseAfterDeathAnimation()
        {
            yield return new WaitForSeconds(DeathDelaySeconds);
            if (MatchController.Instance != null) MatchController.Instance.OnPlayerCaught();
        }
    }
}
