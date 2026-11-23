using System.IO;
using System.Linq;
using CardboardCrew.Core;
using CardboardCrew.Game;
using Spine.Unity;
using UnityEditor;
using UnityEngine;

namespace CardboardCrew.EditorTools
{
    /// <summary>Builds the booster data assets and prefabs (traps now; later tasks add more) from the Spine art.</summary>
    public static class BoosterAssetBuilder
    {
        public const string TrapDataDir = DataAssetGenerator.DataRoot + "/Traps";
        public const string PrefabDir = "Assets/Game/Prefabs/Boosters";
        public const string PrefabsAssetPath = DataAssetGenerator.DataRoot + "/BoosterPrefabs.asset";
        const float CameraPitch = 52f;
        const float TrapHeight = 1f;

        struct TrapSpec
        {
            public BoosterKind Kind;
            public string Folder;
            public TrapTrigger Trigger;
            public float Radius;
            public string Idle, Fire;
            public bool Arrow, Smoke;
        }

        static readonly TrapSpec[] Specs =
        {
            new TrapSpec { Kind = BoosterKind.TrapClamp, Folder = "Bay_kep", Trigger = TrapTrigger.Step, Radius = BoosterTuning.TrapTriggerRadius, Idle = "anim_open", Fire = "anim_close" },
            new TrapSpec { Kind = BoosterKind.TrapBat, Folder = "Con_doi", Trigger = TrapTrigger.Step, Radius = BoosterTuning.TrapTriggerRadius, Idle = "idle", Fire = "attack" },
            new TrapSpec { Kind = BoosterKind.TrapBow, Folder = "Cung", Trigger = TrapTrigger.Ranged, Radius = BoosterTuning.BowRadius, Idle = "idle", Fire = "shoot", Arrow = true },
            new TrapSpec { Kind = BoosterKind.TrapGarlic, Folder = "cu_toi", Trigger = TrapTrigger.Area, Radius = BoosterTuning.GarlicRadius, Idle = "idle", Fire = "attack", Smoke = true },
            new TrapSpec { Kind = BoosterKind.TrapOctopus, Folder = "Bach_tuoc", Trigger = TrapTrigger.Step, Radius = BoosterTuning.TrapTriggerRadius, Idle = "idle", Fire = "attack" },
        };

