using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CardboardCrew.EditorTools
{
    /// <summary>
    /// Draws simple flat placeholder sprites (box, item, hiding spots) as PNG files so the sandbox has something
    /// to show until the real environment art arrives. Existing files are kept, so hand-made art can replace them.
    /// </summary>
    public static class PlaceholderArt
    {
        public const string Folder = "Assets/Game/Art/Placeholder";
        const int Size = 128;
        // 100 is the PPU the placeholders effectively had so far (Unity default import), so on-screen sizes stay unchanged.
        public const float PixelsPerUnit = 100f;

        static readonly Dictionary<string, Action<Color32[]>> Painters = new Dictionary<string, Action<Color32[]>>
        {
            ["box"] = Box,
            ["item"] = Item,
            ["bush"] = Bush,
            ["crate"] = Crate,
            ["well"] = Well,
            ["wardrobe"] = Wardrobe,
            ["wind"] = Wind,
            ["arrow"] = Arrow,
            ["stars"] = Stars,
            ["arrow_shot"] = ArrowShot,
            ["smoke"] = Smoke,
            ["food"] = FoodSprite,
            ["pickup_ring"] = PickupRing,
            ["bomb_icon"] = BombIcon,
            ["wand_icon"] = WandIcon,
            ["smoke_icon"] = SmokeIcon,
            ["lock_icon"] = LockIcon,
            // Village reuses the original hiding-spot art; forest and warehouse get their own palette and shapes.
            ["bush_village"] = Bush,
            ["crate_village"] = Crate,
            ["well_village"] = Well,
            ["wardrobe_village"] = Wardrobe,
            ["bush_forest"] = BushForest,
            ["crate_forest"] = CrateForest,
            ["well_forest"] = WellForest,
            ["wardrobe_forest"] = WardrobeForest,
            ["bush_warehouse"] = BushWarehouse,
            ["crate_warehouse"] = CrateWarehouse,
            ["well_warehouse"] = WellWarehouse,
            ["wardrobe_warehouse"] = WardrobeWarehouse,
            ["decor_flower"] = DecorFlower,
            ["decor_stone"] = DecorStone,
            ["decor_mushroom"] = DecorMushroom,
            ["decor_leaf"] = DecorLeaf,
            ["decor_pallet"] = DecorPallet,
            ["decor_barrel"] = DecorBarrel,
        };

        public static IEnumerable<string> Names => Painters.Keys;

        public static Dictionary<string, Sprite> EnsureAll()
        {
            Directory.CreateDirectory(Folder);
            var sprites = new Dictionary<string, Sprite>();
            foreach (var pair in Painters)
            {
                var path = $"{Folder}/{pair.Key}.png";
                if (!File.Exists(path))
                {
                    var pixels = new Color32[Size * Size];
                    pair.Value(pixels);
                    var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
                    tex.SetPixels32(pixels);
                    File.WriteAllBytes(path, tex.EncodeToPNG());
                    UnityEngine.Object.DestroyImmediate(tex);
                    AssetDatabase.ImportAsset(path);
                }
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                // Settings only (pixels of existing files are never touched): one sprite per PNG, even when the art is disconnected.
                if (importer.textureType != TextureImporterType.Sprite
                    || importer.spriteImportMode != SpriteImportMode.Single
                    || !Mathf.Approximately(importer.spritePixelsPerUnit, PixelsPerUnit))
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spritePixelsPerUnit = PixelsPerUnit;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.SaveAndReimport();
                }
                sprites[pair.Key] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            return sprites;
        }

        // ---- painters --------------------------------------------------------------------------------------

        static void Fill(Color32[] p, Func<float, float, Color32?> shader)
        {
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float u = (x + 0.5f) / Size, v = (y + 0.5f) / Size;
                p[y * Size + x] = shader(u, v) ?? new Color32(0, 0, 0, 0);
            }
        }

        static bool InRect(float u, float v, float x0, float y0, float x1, float y1) => u >= x0 && u <= x1 && v >= y0 && v <= y1;
        static float Dist(float u, float v, float cx, float cy) => Mathf.Sqrt((u - cx) * (u - cx) + (v - cy) * (v - cy));

        static void Box(Color32[] p) => Fill(p, (u, v) =>
        {
            if (!InRect(u, v, 0.08f, 0.08f, 0.92f, 0.92f)) return null;
            if (!InRect(u, v, 0.13f, 0.13f, 0.87f, 0.87f)) return new Color32(120, 82, 40, 255);
            if (InRect(u, v, 0.44f, 0.13f, 0.56f, 0.87f)) return new Color32(214, 196, 150, 255);
            return new Color32(196, 150, 92, 255);
        });

        static void Item(Color32[] p) => Fill(p, (u, v) =>
        {
            float d = Dist(u, v, 0.5f, 0.5f);
            if (d > 0.42f) return null;
            if (d > 0.36f) return new Color32(176, 120, 10, 255);
            if (Dist(u, v, 0.42f, 0.58f) < 0.1f) return new Color32(255, 246, 170, 255);
            return new Color32(250, 200, 40, 255);
        });

        static void Bush(Color32[] p) => Fill(p, (u, v) =>
        {
            bool inBush = Dist(u, v, 0.32f, 0.38f) < 0.26f || Dist(u, v, 0.68f, 0.38f) < 0.26f || Dist(u, v, 0.5f, 0.6f) < 0.3f;
            if (!inBush) return null;
            return (u + v) % 0.2f < 0.1f ? new Color32(46, 140, 60, 255) : new Color32(60, 166, 74, 255);
        });

        static void Crate(Color32[] p) => Fill(p, (u, v) =>
        {
            if (!InRect(u, v, 0.1f, 0.1f, 0.9f, 0.9f)) return null;
            bool frame = !InRect(u, v, 0.18f, 0.18f, 0.82f, 0.82f);
            bool plank = Mathf.Abs(u - v) < 0.06f || Mathf.Abs(u + v - 1f) < 0.06f;
            return frame || plank ? new Color32(110, 70, 30, 255) : new Color32(170, 118, 60, 255);
        });

        static void Well(Color32[] p) => Fill(p, (u, v) =>
        {
            float d = Dist(u, v, 0.5f, 0.45f);
            if (InRect(u, v, 0.14f, 0.78f, 0.86f, 0.86f) || InRect(u, v, 0.16f, 0.45f, 0.22f, 0.82f) || InRect(u, v, 0.78f, 0.45f, 0.84f, 0.82f))
                return new Color32(110, 70, 30, 255);
            if (d > 0.36f) return null;
            if (d > 0.26f) return new Color32(140, 140, 150, 255);
            return new Color32(30, 60, 110, 255);
        });

        static void Wind(Color32[] p) => Fill(p, (u, v) =>
        {
            // Three tapering streaks pointing up (the trail is laid flat behind the runner).
            foreach (float x in new[] { 0.28f, 0.5f, 0.72f })
            {
                float w = 0.05f * (1f - v * 0.7f);
                if (Mathf.Abs(u - x) < w && v > 0.1f && v < 0.9f) return new Color32(220, 240, 255, (byte)(230 - v * 150));
            }
            return null;
        });

        static void Arrow(Color32[] p) => Fill(p, (u, v) =>
        {
            // Up-pointing arrow: triangle head over a short shaft.
            bool head = v >= 0.5f && v <= 0.92f && Mathf.Abs(u - 0.5f) <= (0.92f - v) * 0.6f + 0.001f;
            bool shaft = InRect(u, v, 0.42f, 0.12f, 0.58f, 0.5f);
            if (!head && !shaft) return null;
            return new Color32(240, 190, 30, 255);
        });

        static void Stars(Color32[] p) => Fill(p, (u, v) =>
        {
            // Three small four-point stars on a ring (spun above a stunned monster's head).
            for (int i = 0; i < 3; i++)
            {
                float a = i * 2.0944f + 1.5708f;
                float cx = 0.5f + Mathf.Cos(a) * 0.3f, cy = 0.5f + Mathf.Sin(a) * 0.3f;
                float dx = Mathf.Abs(u - cx), dy = Mathf.Abs(v - cy);
                if (Mathf.Sqrt(dx) + Mathf.Sqrt(dy) < 0.3f) return new Color32(255, 220, 40, 255);
            }
            return null;
        });

        static void ArrowShot(Color32[] p) => Fill(p, (u, v) =>
        {
            // Up-pointing arrow: small tip, thin shaft, two fletching feathers at the tail.
            bool tip = v >= 0.72f && v <= 0.95f && Mathf.Abs(u - 0.5f) <= (0.95f - v) * 0.45f + 0.001f;
            bool shaft = InRect(u, v, 0.47f, 0.15f, 0.53f, 0.74f);
            bool fletch = v >= 0.1f && v <= 0.3f && Mathf.Abs(Mathf.Abs(u - 0.5f) - (0.3f - v) * 0.6f) < 0.04f;
            if (tip) return new Color32(150, 150, 160, 255);
            if (fletch) return new Color32(200, 60, 50, 255);
            if (shaft) return new Color32(150, 100, 50, 255);
            return null;
        });

        static void Smoke(Color32[] p) => Fill(p, (u, v) =>
        {
            // Soft puff made of overlapping discs; tinted green at runtime.
            float d = Mathf.Min(Dist(u, v, 0.5f, 0.5f) / 0.34f,
                Mathf.Min(Dist(u, v, 0.33f, 0.4f) / 0.22f, Mathf.Min(Dist(u, v, 0.68f, 0.42f) / 0.22f, Dist(u, v, 0.5f, 0.66f) / 0.22f)));
            if (d > 1f) return null;
            return new Color32(255, 255, 255, (byte)(235 - d * 110));
        });

        static void FoodSprite(Color32[] p) => Fill(p, (u, v) =>
        {
            // A wedge of cheese: triangle with a few holes.
            bool wedge = v >= 0.2f && v <= 0.75f && u >= 0.12f + (v - 0.2f) * 0.2f && u <= 0.88f - (v - 0.2f) * 1.1f;
            if (!wedge) return null;
            if (Dist(u, v, 0.4f, 0.4f) < 0.06f || Dist(u, v, 0.6f, 0.3f) < 0.05f || Dist(u, v, 0.28f, 0.28f) < 0.04f) return new Color32(200, 150, 20, 255);
            return new Color32(250, 205, 60, 255);
        });

        static void PickupRing(Color32[] p) => Fill(p, (u, v) =>
        {
            float d = Dist(u, v, 0.5f, 0.5f);
            if (d > 0.45f) return null;
            if (d > 0.38f) return new Color32(255, 240, 150, 230);
            return new Color32(255, 240, 150, 70);
        });

        static void BombIcon(Color32[] p) => Fill(p, (u, v) =>
        {
            if (Dist(u, v, 0.5f, 0.4f) < 0.28f) return Dist(u, v, 0.42f, 0.48f) < 0.06f ? new Color32(120, 120, 130, 255) : new Color32(35, 35, 40, 255);
            if (InRect(u, v, 0.47f, 0.66f, 0.55f, 0.82f)) return new Color32(110, 80, 40, 255);
            if (Dist(u, v, 0.6f, 0.86f) < 0.07f) return new Color32(255, 150, 30, 255);
            return null;
        });

        static void WandIcon(Color32[] p) => Fill(p, (u, v) =>
        {
            // Diagonal stick with a star on the tip.
            if (Mathf.Abs((u - 0.2f) - (v - 0.15f)) < 0.04f && u > 0.2f && u < 0.7f) return new Color32(120, 80, 40, 255);
            float dx = Mathf.Abs(u - 0.74f), dy = Mathf.Abs(v - 0.7f);
            if (Mathf.Sqrt(dx) + Mathf.Sqrt(dy) < 0.5f) return new Color32(255, 220, 60, 255);
            return null;
        });

        static void SmokeIcon(Color32[] p) => Fill(p, (u, v) =>
        {
            float d = Mathf.Min(Dist(u, v, 0.5f, 0.45f) / 0.3f, Mathf.Min(Dist(u, v, 0.32f, 0.38f) / 0.2f, Dist(u, v, 0.68f, 0.38f) / 0.2f));
            if (d > 1f) return null;
            return new Color32(120, 210, 90, 240);
        });

        static void LockIcon(Color32[] p) => Fill(p, (u, v) =>
        {
            // Padlock: dark-outlined gold body with a keyhole, grey shackle arc above it.
            if (InRect(u, v, 0.2f, 0.1f, 0.8f, 0.56f))
            {
                if (!InRect(u, v, 0.25f, 0.15f, 0.75f, 0.51f)) return new Color32(90, 60, 10, 255);
                if (Dist(u, v, 0.5f, 0.38f) < 0.06f || InRect(u, v, 0.475f, 0.22f, 0.525f, 0.38f)) return new Color32(60, 40, 10, 255);
                return new Color32(240, 190, 50, 255);
            }
            float d = Dist(u, v, 0.5f, 0.6f);
            if (v > 0.56f && d > 0.17f && d < 0.27f) return new Color32(150, 150, 160, 255);
            return null;
        });

        // ---- forest: dark greens, tree stumps, mossy wood -----------------------------------------------------

        static void BushForest(Color32[] p) => Fill(p, (u, v) =>
        {
            // Tall dark fir: stacked triangles over a trunk.
            if (InRect(u, v, 0.45f, 0.04f, 0.55f, 0.22f)) return new Color32(70, 44, 24, 255);
            for (int i = 0; i < 3; i++)
            {
                float baseV = 0.18f + i * 0.24f, halfW = 0.4f - i * 0.1f;
                if (v >= baseV && v <= baseV + 0.34f && Mathf.Abs(u - 0.5f) <= halfW * (1f - (v - baseV) / 0.34f))
                    return i % 2 == 0 ? new Color32(18, 80, 42, 255) : new Color32(26, 102, 54, 255);
            }
            return null;
        });

        static void CrateForest(Color32[] p) => Fill(p, (u, v) =>
        {
            // Tree stump: ellipse top with growth rings over a bark side.
            float dx = (u - 0.5f) / 0.4f, dy = (v - 0.6f) / 0.28f;
            float e = Mathf.Sqrt(dx * dx + dy * dy);
            if (e <= 1f)
                return Mathf.Sin(e * 18f) > 0.3f ? new Color32(150, 104, 56, 255) : new Color32(190, 140, 84, 255);
            if (InRect(u, v, 0.1f, 0.2f, 0.9f, 0.6f) && Mathf.Abs(dx) <= 1f) return new Color32(84, 54, 30, 255);
            return null;
        });

        static void WellForest(Color32[] p) => Fill(p, (u, v) =>
        {
            // Mossy pond: grey-green stones around dark water.
            float d = Dist(u, v, 0.5f, 0.5f);
            if (d > 0.4f) return null;
            if (d > 0.3f) return (int)(u * 12f + v * 12f) % 2 == 0 ? new Color32(78, 110, 70, 255) : new Color32(100, 124, 90, 255);
            return new Color32(20, 52, 48, 255);
        });

        static void WardrobeForest(Color32[] p) => Fill(p, (u, v) =>
        {
            // Hollow tree trunk with a dark opening.
            if (!InRect(u, v, 0.22f, 0.04f, 0.78f, 0.96f)) return null;
            if (InRect(u, v, 0.4f, 0.1f, 0.6f, 0.6f) || (v >= 0.6f && Dist(u, v, 0.5f, 0.6f) < 0.1f))
                return new Color32(20, 12, 8, 255);
            return (int)(u * 20f) % 2 == 0 ? new Color32(88, 58, 34, 255) : new Color32(70, 46, 26, 255);
        });

        // ---- warehouse: steel blue, orange, concrete grey -----------------------------------------------------

        static void BushWarehouse(Color32[] p) => Fill(p, (u, v) =>
        {
            // Stack of tarp-covered sacks: three grey-blue lumps.
            bool lump = Dist(u, v, 0.3f, 0.3f) < 0.24f || Dist(u, v, 0.7f, 0.3f) < 0.24f || Dist(u, v, 0.5f, 0.58f) < 0.26f;
            if (!lump) return null;
            return v % 0.16f < 0.03f ? new Color32(70, 80, 96, 255) : new Color32(112, 126, 148, 255);
        });

        static void CrateWarehouse(Color32[] p) => Fill(p, (u, v) =>
        {
            // Orange shipping box with a metal frame and hazard stripe.
            if (!InRect(u, v, 0.1f, 0.1f, 0.9f, 0.9f)) return null;
            if (!InRect(u, v, 0.16f, 0.16f, 0.84f, 0.84f)) return new Color32(70, 74, 84, 255);
            if (InRect(u, v, 0.16f, 0.44f, 0.84f, 0.56f)) return (int)((u + v) * 14f) % 2 == 0 ? new Color32(30, 30, 34, 255) : new Color32(250, 210, 40, 255);
            return new Color32(228, 120, 30, 255);
        });

        static void WellWarehouse(Color32[] p) => Fill(p, (u, v) =>
        {
            // Open floor drain: steel ring and grate.
            float d = Dist(u, v, 0.5f, 0.5f);
            if (d > 0.4f) return null;
            if (d > 0.33f) return new Color32(60, 66, 78, 255);
            return (int)(u * 14f) % 2 == 0 ? new Color32(26, 28, 34, 255) : new Color32(90, 98, 112, 255);
        });

        static void WardrobeWarehouse(Color32[] p) => Fill(p, (u, v) =>
        {
            // Blue metal locker with vents and a handle.
            if (!InRect(u, v, 0.2f, 0.04f, 0.8f, 0.96f)) return null;
            if (Mathf.Abs(u - 0.5f) < 0.015f) return new Color32(20, 36, 60, 255);
            if (InRect(u, v, 0.28f, 0.76f, 0.44f, 0.9f) && (int)(v * 40f) % 2 == 0) return new Color32(20, 36, 60, 255);
            if (InRect(u, v, 0.43f, 0.46f, 0.46f, 0.56f) || InRect(u, v, 0.54f, 0.46f, 0.57f, 0.56f)) return new Color32(210, 214, 222, 255);
            return new Color32(40, 96, 168, 255);
        });

        // ---- decorations -----------------------------------------------------------------------------------

        static void DecorFlower(Color32[] p) => Fill(p, (u, v) =>
        {
            if (InRect(u, v, 0.48f, 0.1f, 0.52f, 0.5f)) return new Color32(50, 130, 50, 255);
            if (Dist(u, v, 0.5f, 0.6f) < 0.08f) return new Color32(250, 210, 50, 255);
            for (int i = 0; i < 5; i++)
            {
                float a = i * 1.2566f;
                if (Dist(u, v, 0.5f + Mathf.Cos(a) * 0.15f, 0.6f + Mathf.Sin(a) * 0.15f) < 0.09f) return new Color32(240, 110, 150, 255);
            }
            return null;
        });

        static void DecorStone(Color32[] p) => Fill(p, (u, v) =>
        {
            bool s = Dist(u, v, 0.4f, 0.4f) < 0.2f || Dist(u, v, 0.62f, 0.36f) < 0.15f;
            if (!s) return null;
            return v > 0.45f ? new Color32(176, 176, 180, 255) : new Color32(132, 134, 140, 255);
        });

        static void DecorMushroom(Color32[] p) => Fill(p, (u, v) =>
        {
            if (InRect(u, v, 0.44f, 0.1f, 0.56f, 0.5f)) return new Color32(240, 230, 210, 255);
            if (v >= 0.45f && v <= 0.8f && Dist(u, v * 1.3f - 0.1f, 0.5f, 0.5f) < 0.36f)
                return Dist(u, v, 0.4f, 0.62f) < 0.06f || Dist(u, v, 0.6f, 0.68f) < 0.05f ? new Color32(255, 245, 235, 255) : new Color32(200, 50, 50, 255);
            return null;
        });

        static void DecorLeaf(Color32[] p) => Fill(p, (u, v) =>
        {
            // Pointed oval leaf on the diagonal with a centre vein.
            float a = (u + v) * 0.7071f - 0.7071f, b = (v - u) * 0.7071f;
            if (Mathf.Abs(b) < 0.02f && Mathf.Abs(a) < 0.3f) return new Color32(150, 80, 20, 255);
            if (Mathf.Abs(a) < 0.3f && Mathf.Abs(b) < 0.14f * (1f - Mathf.Abs(a) / 0.3f) + 0.02f) return new Color32(210, 140, 40, 255);
            return null;
        });

        static void DecorPallet(Color32[] p) => Fill(p, (u, v) =>
        {
            if (!InRect(u, v, 0.08f, 0.2f, 0.92f, 0.8f)) return null;
            bool gap = InRect(u, v, 0.08f, 0.36f, 0.92f, 0.42f) || InRect(u, v, 0.08f, 0.58f, 0.92f, 0.64f);
            if (gap) return null;
            return v % 0.2f < 0.02f ? new Color32(120, 84, 44, 255) : new Color32(190, 146, 86, 255);
        });

        static void DecorBarrel(Color32[] p) => Fill(p, (u, v) =>
        {
            if (!InRect(u, v, 0.24f, 0.1f, 0.76f, 0.9f)) return null;
            if (Mathf.Abs(v - 0.3f) < 0.03f || Mathf.Abs(v - 0.7f) < 0.03f) return new Color32(40, 40, 44, 255);
            if (v > 0.84f) return new Color32(90, 20, 20, 255);
            return new Color32(170, 36, 36, 255);
        });

        static void Wardrobe(Color32[] p) => Fill(p, (u, v) =>
        {
            if (!InRect(u, v, 0.2f, 0.04f, 0.8f, 0.96f)) return null;
            if (Mathf.Abs(u - 0.5f) < 0.015f) return new Color32(50, 30, 15, 255);
            if (InRect(u, v, 0.42f, 0.48f, 0.46f, 0.56f) || InRect(u, v, 0.54f, 0.48f, 0.58f, 0.56f)) return new Color32(230, 200, 90, 255);
            return new Color32(96, 60, 32, 255);
        });
    }
}
