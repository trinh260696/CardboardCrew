using CardboardCrew.Core;
using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>A booster lying on the map. Only the player picks it up; a full slot leaves it where it is.</summary>
    public sealed class BoosterPickup : MonoBehaviour
    {
        public const float PickupRadius = 0.7f;

        public BoosterKind Kind = BoosterKind.Bomb;
        public Sprite RingSprite;
        public Sprite IconSprite;

        void Awake()
        {
            if (GetComponentInChildren<SpriteRenderer>(true) != null) return;
            var ring = new GameObject("Ring");
            ring.transform.SetParent(transform, false);
            ring.transform.localPosition = Vector3.up * 0.05f;
            ring.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            ring.AddComponent<SpriteRenderer>().sprite = RingSprite != null ? RingSprite : FallbackSprite.Get();
            var icon = new GameObject("Icon");
            icon.transform.SetParent(transform, false);
            icon.transform.localPosition = Vector3.up * 0.5f;
            icon.transform.localScale = Vector3.one * 0.5f;
            icon.AddComponent<SpriteRenderer>().sprite = IconSprite != null ? IconSprite : FallbackSprite.Get();
            icon.AddComponent<Billboard>();
        }

        void Update()
        {
            foreach (var h in ActorRegistry.Hideables)
            {
                if (h == null || h.IsDead || h.Kind != TargetKind.Player) continue;
                float dx = h.transform.position.x - transform.position.x, dz = h.transform.position.z - transform.position.z;
                if (dx * dx + dz * dz > PickupRadius * PickupRadius) continue;
                var boosters = h.GetComponent<BoosterController>();
                if (boosters != null && boosters.PickUp(Kind)) gameObject.SetActive(false);
                return;
            }
        }
    }
}
