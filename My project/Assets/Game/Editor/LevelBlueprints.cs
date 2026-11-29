using System.Collections.Generic;
using CardboardCrew.Core;
using UnityEngine;

namespace CardboardCrew.EditorTools
{
    /// <summary>
    /// The 10 shipped levels (plan 4 difficulty table). Coordinates are XZ metres around the map centre; perimeter walls
    /// are added by the scene builder. Every blueprint must pass <see cref="LevelBlueprintRules.Validate"/>.
    /// </summary>
    public static class LevelBlueprints
    {
        static IReadOnlyList<LevelBlueprint> all;

        public static IReadOnlyList<LevelBlueprint> All => all ??= new[]
        {
            Level1(), Level2(), Level3(), Level4(), Level5(), Level6(), Level7(), Level8(), Level9(), Level10(),
        };

        static Vector3 V(float x, float z) => new Vector3(x, 0f, z);
        static Rect R(float minX, float minZ, float sizeX, float sizeZ) => new Rect(minX, minZ, sizeX, sizeZ);
        static SpotDef S(HidingKind kind, float x, float z) => new SpotDef { Kind = kind, Position = V(x, z) };
        static NpcDef N(string folder, float x, float z) => new NpcDef { Folder = folder, Spawn = V(x, z) };
        static MonsterDef M(string folder, int tier, params Vector3[] route) => new MonsterDef { Folder = folder, Tier = tier, Route = route };
        static PickupDef P(BoosterKind kind, float x, float z) => new PickupDef { Kind = kind, Position = V(x, z) };

        // Village 24 m: four corner houses, a fence across the square and a short fence north, plus two long fences that turn
        // the village into an S-shaped walk (east gap, then west gap). Two tier-0 patrols loop in the north strip. Only the two
        // far south corners hold items near the spawn; the rest sit in the fenced middle lane and just north of the second
        // fence (behind the longest detour), every one >= 4 m from any route point, so idle NPCs gather slowly.
        static LevelBlueprint Level1() => new LevelBlueprint
        {
            Number = 1, Terrain = TerrainKind.Village, MapSize = 24, TimeLimitSeconds = 150, TargetItems = 8, NpcSkill = "High",
            PlayerSpawn = V(0, -10),
            Walls = new List<Rect>
            {
                R(-9, 2, 4, 3), R(5, 2, 4, 3), R(-9, -7, 4, 3), R(5, -7, 4, 3),
                R(-2.5f, -0.2f, 5, 0.4f), R(-0.2f, 4, 0.4f, 3),
                R(-12, -2.2f, 17, 0.4f), R(-5, 2, 17, 0.4f),
            },
            Items = new List<Vector3>
            {
                V(-11, -11), V(11, -11), V(4, 1), V(-4, 1), V(-8, 0.5f), V(-11, 0),
                V(-3.5f, 3), V(0, 3.2f), V(3.5f, 3), V(-11, 3), V(11, 3),
            },
            Spots = new List<SpotDef>
            {
                S(HidingKind.Bush, -7, -3.2f), S(HidingKind.Crate, 7, -2), S(HidingKind.Bush, -1.5f, 4), S(HidingKind.Crate, 1.5f, -6),
                S(HidingKind.Well, -6, -10), S(HidingKind.Wardrobe, 6, -10), S(HidingKind.Bush, -10, 4), S(HidingKind.Crate, 10, 4),
            },
            Npcs = new List<NpcDef> { N("Char_2", -2, -9), N("Char_3", 2, -9), N("Char_4", -1, -8), N("Char_5", 1, -8) },
            Monsters = new List<MonsterDef>
            {
                M("Enemy_2", 0, V(-9, 9), V(-3, 9), V(-3, 7), V(-9, 7)),
                M("Enemy_3", 0, V(3, 9), V(9, 9), V(9, 7), V(3, 7)),
            },
            Pickups = new List<PickupDef> { P(BoosterKind.Food, 0, -3) },
        };

