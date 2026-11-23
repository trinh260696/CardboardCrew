using CardboardCrew.Core;
using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>Temporary x2 run speed with a wind trail behind the player.</summary>
    public sealed class SpeedBoost : MonoBehaviour, ISpeedModifier
    {
        public Sprite WindSprite;

        float _remaining;
        GameObject _trail;
        Vector3 _lastPos;
        Vector3 _dir = Vector3.back;

        public bool Active => _remaining > 0f;
        public float SpeedMultiplier => Active ? BoosterTuning.SpeedMultiplier : 1f;

        public void Activate(float seconds)
        {
            if (seconds <= 0f) return;
            if (!Active) _lastPos = transform.position;
            _remaining += seconds;
            EnsureTrail();
            _trail.SetActive(true);
        }

        void Update()
        {
            if (!Active) return;
            _remaining -= Time.deltaTime;
            if (_remaining <= 0f)
            {
                _remaining = 0f;
                if (_trail != null) _trail.SetActive(false);
                return;
            }
            var delta = transform.position - _lastPos;
            delta.y = 0f;
            if (delta.sqrMagnitude > 1e-6f) _dir = delta.normalized;
            _lastPos = transform.position;
            // The trail sits behind the runner, lying flat on the ground along the run direction.
            _trail.transform.position = transform.position - _dir * 0.8f + Vector3.up * 0.05f;
            _trail.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(_dir.x, _dir.z) * Mathf.Rad2Deg, 0f) * Quaternion.Euler(90f, 0f, 0f);
        }

        void EnsureTrail()
        {
            if (_trail != null) return;
            _trail = new GameObject("WindTrail");
            _trail.transform.SetParent(transform, false);
            var sr = _trail.AddComponent<SpriteRenderer>();
            sr.sprite = WindSprite != null ? WindSprite : FallbackSprite.Get();
            sr.color = new Color(1f, 1f, 1f, 0.8f);
        }

        void OnDestroy() { if (_trail != null) Destroy(_trail); }
    }

    /// <summary>Small white sprite used when no placeholder sprite has been assigned.</summary>
    static class FallbackSprite
    {
        static Sprite _sprite;

        public static Sprite Get()
        {
            if (_sprite != null) return _sprite;
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var px = new Color32[16];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px);
            tex.Apply();
            _sprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            return _sprite;
        }
    }
}
