using System;
using System.Collections.Generic;
using System.Linq;
using CardboardCrew.Core;
using CardboardCrew.EditorTools;
using NUnit.Framework;
using UnityEngine;

namespace CardboardCrew.Tests.EditMode
{
    public class LevelBlueprintTests
    {
        struct Row
        {
            public TerrainKind Terrain; public float Map; public int[] Tiers; public int Npcs; public string Skill;
            public int Target; public int Placed; public float Time; public int Spots; public BoosterKind[] Pickups;
        }

        static Row R(TerrainKind t, float map, int[] tiers, int npcs, string skill, int target, int placed, float time, int spots, params BoosterKind[] pickups) =>
            new Row { Terrain = t, Map = map, Tiers = tiers, Npcs = npcs, Skill = skill, Target = target, Placed = placed, Time = time, Spots = spots, Pickups = pickups };

        // Binding difficulty table (plan 4, Global Constraints).
        static readonly Row[] Table =
        {
            R(TerrainKind.Village, 24, new[] { 0, 0 }, 4, "High", 8, 11, 150, 8, BoosterKind.Food),
            R(TerrainKind.Village, 24, new[] { 0, 0, 1 }, 4, "High", 9, 12, 140, 8, BoosterKind.Bomb),
            R(TerrainKind.Village, 26, new[] { 0, 1, 1 }, 4, "Mid", 10, 13, 140, 7, BoosterKind.Turtle, BoosterKind.Food),
            R(TerrainKind.Forest, 28, new[] { 1, 1, 2 }, 4, "Mid", 11, 14, 130, 7, BoosterKind.Wand),
            R(TerrainKind.Forest, 28, new[] { 1, 2, 3 }, 3, "Mid", 12, 15, 130, 6, BoosterKind.Bomb, BoosterKind.Food),
            R(TerrainKind.Forest, 30, new[] { 2, 3, 4 }, 3, "Mid", 12, 15, 120, 6, BoosterKind.Turtle),
            R(TerrainKind.Forest, 30, new[] { 3, 4, 4, 5 }, 3, "Low", 13, 16, 120, 5, BoosterKind.PoisonSmoke),
            R(TerrainKind.Warehouse, 32, new[] { 4, 5, 5, 6 }, 2, "Low", 14, 17, 110, 5, BoosterKind.Wand, BoosterKind.Bomb),
            R(TerrainKind.Warehouse, 32, new[] { 5, 6, 6, 7 }, 2, "Low", 14, 17, 100, 4, BoosterKind.Turtle, BoosterKind.PoisonSmoke),
            R(TerrainKind.Warehouse, 32, new[] { 6, 6, 7, 7 }, 2, "Low", 15, 18, 90, 4, BoosterKind.Wand, BoosterKind.Bomb),
        };

        [Test]
        public void Blueprints_Exactly10_Numbered1To10()
        {
            var all = LevelBlueprints.All;
            Assert.AreEqual(10, all.Count);
            for (int i = 0; i < all.Count; i++) Assert.AreEqual(i + 1, all[i].Number);
        }

        [Test]
        public void Blueprints_AllValid()
        {
            foreach (var b in LevelBlueprints.All)
                CollectionAssert.IsEmpty(LevelBlueprintRules.Validate(b).ToList(), $"Level {b.Number}");
        }

        [Test]
        public void Blueprints_MatchDifficultyTable()
        {
            for (int i = 0; i < Table.Length; i++)
            {
                var b = LevelBlueprints.All[i];
                var r = Table[i];
                string at = $"Level {b.Number}";
                Assert.AreEqual(r.Terrain, b.Terrain, at);
                Assert.AreEqual(r.Map, b.MapSize, at);
                CollectionAssert.AreEqual(r.Tiers, b.Monsters.Select(m => m.Tier).OrderBy(t => t).ToArray(), at);
                Assert.AreEqual(r.Npcs, b.Npcs.Count, at);
                Assert.AreEqual(r.Skill, b.NpcSkill, at);
                Assert.AreEqual(r.Target, b.TargetItems, at);
                Assert.AreEqual(r.Placed, b.Items.Count, at);
                Assert.AreEqual(r.Time, b.TimeLimitSeconds, at);
                Assert.AreEqual(r.Spots, b.Spots.Count, at);
                CollectionAssert.AreEquivalent(r.Pickups, b.Pickups.Select(p => p.Kind).ToArray(), at);
            }
        }

