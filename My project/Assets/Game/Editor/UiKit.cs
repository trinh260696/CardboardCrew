using UnityEngine;
using UnityEngine.UI;

namespace CardboardCrew.EditorTools
{
    /// <summary>Skinned UI widgets built from the Assets/UI sprites (popup frame, icon button).</summary>
    public static class UiKit
    {
        public struct PopupParts
        {
            public GameObject Root;
            public RectTransform Body;
            public Text Title;
            public Button Close;
        }

        /// <summary>Icon-only button: height as given, width from the image aspect ratio.</summary>
        public static Button IconButton(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 pos, float height)
        {
            var width = height * sprite.rect.width / sprite.rect.height;
            var go = LevelSceneKit.Panel(parent, name, Color.white, anchor, pos, new Vector2(width, height));
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            return go.AddComponent<Button>();
        }

        /// <summary>
        /// Full-screen dim overlay (swallows clicks) holding a Popup-skinned body, an optional title plaque on its top edge
        /// (titleKey null = none) and an optional close button on its top-right corner.
        /// </summary>
        public static PopupParts Popup(Transform parent, string name, Font font, string titleKey, Vector2 size, bool withClose)
        {
            var root = LevelSceneKit.Panel(parent, name, new Color(0, 0, 0, 0.6f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one);
            var rootRt = (RectTransform)root.transform;
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = rootRt.offsetMax = Vector2.zero;

            var body = LevelSceneKit.Panel(root.transform, "Body", Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, size);
            var bodyImage = body.GetComponent<Image>();
            bodyImage.sprite = UiSkin.Get(UiSkin.Popup);
            bodyImage.type = Image.Type.Sliced;

            var parts = new PopupParts { Root = root, Body = (RectTransform)body.transform };

            if (titleKey != null)
            {
                var plaque = UiSkin.Get(UiSkin.TitleBox);
                var w = Mathf.Min(plaque.rect.width, size.x * 0.7f);
                var h = plaque.rect.height * w / plaque.rect.width;
                var box = LevelSceneKit.Panel(body.transform, "Title Box", Color.white, new Vector2(0.5f, 1f), new Vector2(0, h * 0.1f), new Vector2(w, h)); // straddles the top edge (spec 6.2), mostly above it
                var boxImage = box.GetComponent<Image>();
                boxImage.sprite = plaque;
                boxImage.type = Image.Type.Sliced;
                parts.Title = LevelSceneKit.Localize(LevelSceneKit.Label(box.transform, "Title", font, 56, new Vector2(0.5f, 0.5f), Vector2.zero, ""), titleKey);
                parts.Title.GetComponent<Outline>().effectColor = new Color(0.35f, 0.18f, 0.05f, 1f); // white text, brown outline (spec 6.2)
                parts.Title.rectTransform.sizeDelta = new Vector2(w * 0.85f, h * 0.7f);
                parts.Title.horizontalOverflow = HorizontalWrapMode.Wrap;
                parts.Title.resizeTextForBestFit = true; // long translations shrink to fit the plaque
                parts.Title.resizeTextMinSize = 24;
                parts.Title.resizeTextMaxSize = parts.Title.fontSize;
            }

            if (withClose)
                parts.Close = IconButton(body.transform, "Close", UiSkin.Get(UiSkin.Close), new Vector2(1f, 1f), new Vector2(-20, -20), 90f);

            return parts;
        }
    }
}
