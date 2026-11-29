using System;
using CardboardCrew.Core;
using UnityEngine;

namespace CardboardCrew.EditorTools
{
    public sealed class TerrainTheme
    {
        public TerrainKind Kind;
        public Color Ground;
        public Color Wall;
        public float WallHeight;
        public string BushSprite, CrateSprite, WellSprite, WardrobeSprite;
        public string[] DecorSprites;
    }

    public static class TerrainThemes
    {
        static readonly TerrainTheme Village = new TerrainTheme
        {
            Kind = TerrainKind.Village,
            Ground = new Color(0.36f, 0.66f, 0.30f),
            Wall = new Color(0.72f, 0.55f, 0.34f),
            WallHeight = 1.2f,
            BushSprite = "bush_village", CrateSprite = "crate_village", WellSprite = "well_village", WardrobeSprite = "wardrobe_village",
            DecorSprites = new[] { "decor_flower", "decor_stone" },
        };

        static readonly TerrainTheme Forest = new TerrainTheme
        {
            Kind = TerrainKind.Forest,
            Ground = new Color(0.16f, 0.36f, 0.20f),
            Wall = new Color(0.27f, 0.17f, 0.10f),
            WallHeight = 1.8f,
            BushSprite = "bush_forest", CrateSprite = "crate_forest", WellSprite = "well_forest", WardrobeSprite = "wardrobe_forest",
            DecorSprites = new[] { "decor_mushroom", "decor_leaf" },
        };

        static readonly TerrainTheme Warehouse = new TerrainTheme
        {
            Kind = TerrainKind.Warehouse,
            Ground = new Color(0.52f, 0.53f, 0.56f),
            Wall = new Color(0.20f, 0.42f, 0.70f),
            WallHeight = 2.0f,
            BushSprite = "bush_warehouse", CrateSprite = "crate_warehouse", WellSprite = "well_warehouse", WardrobeSprite = "wardrobe_warehouse",
            DecorSprites = new[] { "decor_pallet", "decor_barrel" },
        };

        public static TerrainTheme For(TerrainKind k)
        {
            switch (k)
            {
                case TerrainKind.Village: return Village;
                case TerrainKind.Forest: return Forest;
                case TerrainKind.Warehouse: return Warehouse;
                default: throw new ArgumentOutOfRangeException(nameof(k));
            }
        }
    }
}
