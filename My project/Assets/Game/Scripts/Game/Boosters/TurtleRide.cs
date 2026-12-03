using CardboardCrew.Core;
using Spine.Unity;
using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>Riding a turtle: x2 speed, no box or hiding, monsters that touch the rider are knocked back and stunned.</summary>
    public sealed class TurtleRide : MonoBehaviour, ISpeedModifier
    {
        public const float BodyLift = CharacterSizes.TurtleBodyLift;

        /// <summary>Turtle Spine animations: shown standing ("idle"), while the rider moves ("run"), and when it leaves ("attack").</summary>
        public const string IdleAnim = "idle";
        public const string RunAnim = "run";
        public const string LeaveAnim = "attack";
        /// <summary>Horizontal speed (m/s) above which the turtle plays its run animation.</summary>
        public const float RunSpeedThreshold = 0.1f;
        /// <summary>Upper bound for the leave animation, so a long clip never keeps the turtle around.</summary>
        public const float MaxLeaveSeconds = 2f;

        /// <summary>Optional turtle visual (Spine) spawned under the rider's feet.</summary>
        public GameObject RidePrefab;

        float _remaining;
        GameObject _visual;
        SkeletonAnimation _skeleton;
        string _currentAnim;
        float _hideAt = -1f;
        Vector3 _lastPosition;
        Hideable _body;
        Vector3 _bodyBaseLocal;
        bool _lifted;

        public bool Riding => _remaining > 0f;
        public float SecondsLeft => _remaining;
        public float SpeedMultiplier => Riding ? BoosterTuning.SpeedMultiplier : 1f;
        /// <summary>True while the turtle is still shown after the ride, playing its leave animation.</summary>
        public bool Leaving => !Riding && _hideAt >= 0f;
        /// <summary>The turtle animation last started ("idle", "run" or "attack"); null before the first ride.</summary>
        public string CurrentAnim => _currentAnim;

        /// <summary>Turtle animation for a riding frame: run while the rider moves faster than the threshold, else idle.</summary>
        public static string RideAnim(float horizontalSpeed) => horizontalSpeed > RunSpeedThreshold ? RunAnim : IdleAnim;

        public void Ride(float seconds)
        {
            if (seconds <= 0f) return;
            bool starting = !Riding;
            _remaining += seconds;
            if (!starting) return;
            _body = GetComponent<Hideable>();
            if (_body != null)
            {
                _body.SetBox(false);
                if (_body.BodyVisual != null && !_lifted)
                {
                    _bodyBaseLocal = _body.BodyVisual.transform.localPosition;
                    _body.BodyVisual.transform.localPosition = _bodyBaseLocal + Vector3.up * BodyLift;
                    _lifted = true;
                }
            }
            EnsureVisual();
            _visual.SetActive(true);
            _hideAt = -1f;
            _lastPosition = transform.position;
            _currentAnim = null;
            PlayAnim(IdleAnim, true);
        }

        void Update()
        {
            if (Riding)
            {
                _remaining -= Time.deltaTime;
                if (_remaining <= 0f) EndRide();
                return;
            }
            if (_hideAt >= 0f && Time.time >= _hideAt)
            {
                _hideAt = -1f;
                if (_visual != null) _visual.SetActive(false);
            }
        }

        void LateUpdate()
        {
            if (!Riding) return;
            var delta = transform.position - _lastPosition;
            _lastPosition = transform.position;
            delta.y = 0f;
            float dt = Time.deltaTime;
            float speed = dt > 0f ? delta.magnitude / dt : 0f;
            PlayAnim(RideAnim(speed), true);
            if (_skeleton != null && _skeleton.Skeleton != null && dt > 0f)
                _skeleton.Skeleton.ScaleX = CharacterAnimator.FacingScaleX(delta.x / dt, false, _skeleton.Skeleton.ScaleX);
        }

        void EndRide()
        {
            _remaining = 0f;
            Lower();
            float leave = PlayAnim(LeaveAnim, false);
            if (leave > 0f) _hideAt = Time.time + Mathf.Min(leave, MaxLeaveSeconds);
            else if (_visual != null) _visual.SetActive(false);
        }

        void Lower()
        {
            if (!_lifted) return;
            _lifted = false;
            if (_body != null && _body.BodyVisual != null) _body.BodyVisual.transform.localPosition = _bodyBaseLocal;
        }

        /// <summary>Starts <paramref name="anim"/> on the turtle skeleton if it has it; returns its duration (0 if not played).</summary>
        float PlayAnim(string anim, bool loop)
        {
            if (anim == _currentAnim) return 0f;
            _currentAnim = anim;
            if (_skeleton == null) return 0f;
            if (!_skeleton.valid) _skeleton.Initialize(false);
            var data = _skeleton.Skeleton != null ? _skeleton.Skeleton.Data : null;
            var a = data != null ? data.FindAnimation(anim) : null;
            if (a == null) return 0f;
            _skeleton.AnimationState.SetAnimation(0, anim, loop);
            return a.Duration;
        }

        void EnsureVisual()
        {
            if (_visual != null) return;
            _visual = RidePrefab != null ? Instantiate(RidePrefab, transform) : new GameObject("TurtleRide");
            _visual.name = "TurtleRide";
            _visual.transform.SetParent(transform, false);
            _visual.transform.localPosition = Vector3.zero;
            _skeleton = _visual.GetComponentInChildren<SkeletonAnimation>(true);
            if (RidePrefab == null)
            {
                var sr = _visual.AddComponent<SpriteRenderer>();
                sr.sprite = FallbackSprite.Get();
                sr.color = new Color(0.3f, 0.7f, 0.3f, 1f);
                _visual.transform.localScale = new Vector3(0.8f, 0.5f, 1f);
                _visual.AddComponent<Billboard>();
            }
        }

        void OnDestroy()
        {
            if (_visual != null) Destroy(_visual);
        }
    }
}