        // Village 24 m: two side houses and a north house with a fenced lane at spawn. Three patrols guard the north edge;
        // items spread through the open middle and south.
        static LevelBlueprint Level2() => new LevelBlueprint
        {
            Number = 2, Terrain = TerrainKind.Village, MapSize = 24, TimeLimitSeconds = 140, TargetItems = 9, NpcSkill = "High",
            PlayerSpawn = V(0, -10),
            Walls = new List<Rect>
            {
                R(-9, -3, 3, 4), R(6, -3, 3, 4), R(-2, 3, 4, 3), R(-3, -7, 0.4f, 3),
                R(2.6f, -7, 0.4f, 3),
                R(-12, 0.9f, 14, 0.4f), R(-1, -4.5f, 13, 0.4f),
            },
            Items = new List<Vector3>
            {
                V(11, -1), V(11, 1), V(-3, 3), V(10, 2), V(0, 2.3f), V(-5, 4),
                V(10, -6), V(5, 4), V(-9, -5), V(11, -11), V(-1, -11), V(11, -9),
            },
            Spots = new List<SpotDef>
            {
                S(HidingKind.Bush, -10, -2), S(HidingKind.Crate, 10, -2), S(HidingKind.Bush, -1.5f, -1.5f), S(HidingKind.Crate, 1.5f, -1.5f),
                S(HidingKind.Well, -8, -10), S(HidingKind.Wardrobe, 8, -10), S(HidingKind.Bush, -7, 5), S(HidingKind.Crate, 7, 5),
            },
            Npcs = new List<NpcDef> { N("Char_2", -1.5f, -9), N("Char_3", 1.5f, -9), N("Char_4", -1, -8), N("Char_5", 1, -8) },
            Monsters = new List<MonsterDef>
            {
                M("Enemy_2", 0, V(-9, 6), V(-5, 9), V(-9, 10)),
                M("Enemy_3", 0, V(9, 6), V(5, 9), V(9, 10)),
                M("Enemy_4", 1, V(-3, 9), V(3, 9)),
            },
            Pickups = new List<PickupDef> { P(BoosterKind.Bomb, 0, -6.5f) },
        };

        // Village 26 m: four corner houses, a central house and a fence line north of the square. Two patrols in the north
        // corners and one across the square's north side. Only four items lie on the spawn (east) side; the rest form a chain
        // along the far west flank and sit in the north corners (still >= 4 m from route points), so idle NPCs gather slowly.
        static LevelBlueprint Level3() => new LevelBlueprint
        {
            Number = 3, Terrain = TerrainKind.Village, MapSize = 26, TimeLimitSeconds = 140, TargetItems = 10, NpcSkill = "Mid",
            PlayerSpawn = V(0, -11),
            Walls = new List<Rect>
            {
                R(-10, 4, 4, 4), R(6, 4, 4, 4), R(-10, -6, 4, 3), R(6, -6, 4, 3),
                R(-2, -1, 4, 3), R(-3, 6, 6, 0.4f), R(-0.2f, -7, 0.4f, 2),
            },
            Items = new List<Vector3>
            {
                V(-12, 1.5f), V(-12, 6), V(-10, -0.5f), V(-10.6f, 3.9f), V(6.5f, 11.5f), V(-12, -4.5f),
                V(-5, 12), V(-12, -2), V(4, -0.5f), V(6.5f, -2.4f), V(9, -6.6f), V(9.5f, -11),
                V(-7.5f, 12),
            },
            Spots = new List<SpotDef>
            {
                S(HidingKind.Bush, -12, 4), S(HidingKind.Crate, 12, 4), S(HidingKind.Well, -6, -12), S(HidingKind.Wardrobe, 6, -12),
                S(HidingKind.Bush, -3, -5), S(HidingKind.Crate, 3, -5), S(HidingKind.Bush, 0, 8),
            },
            Npcs = new List<NpcDef> { N("Char_2", -2, -10), N("Char_3", 2, -10), N("Char_4", -1, -9), N("Char_5", 1, -9) },
            Monsters = new List<MonsterDef>
            {
                M("Enemy_3", 0, V(-11, 10), V(-1, 10), V(-4, 8)),
                M("Enemy_4", 1, V(11, 10), V(1, 10), V(4, 8)),
                M("Enemy_5", 1, V(-4, 4), V(4, 4)),
            },
            Pickups = new List<PickupDef> { P(BoosterKind.Turtle, -10, -1.5f), P(BoosterKind.Food, 10, -1.5f) },
        };