        [MenuItem("CardboardCrew/Build Booster Assets")]
        public static void BuildAll()
        {
            PlaceholderArt.EnsureAll();
            BuildTraps();
            BuildSlotPrefabs();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        public static void BuildTraps()
        {
            var sprites = PlaceholderArt.EnsureAll();
            Directory.CreateDirectory(PrefabDir);
            var prefabs = DataAssetGenerator.CreateIfMissing<BoosterPrefabs>(PrefabsAssetPath, _ => { });

            foreach (var spec in Specs)
            {
                var def = DataAssetGenerator.CreateIfMissing<TrapDefinition>($"{TrapDataDir}/Trap_{spec.Folder}.asset", d => { });
                def.Kind = spec.Kind;
                def.Trigger = spec.Trigger;
                def.Radius = spec.Radius;
                def.StunSeconds = BoosterTuning.TrapStunSeconds;
                def.IdleAnim = spec.Idle;
                def.FireAnim = spec.Fire;
                def.SpawnsArrow = spec.Arrow;
                def.SmokeEffect = spec.Smoke;
                EditorUtility.SetDirty(def);

                var prefab = BuildTrapPrefab(spec, def, sprites["arrow_shot"], sprites["smoke"]);
                int i = prefabs.Traps.FindIndex(t => t.Kind == spec.Kind);
                var entry = new BoosterPrefabs.TrapEntry { Kind = spec.Kind, Prefab = prefab };
                if (i >= 0) prefabs.Traps[i] = entry; else prefabs.Traps.Add(entry);
            }
            EditorUtility.SetDirty(prefabs);
        }

        /// <summary>Bomb (Spine "Boom") and Food (sprite) prefabs, assigned into the BoosterPrefabs asset.</summary>
        public static void BuildSlotPrefabs()
        {
            var sprites = PlaceholderArt.EnsureAll();
            Directory.CreateDirectory(PrefabDir);
            var prefabs = DataAssetGenerator.CreateIfMissing<BoosterPrefabs>(PrefabsAssetPath, _ => { });

            var bomb = new GameObject("Bomb");
            bomb.AddComponent<Bomb>();
            var data = FindSkeletonData("Boom");
            var skeletonData = data.GetSkeletonData(true);
            foreach (var anim in new[] { "anim_1", "explosion" })
                if (skeletonData.FindAnimation(anim) == null)
                    Debug.LogWarning($"[BoosterAssetBuilder] Boom has no animation '{anim}'.");
            var skeleton = SkeletonAnimation.NewSkeletonAnimationGameObject(data);
            skeleton.name = "Body";
            skeleton.transform.SetParent(bomb.transform, false);
            skeleton.transform.rotation = Quaternion.Euler(CameraPitch, 0f, 0f);
            if (skeletonData.FindAnimation("anim_1") != null)
            {
                skeleton.AnimationName = "anim_1";
                skeleton.loop = true;
            }
            ScaleToHeight(skeleton, TrapHeight);
            skeleton.gameObject.AddComponent<Billboard>();
            prefabs.BombPrefab = PrefabUtility.SaveAsPrefabAsset(bomb, $"{PrefabDir}/Bomb.prefab");
            Object.DestroyImmediate(bomb);

            var food = new GameObject("Food");
            var foodComp = food.AddComponent<Food>();
            foodComp.Sprite = sprites["food"];
            var visual = new GameObject("Sprite");
            visual.transform.SetParent(food.transform, false);
            visual.transform.localPosition = Vector3.up * 0.3f;
            visual.AddComponent<SpriteRenderer>().sprite = sprites["food"];
            visual.AddComponent<Billboard>();
            prefabs.FoodPrefab = PrefabUtility.SaveAsPrefabAsset(food, $"{PrefabDir}/Food.prefab");
            Object.DestroyImmediate(food);

            EditorUtility.SetDirty(prefabs);
        }

        static GameObject BuildTrapPrefab(TrapSpec spec, TrapDefinition def, Sprite arrow, Sprite smoke)
        {
            var root = new GameObject("Trap_" + spec.Folder);
            var trap = root.AddComponent<Trap>();
            trap.Definition = def;
            trap.ArrowSprite = arrow;
            trap.SmokeSprite = smoke;

            var data = FindSkeletonData(spec.Folder);
            var skeletonData = data.GetSkeletonData(true);
            foreach (var anim in new[] { spec.Idle, spec.Fire })
                if (skeletonData.FindAnimation(anim) == null)
                    Debug.LogWarning($"[BoosterAssetBuilder] {spec.Folder} has no animation '{anim}'.");

            var skeleton = SkeletonAnimation.NewSkeletonAnimationGameObject(data);
            skeleton.name = "Body";
            skeleton.transform.SetParent(root.transform, false);
            skeleton.transform.rotation = Quaternion.Euler(CameraPitch, 0f, 0f);
            if (skeletonData.FindAnimation(spec.Idle) != null)
            {
                skeleton.AnimationName = spec.Idle;
                skeleton.loop = true;
            }
            ScaleToHeight(skeleton, TrapHeight);
            skeleton.gameObject.AddComponent<Billboard>();

            var path = $"{PrefabDir}/Trap_{spec.Folder}.prefab";
            var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return saved;
        }

        static void ScaleToHeight(SkeletonAnimation skeleton, float height)
        {
            skeleton.transform.localScale = Vector3.one;
            skeleton.Initialize(true);
            skeleton.LateUpdate();
            var filter = skeleton.GetComponent<MeshFilter>();
            var mesh = filter != null ? filter.sharedMesh : null;
            float h = mesh != null ? mesh.bounds.size.y : 0f;
            if (h > 0.001f) skeleton.transform.localScale = Vector3.one * (height / h);
            else Debug.LogWarning($"[BoosterAssetBuilder] Could not measure {skeleton.name}; keeping scale 1.");
        }

        static SkeletonDataAsset FindSkeletonData(string folder)
        {
            var guid = AssetDatabase.FindAssets("t:SkeletonDataAsset", new[] { "Assets/MyAsset/" + folder }).FirstOrDefault();
            var data = guid == null ? null : AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(AssetDatabase.GUIDToAssetPath(guid));
            if (data == null) throw new FileNotFoundException("No SkeletonDataAsset in Assets/MyAsset/" + folder);
            return data;
        }
    }
}
