using System.Collections.Generic;
using System.Linq;
using CardboardCrew.Core;
using CardboardCrew.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CardboardCrew.Tests.EditMode
{
    public class TerrainThemeTests
    {
        static IEnumerable<string> Sprites(TerrainTheme t) =>
            new[] { t.BushSprite, t.CrateSprite, t.WellSprite, t.WardrobeSprite }.Concat(t.DecorSprites);

        [Test]
        public void Themes_AllKindsDefined()
        {
            var all = new HashSet<string>();
            int total = 0;
            foreach (TerrainKind k in System.Enum.GetValues(typeof(TerrainKind)))
            {
                var t = TerrainThemes.For(k);
                Assert.IsNotNull(t);
                Assert.AreEqual(k, t.Kind);
                Assert.IsFalse(string.IsNullOrEmpty(t.BushSprite));
                Assert.IsFalse(string.IsNullOrEmpty(t.CrateSprite));
                Assert.IsFalse(string.IsNullOrEmpty(t.WellSprite));
                Assert.IsFalse(string.IsNullOrEmpty(t.WardrobeSprite));
                Assert.GreaterOrEqual(t.DecorSprites.Length, 2);
                Assert.Greater(t.WallHeight, 0f);
                foreach (var s in Sprites(t)) { total++; all.Add(s); }
            }
            Assert.AreEqual(3, System.Enum.GetValues(typeof(TerrainKind)).Length);
            Assert.AreEqual(total, all.Count, "sprite names must differ between themes");
        }

        [Test]
        public void Themes_SpritesExistAfterGenerate()
        {
            PlaceholderArt.EnsureAll();
            foreach (TerrainKind k in System.Enum.GetValues(typeof(TerrainKind)))
                foreach (var s in Sprites(TerrainThemes.For(k)))
                    Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Sprite>($"{PlaceholderArt.Folder}/{s}.png"), s);
        }

        [Test]
        public void PlaceholderSprites_ImportAsSingleSpriteWithIntendedPpu()
        {
            PlaceholderArt.EnsureAll();
            foreach (var name in PlaceholderArt.Names)
            {
                var path = $"{PlaceholderArt.Folder}/{name}.png";
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                Assert.AreEqual(SpriteImportMode.Single, importer.spriteImportMode, name);
                Assert.AreEqual(PlaceholderArt.PixelsPerUnit, importer.spritePixelsPerUnit, name);
                Assert.AreEqual(1, AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Count(), name);
            }
        }
    }
}
