using CardboardCrew.Core;
using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>Riding a turtle: x2 speed, no box or hiding, monsters that touch the rider are knocked back and stunned.</summary>
    public sealed class TurtleRide : MonoBehaviour, ISpeedModifier
    {
        public const float BodyLift = CharacterSizes.TurtleBodyLift;

        /// <summary>Optional turtle visual (Spine) spawned under the rider's feet.</summary>
        public GameObject RidePrefab;

        float _remaining;
        GameObject _visual;
        Hideable _body;
        Vector3 _bodyBaseLocal;
        bool _lifted;

        public bool Riding => _remaining > 0f;
        public float SecondsLeft => _remaining;
        public float SpeedMultiplier => Riding ? BoosterTuning.SpeedMultiplier : 1f;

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
        }

        void Update()
        {
            if (!Riding) return;
            _remaining -= Time.deltaTime;
            if (_remaining <= 0f) EndRide();
        }

        void EndRide()
        {
            _remaining = 0f;
            if (_visual != null) _visual.SetActive(false);
            Lower();
        }

        void Lower()
        {
            if (!_lifted) return;
            _lifted = false;
            if (_body != null && _body.BodyVisual != null) _body.BodyVisual.transform.localPosition = _bodyBaseLocal;
        }

        void EnsureVisual()
        {
            if (_visual != null) return;
            _visual = RidePrefab != null ? Instantiate(RidePrefab, transform) : new GameObject("TurtleRide");
            _visual.name = "TurtleRide";
            _visual.transform.SetParent(transform, false);
            _visual.transform.localPosition = Vector3.zero;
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