        // Forest 28 m: eight scattered tree clumps (plus-shaped) with winding paths between them. Two tier-1 patrols in the
        // north corners, the shark sweeping the middle.
        static LevelBlueprint Level4() => new LevelBlueprint
        {
            Number = 4, Terrain = TerrainKind.Forest, MapSize = 28, TimeLimitSeconds = 130, TargetItems = 11, NpcSkill = "Mid",
            PlayerSpawn = V(0, -12),
            Walls = new List<Rect>
            {
                R(-9.5f, 5, 3, 2), R(-8.5f, 4, 1, 4), R(-1.5f, 8, 3, 2), R(-0.5f, 7, 1, 4),
                R(6.5f, 4, 3, 2), R(7.5f, 3, 1, 4), R(-5.5f, -1, 3, 2), R(-4.5f, -2, 1, 4),
                R(3.5f, -3, 3, 2), R(4.5f, -4, 1, 4), R(-10.5f, -7, 3, 2), R(-9.5f, -8, 1, 4),
                R(7.5f, -9, 3, 2), R(8.5f, -10, 1, 4), R(-1.5f, -7, 3, 2), R(-0.5f, -8, 1, 4),
            },
            Items = new List<Vector3>
            {
                V(-13, 10), V(-8, 13), V(-12, 12), V(-11, 5), V(-13, 13), V(12, -3),
                V(6, -5), V(-10, 13), V(-10, 8), V(-12, -11), V(13, -12), V(11, -6),
                V(7, -4), V(2, -2),
            },
            Spots = new List<SpotDef>
            {
                S(HidingKind.Bush, -6, -3), S(HidingKind.Bush, 3, 8), S(HidingKind.Crate, -11, -9), S(HidingKind.Well, 10, 9),
                S(HidingKind.Wardrobe, -9, 12), S(HidingKind.Crate, 7, -12), S(HidingKind.Bush, -2, -9),
            },
            Npcs = new List<NpcDef> { N("Char_2", -2, -12), N("Char_3", 2, -12), N("Char_4", -3, -11), N("Char_5", 3, -11) },
            Monsters = new List<MonsterDef>
            {
                M("Enemy_4", 1, V(-11, 4), V(-6, 10), V(-2, 5)),
                M("Enemy_5", 1, V(11, 3), V(6, 10), V(3, 6)),
                M("Shark", 2, V(-7, 2), V(2, 3), V(9, 0)),
            },
            Pickups = new List<PickupDef> { P(BoosterKind.Wand, 0, 0) },
        };

        // Forest 28 m: two long tree bands make an S-shaped path (west gap, then east gap) plus small clumps in each zone.
        // One monster per zone above the spawn zone.
        static LevelBlueprint Level5() => new LevelBlueprint
        {
            Number = 5, Terrain = TerrainKind.Forest, MapSize = 28, TimeLimitSeconds = 130, TargetItems = 12, NpcSkill = "Mid",
            PlayerSpawn = V(0, -12),
            Walls = new List<Rect>
            {
                R(-14, 3.5f, 18, 1.5f), R(-4, -5, 18, 1.5f), R(-9.5f, -10, 3, 2), R(-8.5f, -11, 1, 4),
                R(6.5f, -10, 3, 2), R(7.5f, -11, 1, 4), R(-7.5f, -1, 3, 2), R(4.5f, -1, 3, 2),
                R(-7.5f, 8, 3, 2), R(-6.5f, 7, 1, 4), R(2.5f, 9, 3, 2), R(3.5f, 8, 1, 4),
            },
            Items = new List<Vector3>
            {
                V(-12, -8), V(13, -8), V(-12, -5), V(4, -7), V(-12, -1), V(12, 1),
                V(-2, -1.5f), V(2, 2), V(2, -2), V(-10, -12), V(13, 13), V(-2, 9),
                V(8, 12), V(-10, 6.5f), V(0, 11),
            },
            Spots = new List<SpotDef>
            {
                S(HidingKind.Bush, -6, -11), S(HidingKind.Crate, 6, -11), S(HidingKind.Bush, 0, -2), S(HidingKind.Well, 10, 10),
                S(HidingKind.Wardrobe, -12, 10), S(HidingKind.Crate, -8, -5),
            },
            Npcs = new List<NpcDef> { N("Char_2", -2, -12), N("Char_3", 2, -12), N("Char_4", 0, -10.5f) },
            Monsters = new List<MonsterDef>
            {
                M("Enemy_5", 1, V(-10, 0), V(-2, 1), V(2, -1)),
                M("Shark", 2, V(6, 7), V(11, 11), V(0, 12)),
                M("Snake", 3, V(-12, 8), V(-3, 7), V(-8, 12)),
            },
            Pickups = new List<PickupDef> { P(BoosterKind.Bomb, -8, -2), P(BoosterKind.Food, 8, 8) },
        };

