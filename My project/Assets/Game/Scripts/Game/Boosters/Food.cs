using CardboardCrew.Core;
using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>Bait dropped on the floor: lures low-tier monsters while available, then disappears.</summary>
    public sealed class Food : MonoBehaviour, IFoodMarker
    {
        public Sprite Sprite;

        public bool Available { get; private set; } = true;
        public Vector3 Position => transform.position;

        float _expireAt;

        void Awake()
        {
            _expireAt = Time.time + BoosterTuning.FoodSeconds;
            if (GetComponentInChildren<SpriteRenderer>() == null)
            {
                var go = new GameObject("Sprite");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = Vector3.up * 0.3f;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = Sprite != null ? Sprite : FallbackSprite.Get();
                go.AddComponent<Billboard>();
            }
        }

        void OnEnable() { if (!ActorRegistry.Foods.Contains(this)) ActorRegistry.Foods.Add(this); }
        void OnDisable() => ActorRegistry.Foods.Remove(this);

        void Update()
        {
            if (Available && Time.time >= _expireAt)
            {
                Available = false;
                Destroy(gameObject);
            }
        }
    }
}
