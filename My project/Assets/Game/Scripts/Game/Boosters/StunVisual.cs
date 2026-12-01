using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>Stars spinning over a stunned monster's head; shown only while the monster is stunned.</summary>
    public sealed class StunVisual : MonoBehaviour
    {
        public static readonly float Height = CharacterSizes.StunStarsHeight;
        public Sprite StarsSprite;
        public float SpinDegreesPerSecond = 240f;

        MonsterController _monster;
        GameObject _stars;
        float _angle;

        public bool Visible => _stars != null && _stars.activeSelf;

        void Awake()
        {
            _monster = GetComponent<MonsterController>();
            _stars = new GameObject("StunStars");
            _stars.transform.SetParent(transform, false);
            _stars.transform.localPosition = Vector3.up * Height;
            var sr = _stars.AddComponent<SpriteRenderer>();
            sr.sprite = StarsSprite != null ? StarsSprite : FallbackSprite.Get();
            sr.color = new Color(1f, 0.9f, 0.2f, 1f);
            _stars.SetActive(false);
        }

        void Update()
        {
            bool on = _monster != null && _monster.IsStunned;
            if (_stars.activeSelf != on) _stars.SetActive(on);
            if (!on) return;
            _angle += SpinDegreesPerSecond * Time.deltaTime;
            _stars.transform.rotation = Quaternion.Euler(90f, _angle, 0f);
        }

        /// <summary>Show immediately (before the next Update) when a stun starts.</summary>
        public void Show() { if (_stars != null) _stars.SetActive(true); }

        void OnDestroy() { if (_stars != null) Destroy(_stars); }
    }
}