        // Forest 30 m: a 3x3-ish grid of tree clumps; shark and snake patrol the west/east halves of the middle, the
        // crocodile loops the north.
        static LevelBlueprint Level6() => new LevelBlueprint
        {
            Number = 6, Terrain = TerrainKind.Forest, MapSize = 30, TimeLimitSeconds = 120, TargetItems = 12, NpcSkill = "Mid",
            PlayerSpawn = V(0, -13),
            Walls = new List<Rect>
            {
                R(-10.5f, -7, 3, 2), R(-9.5f, -8, 1, 4), R(-1.5f, -6, 3, 2), R(-0.5f, -7, 1, 4),
                R(7.5f, -7, 3, 2), R(8.5f, -8, 1, 4), R(-6.5f, 0, 3, 2), R(-5.5f, -1, 1, 4),
                R(3.5f, 0, 3, 2), R(4.5f, -1, 1, 4), R(-10.5f, 7, 3, 2), R(-9.5f, 6, 1, 4),
                R(-1.5f, 8, 3, 2), R(-0.5f, 7, 1, 4), R(7.5f, 7, 3, 2), R(8.5f, 6, 1, 4),
            },
            Items = new List<Vector3>
            {
                V(14, -14), V(13, -12), V(-8, 11), V(5, -9), V(-4, -3), V(4, -3),
                V(-13, 5), V(4, -5), V(0, 2), V(-4, 13), V(-6, 13), V(0, 13),
                V(-9, 1), V(9, 1), V(-10, 13),
            },
            Spots = new List<SpotDef>
            {
                S(HidingKind.Bush, -9, -10), S(HidingKind.Crate, 9, -10), S(HidingKind.Bush, -11, 11), S(HidingKind.Well, 11, 11),
                S(HidingKind.Wardrobe, 0, -1), S(HidingKind.Crate, 13, -1),
            },
            Npcs = new List<NpcDef> { N("Char_2", -2, -13), N("Char_3", 2, -13), N("Char_4", 0, -11.5f) },
            Monsters = new List<MonsterDef>
            {
                M("Shark", 2, V(-12, -1), V(-2, -1), V(-7, 4)),
                M("Snake", 3, V(12, -1), V(2, -1), V(7, 4)),
                M("Ca_sau", 4, V(-12, 12), V(12, 12), V(4, 5), V(-4, 5)),
            },
            Pickups = new List<PickupDef> { P(BoosterKind.Turtle, 0, -9) },
        };

        // Forest 30 m: three tree bands with alternating gaps make a long zig-zag trail with small clumps in each zone; snake,
        // crocodiles and Dracula hold successive zones.
        static LevelBlueprint Level7() => new LevelBlueprint
        {
            Number = 7, Terrain = TerrainKind.Forest, MapSize = 30, TimeLimitSeconds = 120, TargetItems = 13, NpcSkill = "Low",
            PlayerSpawn = V(0, -13),
            Walls = new List<Rect>
            {
                R(-15, -6.75f, 20, 1.5f), R(-5, 0.25f, 20, 1.5f), R(-15, 7.25f, 20, 1.5f), R(-9, -12, 2, 2),
                R(6, -12, 2, 2), R(-2, -3.5f, 2, 2), R(3, 3.5f, 2, 2),
            },
            Items = new List<Vector3>
            {
                V(-12, -12), V(12, -12), V(7, -5), V(4, -9), V(10, -8), V(-12, -4),
                V(-3, -1), V(6, -1.5f), V(8, 4), V(-13, 3), V(-6, 5), V(7, 6),
                V(13, 5), V(-13, 13), V(-5, 11), V(5, 13),
            },
            Spots = new List<SpotDef>
            {
                S(HidingKind.Bush, -6, -11), S(HidingKind.Crate, 10, -2), S(HidingKind.Well, -10, 4.5f), S(HidingKind.Wardrobe, 9, 12),
                S(HidingKind.Bush, 0, 4),
            },
            Npcs = new List<NpcDef> { N("Char_2", -2, -13), N("Char_3", 2, -13), N("Char_4", 0, -11.5f) },
            Monsters = new List<MonsterDef>
            {
                M("Snake", 3, V(11, -2.5f), V(3, -4), V(-6, -2.5f)),
                M("Ca_sau", 4, V(-12, 4.5f), V(0, 6), V(10, 4.5f)),
                M("Ca_sau", 4, V(12, 12), V(-12, 12)),
                M("Dracula", 5, V(7, 3), V(10, 11), V(0, 10)),
            },
            Pickups = new List<PickupDef> { P(BoosterKind.PoisonSmoke, -10, -2) },
        };

