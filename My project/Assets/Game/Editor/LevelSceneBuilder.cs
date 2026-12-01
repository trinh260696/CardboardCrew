using System.Collections.Generic;
using System.IO;
using CardboardCrew.Core;
using CardboardCrew.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CardboardCrew.EditorTools
{
    /// <summary>
    /// Turns the 10 <see cref="LevelBlueprints"/> into themed scenes Level01..Level10 plus their <see cref="LevelDefinition"/>
    /// assets. Re-running rebuilds every scene, level asset and NavMesh from scratch.
    /// </summary>
    public static class LevelSceneBuilder
    {
        public const string SceneDir = "Assets/Game/Scenes/Levels";
        public const string LevelDir = "Assets/Game/Data/Levels";
        const float WallThickness = 0.5f;

        public static string ScenePath(int number) => $"{SceneDir}/Level{number:00}.unity";
        public static string LevelPath(int number) => $"{LevelDir}/Level{number:00}.asset";
        public static string SceneName(int number) => $"Level{number:00}";

        [MenuItem("CardboardCrew/Build Level Scenes")]
        public static void BuildAll()
        {
            DataAssetGenerator.GenerateAll();
            LevelSceneKit.EnsureWallsLayer();
            var sprites = PlaceholderArt.EnsureAll();
            BoosterAssetBuilder.BuildAll();
            var boosterPrefabs = AssetDatabase.LoadAssetAtPath<BoosterPrefabs>(BoosterAssetBuilder.PrefabsAssetPath);
            Directory.CreateDirectory(SceneDir);
            Directory.CreateDirectory(LevelDir);
            Directory.CreateDirectory(LevelSceneKit.PrefabDir);

            try
            {
                foreach (var b in LevelBlueprints.All) Build(b, sprites, boosterPrefabs);
            }
            finally
            {
                RestorePrefabDefaults();
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[LevelSceneBuilder] Built " + LevelBlueprints.All.Count + " levels");
        }

        static void Build(LevelBlueprint b, Dictionary<string, Sprite> sprites, BoosterPrefabs boosterPrefabs)
        {
            var theme = TerrainThemes.For(b.Terrain);
            var spriteMat = LevelSceneKit.SpriteMaterial();
            float half = b.MapSize / 2f;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Static world first: the NavMesh must be baked before characters exist.
            LevelSceneKit.Sun();
            var ground = LevelSceneKit.Ground(half, LevelSceneKit.LitMaterial("Ground_" + b.Terrain, theme.Ground));
            var wallMat = LevelSceneKit.LitMaterial("Wall_" + b.Terrain, theme.Wall);
            var walls = new GameObject("Walls");
            float wy = theme.WallHeight / 2f;
            float full = b.MapSize + WallThickness;
            LevelSceneKit.Wall(walls, wallMat, new Vector3(0, wy, half), new Vector3(full, theme.WallHeight, WallThickness));
            LevelSceneKit.Wall(walls, wallMat, new Vector3(0, wy, -half), new Vector3(full, theme.WallHeight, WallThickness));
            LevelSceneKit.Wall(walls, wallMat, new Vector3(half, wy, 0), new Vector3(WallThickness, theme.WallHeight, full));
            LevelSceneKit.Wall(walls, wallMat, new Vector3(-half, wy, 0), new Vector3(WallThickness, theme.WallHeight, full));
            foreach (var r in b.Walls)
                LevelSceneKit.Wall(walls, wallMat, new Vector3(r.center.x, wy, r.center.y), new Vector3(r.width, theme.WallHeight, r.height));

            LevelSceneKit.BakeNavMesh(ground, $"{SceneDir}/Level{b.Number:00}_NavMesh.asset");

            // Hiding spots, items, decorations (visual only).
            var spots = new GameObject("HidingSpots");
            for (int i = 0; i < b.Spots.Count; i++)
            {
                var s = b.Spots[i];
                LevelSceneKit.Spot(spots, s.Kind + "_" + i, sprites[SpotSprite(theme, s.Kind)], spriteMat, s.Position, SpotSize(s.Kind));
            }
            var items = new GameObject("Items");
            foreach (var pos in b.Items) LevelSceneKit.Item(items, sprites["item"], spriteMat, pos);
            BuildDecor(b, theme, sprites, spriteMat);

            // Rules.
            var skill = AssetDatabase.LoadAssetAtPath<NpcSkillProfile>($"{DataAssetGenerator.DataRoot}/Npc/NpcSkill_{b.NpcSkill}.asset");
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(LevelPath(b.Number));
            if (level == null)
            {
                level = ScriptableObject.CreateInstance<LevelDefinition>();
                AssetDatabase.CreateAsset(level, LevelPath(b.Number));
            }
            level.TimeLimitSeconds = b.TimeLimitSeconds;
            level.TargetItems = b.TargetItems;
            level.NpcSkill = skill;
            EditorUtility.SetDirty(level);
            LevelSceneKit.AudioInstaller(AudioEvent.MusicLevel);
            new GameObject("Match").AddComponent<MatchController>().Level = level;

            // Characters (prefabs are rebuilt each run).
            var player = LevelSceneKit.Place(LevelSceneKit.PlayerPrefab(sprites, spriteMat, boosterPrefabs), b.PlayerSpawn);
            foreach (var n in b.Npcs)
            {
                // The shared prefab carries no skill: each scene's instance overrides it, so a later level cannot change an earlier one.
                var npc = LevelSceneKit.Place(LevelSceneKit.NpcPrefab(n.Folder, sprites["box"], spriteMat, null), n.Spawn);
                var controller = npc.GetComponent<NpcController>();
                controller.Skill = skill;
                controller.MoveSpeed = LevelBlueprintRules.NpcSpeed;
                PrefabUtility.RecordPrefabInstancePropertyModifications(controller);
            }
            var routes = new GameObject("PatrolRoutes");
            foreach (var m in b.Monsters) LevelSceneKit.Monster(m.Folder, m.Tier, routes, sprites["stars"], m.Route);

            var pickups = new GameObject("BoosterPickups");
            foreach (var p in b.Pickups)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{BoosterAssetBuilder.PrefabDir}/Pickup_{p.Kind}.prefab");
                LevelSceneKit.Place(prefab, p.Position).transform.SetParent(pickups.transform);
            }

            LevelSceneKit.Camera(player.transform, SkyColor(b.Terrain));
            LevelSceneKit.EventSystemObject();
            LevelSceneKit.BuildHud();

            EditorSceneManager.SaveScene(scene, ScenePath(b.Number));
        }

        /// <summary>
        /// Gives the shared prefabs back the defaults the sandbox scene relies on (NPC skill Mid; monster tiers 0/1/2 for
        /// Enemy_2/Enemy_4/Shark); level scenes override both per instance.
        /// </summary>
        static void RestorePrefabDefaults()
        {
            var mid = AssetDatabase.LoadAssetAtPath<NpcSkillProfile>($"{DataAssetGenerator.DataRoot}/Npc/NpcSkill_Mid.asset");
            foreach (var folder in new[] { "Char_2", "Char_3", "Char_4", "Char_5" })
                EditPrefab($"{LevelSceneKit.PrefabDir}/Npc_{folder}.prefab", root => root.GetComponent<NpcController>().Skill = mid);

            var sandboxTiers = new[] { ("Enemy_2", 0), ("Enemy_4", 1), ("Shark", 2) };
            foreach (var (folder, level) in sandboxTiers)
            {
                var tier = AssetDatabase.LoadAssetAtPath<MonsterTierProfile>($"{DataAssetGenerator.DataRoot}/Tiers/Tier{level}.asset");
                EditPrefab($"{LevelSceneKit.PrefabDir}/Monster_{folder}.prefab", root => root.GetComponent<MonsterController>().Tier = tier);
            }
        }

        static void EditPrefab(string path, System.Action<GameObject> edit)
        {
            if (!File.Exists(path)) return;
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                edit(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static string SpotSprite(TerrainTheme t, HidingKind k)
        {
            switch (k)
            {
                case HidingKind.Bush: return t.BushSprite;
                case HidingKind.Crate: return t.CrateSprite;
                case HidingKind.Well: return t.WellSprite;
                default: return t.WardrobeSprite;
            }
        }

        static float SpotSize(HidingKind k)
        {
            switch (k)
            {
                case HidingKind.Bush: return 1.6f;
                case HidingKind.Crate: return 1.4f;
                case HidingKind.Well: return 1.5f;
                default: return 1.8f;
            }
        }

        static Color SkyColor(TerrainKind k)
        {
            switch (k)
            {
                case TerrainKind.Forest: return new Color(0.10f, 0.20f, 0.15f);
                case TerrainKind.Warehouse: return new Color(0.22f, 0.24f, 0.28f);
                default: return new Color(0.45f, 0.65f, 0.85f);
            }
        }

        /// <summary>Deterministic scatter of billboarded sprites: no colliders, kept clear of walls and gameplay points.</summary>
        static void BuildDecor(LevelBlueprint b, TerrainTheme theme, Dictionary<string, Sprite> sprites, Material spriteMat)
        {
            var parent = new GameObject("Decor");
            var rng = new System.Random(1000 + b.Number);
            float limit = b.MapSize / 2f - 1f;
            int target = Mathf.RoundToInt(b.MapSize * b.MapSize / 20f);
            var keepClear = new List<Vector3> { b.PlayerSpawn };
            keepClear.AddRange(b.Items);
            foreach (var s in b.Spots) keepClear.Add(s.Position);
            foreach (var n in b.Npcs) keepClear.Add(n.Spawn);
            foreach (var p in b.Pickups) keepClear.Add(p.Position);
            foreach (var m in b.Monsters) keepClear.AddRange(m.Route);

            int placed = 0;
            for (int attempt = 0; attempt < target * 40 && placed < target; attempt++)
            {
                var pos = new Vector3((float)(rng.NextDouble() * 2 - 1) * limit, 0f, (float)(rng.NextDouble() * 2 - 1) * limit);
                bool ok = true;
                foreach (var w in b.Walls)
                    if (new Rect(w.x - 0.6f, w.y - 0.6f, w.width + 1.2f, w.height + 1.2f).Contains(new Vector2(pos.x, pos.z))) { ok = false; break; }
                if (!ok) continue;
                foreach (var k in keepClear)
                    if (LevelBlueprintRules.FlatDistance(pos, k) < 1.2f) { ok = false; break; }
                if (!ok) continue;
                var sprite = sprites[theme.DecorSprites[rng.Next(theme.DecorSprites.Length)]];
                var d = LevelSceneKit.Billboarded(parent.transform, "Piece", sprite, spriteMat, 0.5f);
                d.transform.position = pos + new Vector3(0, 0.25f, 0);
                placed++;
            }
        }
    }
}
