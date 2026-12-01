using System.Collections.Generic;
using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>Map reveal: an arrow around the player pointing at every item that is still on the map.</summary>
    public sealed class ItemPointers : MonoBehaviour
    {
        public const float Radius = 1.5f;

        public Sprite ArrowSprite;

        float _remaining;
        readonly Dictionary<Collectible, Transform> _arrows = new Dictionary<Collectible, Transform>();
        readonly List<Collectible> _stale = new List<Collectible>();

        public int ActivePointers
        {
            get
            {
                int n = 0;
                foreach (var t in _arrows.Values) if (t != null && t.gameObject.activeSelf) n++;
                return n;
            }
        }

        public void Show(float seconds)
        {
            if (seconds <= 0f) return;
            _remaining += seconds;
            Refresh();
        }

        void Update()
        {
            if (_remaining <= 0f) return;
            _remaining -= Time.deltaTime;
            if (_remaining <= 0f) _remaining = 0f;
            Refresh();
        }

        void Refresh()
        {
            _stale.Clear();
            foreach (var pair in _arrows)
                if (pair.Key == null || pair.Key.Taken || _remaining <= 0f) _stale.Add(pair.Key);
            foreach (var key in _stale)
            {
                if (_arrows.TryGetValue(key, out var t) && t != null) Discard(t);
                _arrows.Remove(key);
            }
            if (_remaining <= 0f) return;

            foreach (var item in ActorRegistry.Items)
            {
                if (item == null || item.Taken) continue;
                if (!_arrows.TryGetValue(item, out var arrow) || arrow == null)
                {
                    arrow = MakeArrow();
                    _arrows[item] = arrow;
                }
                var dir = item.transform.position - transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude < 1e-6f) dir = Vector3.forward;
                dir.Normalize();
                arrow.position = transform.position + dir * Radius + Vector3.up * 0.06f;
                arrow.rotation = Quaternion.Euler(0f, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, 0f) * Quaternion.Euler(90f, 0f, 0f) * Quaternion.Euler(0f, 0f, 90f); // the skin arrow points right (+x); lay it flat with its tip along the direction
            }
        }

        // Deactivate first: Destroy only takes effect at the end of the frame.
        static void Discard(Transform t)
        {
            t.gameObject.SetActive(false);
            Destroy(t.gameObject);
        }

        Transform MakeArrow()
        {
            var go = new GameObject("ItemArrow");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ArrowSprite != null ? ArrowSprite : FallbackSprite.Get();
            // The skin arrow (icon_arrow) keeps its own colours; only the plain white fallback is tinted yellow.
            sr.color = ArrowSprite != null ? Color.white : new Color(1f, 0.85f, 0.2f, 1f);
            return go.transform;
        }

        void OnDestroy()
        {
            foreach (var t in _arrows.Values) if (t != null) Discard(t);
            _arrows.Clear();
        }
    }
}
