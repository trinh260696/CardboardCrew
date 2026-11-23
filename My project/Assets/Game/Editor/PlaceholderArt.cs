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
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spritePixelsPerUnit = Size;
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

        static void Wardrobe(Color32[] p) => Fill(p, (u, v) =>
        {
            if (!InRect(u, v, 0.2f, 0.04f, 0.8f, 0.96f)) return null;
            if (Mathf.Abs(u - 0.5f) < 0.015f) return new Color32(50, 30, 15, 255);
            if (InRect(u, v, 0.42f, 0.48f, 0.46f, 0.56f) || InRect(u, v, 0.54f, 0.48f, 0.58f, 0.56f)) return new Color32(230, 200, 90, 255);
            return new Color32(96, 60, 32, 255);
        });
    }
}