        // Warehouse 32 m: four parallel container rows (three 6 m containers each, 3 m gaps). Patrols sweep the aisles;
        // half the items lie in the aisles (guarded), the rest in the south yard and side lanes.
        static LevelBlueprint Level8() => new LevelBlueprint
        {
            Number = 8, Terrain = TerrainKind.Warehouse, MapSize = 32, TimeLimitSeconds = 110, TargetItems = 14, NpcSkill = "Low",
            PlayerSpawn = V(0, -14),
            Walls = new List<Rect>
            {
                R(-12, -9.2f, 6, 2.4f), R(-3, -9.2f, 6, 2.4f), R(6, -9.2f, 6, 2.4f), R(-12, -3.2f, 6, 2.4f),
                R(-3, -3.2f, 6, 2.4f), R(6, -3.2f, 6, 2.4f), R(-12, 2.8f, 6, 2.4f), R(-3, 2.8f, 6, 2.4f),
                R(6, 2.8f, 6, 2.4f), R(-12, 8.8f, 6, 2.4f), R(-3, 8.8f, 6, 2.4f), R(6, 8.8f, 6, 2.4f),
            },
            Items = new List<Vector3>
            {
                V(-9, -5.5f), V(4.5f, -4.5f), V(0, 1.5f), V(-8, 0.5f), V(9, 7.5f), V(-4.5f, 6.5f),
                V(0, 13), V(10, 14), V(-12, -13), V(12, -13), V(-4, -12), V(4, -12),
                V(-14, -2), V(14, 4), V(-14, 10), V(4.5f, 10), V(-4.5f, -2),
            },
            Spots = new List<SpotDef>
            {
                S(HidingKind.Crate, -9, -12), S(HidingKind.Crate, 9, -12), S(HidingKind.Wardrobe, -14, 6), S(HidingKind.Well, 14, -6),
                S(HidingKind.Bush, 14, 12),
            },
            Npcs = new List<NpcDef> { N("Char_2", -2, -14), N("Char_3", 2, -14) },
            Monsters = new List<MonsterDef>
            {
                M("Ca_sau", 4, V(-13, -5), V(13, -5)),
                M("Dracula", 5, V(13, 1), V(-13, 1), V(-4.5f, -5)),
                M("Dracula", 5, V(-13, 7), V(13, 7)),
                M("Bach_tuoc", 6, V(-13, 13.5f), V(13, 13.5f), V(14, 7)),
            },
            Pickups = new List<PickupDef> { P(BoosterKind.Wand, 0, -11), P(BoosterKind.Bomb, 14, -10) },
        };

