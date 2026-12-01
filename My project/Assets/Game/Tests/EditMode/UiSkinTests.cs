using System.Linq;
using System.Reflection;
using CardboardCrew.EditorTools;
using CardboardCrew.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CardboardCrew.Tests
{
    public class UiSkinTests
    {
        GameObject _canvas;

        [TearDown]
        public void TearDown()
        {
            if (_canvas != null) Object.DestroyImmediate(_canvas);
        }

        static string[] AllPngs() =>
            AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/UI" }).Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.EndsWith(".png")).ToArray();

        [Test]
        public void EveryUiPng_ImportsAsSprite()
        {
            var paths = AllPngs();
            Assert.That(paths.Length, Is.GreaterThanOrEqualTo(28));
            foreach (var path in paths)
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.Sprite), path);
                Assert.That(importer.spriteImportMode, Is.EqualTo(SpriteImportMode.Single), path);
                Assert.That(importer.mipmapEnabled, Is.False, path);
            }
        }

        [Test]
        public void SlicedImages_HaveBorders()
        {
            foreach (var kv in UiImportSetup.Borders)
            {
                var path = AllPngs().Single(p => System.IO.Path.GetFileNameWithoutExtension(p) == kv.Key);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                Assert.That(sprite.border, Is.EqualTo(kv.Value), kv.Key);
                var b = kv.Value;
                Assert.That((b.x > 0 && b.z > 0) || (b.y > 0 && b.w > 0), kv.Key);
            }
        }

        [Test]
        public void UiSkin_AllConstantsResolve()
        {
            var consts = typeof(UiSkin).GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(f => f.IsLiteral && f.FieldType == typeof(string)).ToArray();
            Assert.That(consts.Length, Is.GreaterThan(20));
            foreach (var f in consts) Assert.That(UiSkin.Get((string)f.GetRawConstantValue()), Is.Not.Null, f.Name);
        }

        [Test]
        public void UiSkin_UnknownPath_Throws() =>
            Assert.Throws<System.IO.FileNotFoundException>(() => UiSkin.Get("Nope/missing"));

        [Test]
        public void Popup_BuildsOverlayBodyTitleClose()
        {
            _canvas = new GameObject("TestCanvas", typeof(RectTransform), typeof(Canvas));
            var parts = UiKit.Popup(_canvas.transform, "P", LevelSceneKit.UiFont(), L.SettingsTitle, new Vector2(800, 600), true);

            var rt = (RectTransform)parts.Root.transform;
            Assert.That(rt.anchorMin, Is.EqualTo(Vector2.zero));
            Assert.That(rt.anchorMax, Is.EqualTo(Vector2.one));
            var overlay = parts.Root.GetComponent<Image>();
            Assert.That(overlay.color, Is.EqualTo(new Color(0, 0, 0, 0.6f)));
            Assert.That(overlay.raycastTarget, Is.True);
            var outline = parts.Title.GetComponent<Outline>();
            Assert.That(outline.effectColor.r, Is.GreaterThan(outline.effectColor.b));
            Assert.That(parts.Title.resizeTextForBestFit, Is.True);
            Assert.That(parts.Body.GetComponent<Image>().sprite, Is.EqualTo(UiSkin.Get(UiSkin.Popup)));
            Assert.That(parts.Body.sizeDelta, Is.EqualTo(new Vector2(800, 600)));
            Assert.That(parts.Title.GetComponent<LocalizedText>().Key, Is.EqualTo("settings.title"));
            Assert.That(parts.Close.image.sprite, Is.EqualTo(UiSkin.Get(UiSkin.Close)));

            var noClose = UiKit.Popup(_canvas.transform, "Q", LevelSceneKit.UiFont(), null, new Vector2(800, 600), false);
            Assert.That(noClose.Close, Is.Null);
            Assert.That(noClose.Title, Is.Null);
        }

        [Test]
        public void IconButton_WidthFollowsImageAspect()
        {
            _canvas = new GameObject("TestCanvas", typeof(RectTransform), typeof(Canvas));
            var sprite = UiSkin.Get(UiSkin.Pause);
            var b = UiKit.IconButton(_canvas.transform, "I", sprite, new Vector2(1, 1), Vector2.zero, 100f);
            var size = ((RectTransform)b.transform).sizeDelta;
            Assert.That(size.y, Is.EqualTo(100f));
            Assert.That(size.x, Is.EqualTo(100f * sprite.rect.width / sprite.rect.height).Within(0.01f));
            Assert.That(b.image.sprite, Is.EqualTo(sprite));
        }
    }
}
