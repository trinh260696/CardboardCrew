using UnityEngine;
using UnityEngine.UI;

namespace CardboardCrew.Game
{
    /// <summary>Transparent full-screen canvas on top of everything that swallows clicks while an ad is requested / running.</summary>
    public sealed class UiBlocker : MonoBehaviour
    {
        public const int SortOrder = short.MaxValue;

        static UiBlocker _instance;

        public static bool IsShown => _instance != null && _instance.gameObject.activeSelf;

        public static void Show()
        {
            var b = Get(true);
            if (b != null) b.gameObject.SetActive(true);
        }

        public static void Hide()
        {
            var b = Get(false);
            if (b != null) b.gameObject.SetActive(false);
        }

        /// <summary>Removes the blocker (tests).</summary>
        public static void DestroyForTests()
        {
            if (_instance != null) Destroy(_instance.gameObject);
            _instance = null;
        }

        static UiBlocker Get(bool create)
        {
            if (_instance != null) return _instance;
            _instance = FindAnyObjectByType<UiBlocker>(FindObjectsInactive.Include);
            if (_instance != null || !create || !Application.isPlaying) return _instance;

            var go = new GameObject("[UiBlocker]");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<UiBlocker>();
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = SortOrder;
            go.AddComponent<GraphicRaycaster>();
            var img = new GameObject("Catcher").AddComponent<Image>();
            img.transform.SetParent(go.transform, false);
            img.color = new Color(0f, 0f, 0f, 0f);
            img.raycastTarget = true;
            var rt = img.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            go.SetActive(false);
            return _instance;
        }
    }
}