        // Warehouse 32 m: four columns of staggered 6 m containers. Patrols run up the three aisles, Mad King circles the
        // east/north/west edge; most items sit in the guarded aisles.
        static LevelBlueprint Level9() => new LevelBlueprint
        {
            Number = 9, Terrain = TerrainKind.Warehouse, MapSize = 32, TimeLimitSeconds = 100, TargetItems = 14, NpcSkill = "Low",
            PlayerSpawn = V(0, -14),
            Walls = new List<Rect>
            {
                R(-10.2f, -10, 2.4f, 6), R(-10.2f, -1, 2.4f, 6), R(-10.2f, 8, 2.4f, 6), R(-4.2f, -7, 2.4f, 6),
                R(-4.2f, 2, 2.4f, 6), R(-4.2f, 11, 2.4f, 3), R(1.8f, -10, 2.4f, 6), R(1.8f, -1, 2.4f, 6),
                R(1.8f, 8, 2.4f, 6), R(7.8f, -7, 2.4f, 6), R(7.8f, 2, 2.4f, 6), R(7.8f, 11, 2.4f, 3),
            },
            Items = new List<Vector3>
            {
                V(-6, -5), V(0, 3), V(6, 9), V(-6, 10), V(0, -3), V(13, 4),
                V(-3, 0.5f), V(3, -2.5f), V(9, 0.5f), V(-9, 6.5f), V(-14, -8), V(-12, -13),
                V(14, 14), V(5, -13), V(-14, 10), V(3, 6.5f), V(12, -14),
            },
            Spots = new List<SpotDef>
            {
                S(HidingKind.Crate, -9, -13), S(HidingKind.Wardrobe, 9, -13), S(HidingKind.Well, -14, 0), S(HidingKind.Bush, -3, 9.5f),
            },
            Npcs = new List<NpcDef> { N("Char_2", -2, -14), N("Char_3", 2, -14) },
            Monsters = new List<MonsterDef>
            {
                M("Dracula", 5, V(-6, -11), V(-6, 14)),
                M("Bach_tuoc", 6, V(0, 14), V(0, -6)),
                M("Bach_tuoc", 6, V(6, -11), V(6, 14)),
                M("Mad_King", 7, V(13, -11), V(13, 15), V(-13, 15), V(-13, -2)),
            },
            Pickups = new List<PickupDef> { P(BoosterKind.Turtle, -9, -2.5f), P(BoosterKind.PoisonSmoke, 9, 9.5f) },
        };

        // Warehouse 32 m: four long container rows with offset gaps (maze-like). Two octopi sweep the southern aisles, two
        // Mad Kings the northern ones; two thirds of the items lie on the patrol aisles.
        static LevelBlueprint Level10() => new LevelBlueprint
        {
            Number = 10, Terrain = TerrainKind.Warehouse, MapSize = 32, TimeLimitSeconds = 90, TargetItems = 15, NpcSkill = "Low",
            PlayerSpawn = V(0, -14),
            Walls = new List<Rect>
            {
                R(-14, -9.2f, 8, 2.4f), R(-3, -9.2f, 9, 2.4f), R(9, -9.2f, 5, 2.4f), R(-12, -2.2f, 9, 2.4f),
                R(0, -2.2f, 8, 2.4f), R(11, -2.2f, 5, 2.4f), R(-16, 4.8f, 7, 2.4f), R(-6, 4.8f, 9, 2.4f),
                R(6, 4.8f, 7, 2.4f), R(-12, 10.8f, 8, 2.4f), R(-1, 10.8f, 8, 2.4f), R(10, 10.8f, 4, 2.4f),
            },
            Items = new List<Vector3>
            {
                V(15, 2), V(4, -5), V(0, 2.5f), V(-8, 3), V(10, 9.5f), V(-6, 8.5f),
                V(2, 14.5f), V(-10, 15), V(-12, -13), V(12, -13), V(-5, -12), V(5, -12),
                V(-4.5f, -8), V(7.5f, -8), V(-1.5f, -1), V(9.5f, -1), V(-7.5f, 6), V(4.5f, 6),
            },
            Spots = new List<SpotDef>
            {
                S(HidingKind.Crate, -9, -12), S(HidingKind.Wardrobe, 9, -12), S(HidingKind.Well, -14, 12), S(HidingKind.Bush, -2.5f, 12),
            },
            Npcs = new List<NpcDef> { N("Char_2", -2, -14), N("Char_3", 2, -14) },
            Monsters = new List<MonsterDef>
            {
                M("Bach_tuoc", 6, V(-14, -4.5f), V(14, -4.5f)),
                M("Bach_tuoc", 6, V(14, 2.5f), V(-14, 2.5f), V(-14, -4.5f)),
                M("Mad_King", 7, V(-14, 9), V(14, 9), V(14.5f, 3)),
                M("Mad_King", 7, V(-14, 14.5f), V(14, 14.5f), V(8.5f, 9)),
            },
            Pickups = new List<PickupDef> { P(BoosterKind.Wand, 12, -11), P(BoosterKind.Bomb, -14, -1) },
        };
    }
}