        [Test]
        public void Blueprints_DifficultyNonDecreasing()
        {
            var all = LevelBlueprints.All;
            for (int i = 1; i < all.Count; i++)
            {
                var a = all[i - 1];
                var b = all[i];
                string at = $"Level {a.Number} -> {b.Number}";
                Assert.GreaterOrEqual(b.Monsters.Sum(m => m.Tier), a.Monsters.Sum(m => m.Tier), at + " tier sum");
                Assert.GreaterOrEqual(b.TargetItems, a.TargetItems, at + " target");
                Assert.LessOrEqual(b.TimeLimitSeconds, a.TimeLimitSeconds, at + " time");
                Assert.LessOrEqual(b.Npcs.Count, a.Npcs.Count, at + " npcs");
                Assert.LessOrEqual(b.Spots.Count, a.Spots.Count, at + " spots");
            }
        }

        [Test]
        public void Blueprints_MonsterFolderMatchesTier()
        {
            foreach (var b in LevelBlueprints.All)
                foreach (var m in b.Monsters)
                {
                    Assert.IsTrue(LevelBlueprintRules.TierFolders.ContainsKey(m.Tier), $"Level {b.Number} tier {m.Tier}");
                    CollectionAssert.Contains(LevelBlueprintRules.TierFolders[m.Tier], m.Folder, $"Level {b.Number}");
                }
        }

        [Test]
        public void Blueprints_ItemPlacementRule()
        {
            foreach (var b in LevelBlueprints.All)
            {
                if (b.Number <= 3)
                {
                    foreach (var item in b.Items)
                        foreach (var m in b.Monsters)
                            foreach (var p in m.Route)
                                Assert.GreaterOrEqual(LevelBlueprintRules.FlatDistance(item, p), 4f,
                                    $"Level {b.Number}: item {item} too close to {m.Folder} route point {p}");
                }
                else if (b.Number >= 8)
                {
                    int guarded = b.Items.Count(item => b.Monsters.Any(m => LevelBlueprintRules.DistanceToRoute(item, m.Route) <= 3f));
                    Assert.GreaterOrEqual(guarded * 3, b.Items.Count, $"Level {b.Number}: only {guarded}/{b.Items.Count} items near a patrol route");
                }
            }
        }

        [Test]
        public void Blueprints_IdleNpcsCannotCollectTargetQuickly()
        {
            foreach (var b in LevelBlueprints.All)
                Assert.GreaterOrEqual(LevelBlueprintRules.IdleCollectionSeconds(b), LevelBlueprintRules.MinIdleCollectionSeconds,
                    $"Level {b.Number}: NPCs alone would finish too fast");
        }

        [Test]
        public void Rules_RejectItemsClusteredAtNpcSpawns()
        {
            var bad = new LevelBlueprint
            {
                Number = 97, Terrain = TerrainKind.Village, MapSize = 24, TimeLimitSeconds = 100, TargetItems = 2, NpcSkill = "Mid",
                PlayerSpawn = new Vector3(0, 0, -10),
                Items = new List<Vector3> { new Vector3(-3, 0, -8), new Vector3(3, 0, -8), new Vector3(0, 0, -5) },
                Npcs = new List<NpcDef> { new NpcDef { Folder = "Char_2", Spawn = new Vector3(0, 0, -9) } },
                Monsters = new List<MonsterDef>
                {
                    new MonsterDef { Folder = "Enemy_2", Tier = 0, Route = new[] { new Vector3(-5, 0, 9), new Vector3(5, 0, 9) } }
                },
            };
            var errors = LevelBlueprintRules.Validate(bad).ToList();
            Assert.IsTrue(errors.Any(e => e.Contains("idle NPCs")), string.Join(Environment.NewLine, errors));
        }

