using System.IO;
using System.Linq;
using CardboardCrew.Core;
using CardboardCrew.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CardboardCrew.EditorTools
{
    /// <summary>
    /// Builds the playable sandbox level (Plan 1, Task 10): greybox map, NavMesh, Spine characters as prefabs,
    /// hiding spots, items, camera and HUD. Re-running rebuilds the scene and prefabs from scratch.
    /// </summary>
    public static class SandboxSceneBuilder
    {
        public const string ScenePath = "Assets/Game/Scenes/Sandbox.unity";
        public const string PrefabDir = LevelSceneKit.PrefabDir;
        public const string LevelPath = "Assets/Game/Data/Levels/Sandbox.asset";
        public const int WallsLayer = LevelSceneKit.WallsLayer;

        const float MapHalf = 12f;

        [MenuItem("CardboardCrew/Build Sandbox Scene")]
        public static void Build()
        {
            DataAssetGenerator.GenerateAll();
            LevelSceneKit.EnsureWallsLayer();
            var sprites = PlaceholderArt.EnsureAll();
            BoosterAssetBuilder.BuildAll();
            var boosterPrefabs = AssetDatabase.LoadAssetAtPath<BoosterPrefabs>(BoosterAssetBuilder.PrefabsAssetPath);
            var spriteMat = LevelSceneKit.SpriteMaterial();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Static world first: the NavMesh must be baked before characters (their meshes would be collected).
            LevelSceneKit.Sun();
            var ground = LevelSceneKit.Ground(MapHalf, LevelSceneKit.LitMaterial("Ground", new Color(0.55f, 0.75f, 0.4f)));

            var wallMat = LevelSceneKit.LitMaterial("Wall", new Color(0.55f, 0.42f, 0.3f));
            var walls = new GameObject("Walls");
            LevelSceneKit.Wall(walls, wallMat, new Vector3(0, 0.75f, MapHalf), new Vector3(MapHalf * 2, 1.5f, 0.5f));
            LevelSceneKit.Wall(walls, wallMat, new Vector3(0, 0.75f, -MapHalf), new Vector3(MapHalf * 2, 1.5f, 0.5f));
            LevelSceneKit.Wall(walls, wallMat, new Vector3(MapHalf, 0.75f, 0), new Vector3(0.5f, 1.5f, MapHalf * 2));
            LevelSceneKit.Wall(walls, wallMat, new Vector3(-MapHalf, 0.75f, 0), new Vector3(0.5f, 1.5f, MapHalf * 2));
            LevelSceneKit.Wall(walls, wallMat, new Vector3(-6, 0.75f, 2), new Vector3(4, 1.5f, 0.6f));
            LevelSceneKit.Wall(walls, wallMat, new Vector3(6, 0.75f, 2), new Vector3(4, 1.5f, 0.6f));
            LevelSceneKit.Wall(walls, wallMat, new Vector3(0, 0.75f, 5), new Vector3(0.6f, 1.5f, 4));
            LevelSceneKit.Wall(walls, wallMat, new Vector3(-7, 0.75f, -4), new Vector3(0.6f, 1.5f, 4));
            LevelSceneKit.Wall(walls, wallMat, new Vector3(7, 0.75f, -4), new Vector3(0.6f, 1.5f, 4));
            LevelSceneKit.Wall(walls, wallMat, new Vector3(0, 0.75f, -3), new Vector3(3, 1.5f, 0.6f));

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            LevelSceneKit.BakeNavMesh(ground, "Assets/Game/Scenes/Sandbox_NavMesh.asset");

            // Hiding spots and items.
            var spots = new GameObject("HidingSpots");
            LevelSceneKit.Spot(spots, "Bush", sprites["bush"], spriteMat, new Vector3(-9, 0, 8), 1.6f);
            LevelSceneKit.Spot(spots, "Crate", sprites["crate"], spriteMat, new Vector3(9, 0, 8), 1.4f);
            LevelSceneKit.Spot(spots, "Well", sprites["well"], spriteMat, new Vector3(-3, 0, -6), 1.5f);
            LevelSceneKit.Spot(spots, "Wardrobe", sprites["wardrobe"], spriteMat, new Vector3(4, 0, -1), 1.8f);

            var items = new GameObject("Items");
            var itemSpots = new[]
            {
                new Vector3(-10, 0, 10), new Vector3(-4, 0, 9), new Vector3(3, 0, 10), new Vector3(10, 0, 10),
                new Vector3(-10, 0, 4), new Vector3(-3, 0, 4), new Vector3(3, 0, 3), new Vector3(10, 0, 4),
                new Vector3(-9, 0, -2), new Vector3(-4, 0, -1), new Vector3(9, 0, -2), new Vector3(-10, 0, -10),
                new Vector3(5, 0, -8), new Vector3(10, 0, -10),
            };
            foreach (var pos in itemSpots) LevelSceneKit.Item(items, sprites["item"], spriteMat, pos);

            // Level rules.
            var mid = AssetDatabase.LoadAssetAtPath<NpcSkillProfile>($"{DataAssetGenerator.DataRoot}/Npc/NpcSkill_Mid.asset");
            var level = DataAssetGenerator.CreateIfMissing<LevelDefinition>(LevelPath, l =>
            {
                l.TimeLimitSeconds = 120f;
                l.TargetItems = 12;
                l.NpcSkill = mid;
            });
            LevelSceneKit.AudioInstaller(AudioEvent.MusicLevel);
            var match = new GameObject("Match").AddComponent<MatchController>();
            match.Level = level;

            // Characters (prefabs rebuilt each run).
            Directory.CreateDirectory(PrefabDir);
            var player = LevelSceneKit.Place(LevelSceneKit.PlayerPrefab(sprites, spriteMat, boosterPrefabs), new Vector3(0, 0, -9));
            var npcFolders = new[] { "Char_2", "Char_3", "Char_4", "Char_5" };
            var npcSpawns = new[] { new Vector3(-2, 0, -9), new Vector3(2, 0, -9), new Vector3(-4, 0, -8), new Vector3(4, 0, -8) };
            for (int i = 0; i < npcFolders.Length; i++)
            {
                var npc = LevelSceneKit.Place(LevelSceneKit.NpcPrefab(npcFolders[i], sprites["box"], spriteMat, mid), npcSpawns[i]);
                npc.GetComponent<NpcController>().Skill = level.NpcSkill;
            }

            var routes = new GameObject("PatrolRoutes");
            LevelSceneKit.Monster("Enemy_2", 0, routes, sprites["stars"], new[] { new Vector3(-9, 0, 6), new Vector3(-3, 0, 7), new Vector3(-3, 0, 0), new Vector3(-9, 0, 0) });
            LevelSceneKit.Monster("Enemy_4", 1, routes, sprites["stars"], new[] { new Vector3(9, 0, 6), new Vector3(3, 0, 7), new Vector3(3, 0, 0), new Vector3(9, 0, 0) });
            LevelSceneKit.Monster("Shark", 2, routes, sprites["stars"], new[] { new Vector3(-8, 0, -7), new Vector3(-2, 0, -10), new Vector3(8, 0, -10), new Vector3(9, 0, -6) });

            // Booster pickups (prefabs built by BoosterAssetBuilder).
            var pickups = new GameObject("BoosterPickups");
            var pickupSpots = new (BoosterKind kind, Vector3 pos)[]
            {
                (BoosterKind.Turtle, new Vector3(-6, 0, -9)), (BoosterKind.Bomb, new Vector3(6, 0, 6)),
                (BoosterKind.Wand, new Vector3(-6, 0, 8)), (BoosterKind.PoisonSmoke, new Vector3(8, 0, -6)),
                (BoosterKind.Food, new Vector3(0, 0, 8)),
            };
            foreach (var (kind, pos) in pickupSpots)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{BoosterAssetBuilder.PrefabDir}/Pickup_{kind}.prefab");
                LevelSceneKit.Place(prefab, pos).transform.SetParent(pickups.transform);
            }

            // Camera, input, HUD.
            LevelSceneKit.Camera(player.transform, new Color(0.45f, 0.65f, 0.85f));
            LevelSceneKit.EventSystemObject();
            LevelSceneKit.BuildHud();

            EditorSceneManager.SaveScene(scene, ScenePath);
            LevelSceneKit.AddSceneToBuild(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[SandboxSceneBuilder] Built " + ScenePath);
        }
    }
}