        static float DistanceToRect(Rect r, Vector3 p)
        {
            float dx = Mathf.Max(r.xMin - p.x, 0f, p.x - r.xMax);
            float dz = Mathf.Max(r.yMin - p.z, 0f, p.z - r.yMax);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        [Test]
        public void Blueprints_GameplayPointsClearOfWalls()
        {
            var bad = new List<string>();
            foreach (var b in LevelBlueprints.All)
            {
                var points = b.Items.Select((p, i) => ($"item #{i}", p))
                    .Concat(b.Spots.Select((s, i) => ($"spot #{i}", s.Position)))
                    .Concat(b.Pickups.Select(p => ($"pickup {p.Kind}", p.Position)));
                foreach (var (label, p) in points)
                    foreach (var w in b.Walls)
                        if (DistanceToRect(w, p) < LevelBlueprintRules.MinWallClearance)
                            bad.Add($"Level {b.Number}: {label} {p} is {DistanceToRect(w, p):F2} m from wall {w}");
            }
            CollectionAssert.IsEmpty(bad, string.Join(Environment.NewLine, bad));
        }

        static LevelBlueprint SmallValid(int number) => new LevelBlueprint
        {
            Number = number, Terrain = TerrainKind.Village, MapSize = 60, TimeLimitSeconds = 100, TargetItems = 1, NpcSkill = "Mid",
            PlayerSpawn = new Vector3(0, 0, -26),
            Items = new List<Vector3> { new Vector3(-20, 0, 25), new Vector3(20, 0, 25), new Vector3(0, 0, 25) },
            Npcs = new List<NpcDef> { new NpcDef { Folder = "Char_2", Spawn = new Vector3(0, 0, -25) } },
            Monsters = new List<MonsterDef>
            {
                new MonsterDef { Folder = "Enemy_2", Tier = 0, Route = new[] { new Vector3(-5, 0, 0), new Vector3(5, 0, 0) } }
            },
        };

        [Test]
        public void Rules_SmallValidBlueprintPasses()
        {
            CollectionAssert.IsEmpty(LevelBlueprintRules.Validate(SmallValid(90)).ToList());
        }

        [Test]
        public void Rules_RejectItemUnreachableFromSpawn()
        {
            var bad = SmallValid(96);
            // A closed pen around (20, 25): the item inside cannot be reached.
            bad.Walls = new List<Rect>
            {
                new Rect(18, 23, 4, 0.4f), new Rect(18, 26.6f, 4, 0.4f), new Rect(18, 23, 0.4f, 4), new Rect(21.6f, 23, 0.4f, 4),
            };
            var errors = LevelBlueprintRules.Validate(bad).ToList();
            Assert.IsTrue(errors.Any(e => e.Contains("item #1") && e.Contains("unreachable")), string.Join(Environment.NewLine, errors));
        }

        [Test]
        public void Rules_RejectEmptyItemList()
        {
            var bad = SmallValid(95);
            bad.Items = new List<Vector3>();
            var errors = LevelBlueprintRules.Validate(bad).ToList();
            Assert.IsTrue(errors.Any(e => e.Contains("no items")), string.Join(Environment.NewLine, errors));
        }

        [Test]
        public void Rules_RejectGameplayPointsNearWalls()
        {
            var bad = SmallValid(94);
            bad.Walls = new List<Rect> { new Rect(-20, 4, 30, 0.4f) };
            bad.Items.Add(new Vector3(0, 0, 4.7f));                                                      // item #3, 0.3 m north of the fence
            bad.Spots = new List<SpotDef> { new SpotDef { Kind = HidingKind.Bush, Position = new Vector3(5, 0, 3.8f) } }; // 0.2 m south
            bad.Pickups = new List<PickupDef> { new PickupDef { Kind = BoosterKind.Food, Position = new Vector3(-5, 0, 4.8f) } }; // 0.4 m
            var errors = LevelBlueprintRules.Validate(bad).ToList();
            string all = string.Join(Environment.NewLine, errors);
            Assert.IsTrue(errors.Any(e => e.Contains("item #3") && e.Contains("0.5 m of wall")), all);
            Assert.IsTrue(errors.Any(e => e.Contains("spot #0") && e.Contains("0.5 m of wall")), all);
            Assert.IsTrue(errors.Any(e => e.Contains("pickup Food") && e.Contains("0.5 m of wall")), all);
        }

        [Test]
        public void Rules_DistanceToRoute_UsesSegmentsIncludingLoopClosure()
        {
            var route = new[] { new Vector3(0, 0, 0), new Vector3(10, 0, 0), new Vector3(10, 0, 10) };
            Assert.AreEqual(2f, LevelBlueprintRules.DistanceToRoute(new Vector3(5, 0, 2), route), 1e-4f);
            // Closing segment (10,10) -> (0,0) passes through (5,5).
            Assert.AreEqual(0f, LevelBlueprintRules.DistanceToRoute(new Vector3(5, 0, 5), route), 1e-4f);
        }

        [Test]
        public void Rules_RejectWrongFolderAndTooFewItems()
        {
            var bad = new LevelBlueprint
            {
                Number = 99, Terrain = TerrainKind.Village, MapSize = 20, TimeLimitSeconds = 100, TargetItems = 5, NpcSkill = "Mid",
                PlayerSpawn = new Vector3(0, 0, -8),
                Items = new List<Vector3> { new Vector3(5, 0, 5), new Vector3(-5, 0, 5) },
                Npcs = new List<NpcDef> { new NpcDef { Folder = "Char_2", Spawn = new Vector3(1, 0, -8) } },
                Monsters = new List<MonsterDef>
                {
                    new MonsterDef { Folder = "Mad_King", Tier = 0, Route = new[] { new Vector3(-5, 0, 0), new Vector3(5, 0, 0) } }
                },
            };
            var errors = LevelBlueprintRules.Validate(bad).ToList();
            Assert.GreaterOrEqual(errors.Count, 2, string.Join("\n", errors));
            Assert.IsTrue(errors.Any(e => e.Contains("Mad_King")), string.Join("\n", errors));
            Assert.IsTrue(errors.Any(e => e.Contains("items")), string.Join("\n", errors));
        }

        [Test]
        public void Rules_RejectBadNpcsRoutesBoundsOverlapsAndSpawnInWall()
        {
            var bad = new LevelBlueprint
            {
                Number = 98, Terrain = TerrainKind.Forest, MapSize = 20, TimeLimitSeconds = 100, TargetItems = 1, NpcSkill = "Mid",
                PlayerSpawn = new Vector3(0, 0, 0),
                Walls = new List<Rect> { new Rect(-1, -1, 2, 2) },
                Items = new List<Vector3> { new Vector3(5, 0, 5), new Vector3(5.5f, 0, 5), new Vector3(30, 0, 0) },
                Npcs = new List<NpcDef>
                {
                    new NpcDef { Folder = "Char_1", Spawn = new Vector3(2, 0, -5) },
                    new NpcDef { Folder = "Char_2", Spawn = new Vector3(2, 0, -5) },
                    new NpcDef { Folder = "Char_3", Spawn = new Vector3(2, 0, -5) },
                    new NpcDef { Folder = "Char_4", Spawn = new Vector3(2, 0, -5) },
                    new NpcDef { Folder = "Char_5", Spawn = new Vector3(2, 0, -5) },
                },
                Monsters = new List<MonsterDef>
                {
                    new MonsterDef { Folder = "Shark", Tier = 2, Route = new[] { new Vector3(5, 0, -5) } }
                },
            };
            var errors = LevelBlueprintRules.Validate(bad).ToList();
            string all = string.Join("\n", errors);
            Assert.IsTrue(errors.Any(e => e.Contains("NPC") && e.Contains("more than 4")), all);
            Assert.IsTrue(errors.Any(e => e.Contains("Char_1")), all);
            Assert.IsTrue(errors.Any(e => e.Contains("route")), all);
            Assert.IsTrue(errors.Any(e => e.Contains("outside")), all);
            Assert.IsTrue(errors.Any(e => e.Contains("within 1 m")), all);
            Assert.IsTrue(errors.Any(e => e.Contains("Player spawn") && e.Contains("wall")), all);
        }
    }
}
