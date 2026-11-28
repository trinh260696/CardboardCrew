using System.Collections.Generic;
using System.IO;
using System.Linq;
using CardboardCrew.Core;
using CardboardCrew.Game;
using Spine.Unity;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace CardboardCrew.EditorTools
{
    /// <summary>
    /// Builds the playable sandbox level (Plan 1, Task 10): greybox map, NavMesh, Spine characters as prefabs,
    /// hiding spots, items, camera and HUD. Re-running rebuilds the scene and prefabs from scratch.
    /// </summary>
    public static class SandboxSceneBuilder
    {
        public const string ScenePath = "Assets/Game/Scenes/Sandbox.unity";
        public const string PrefabDir = "Assets/Game/Prefabs";
        public const string LevelPath = "Assets/Game/Data/Levels/Sandbox.asset";
        public const string MaterialDir = "Assets/Game/Art/Materials";
        public const int WallsLayer = MonsterController.DefaultWallsLayer;

        const float CameraPitch = 52f;
        const float MapHalf = 12f;

        [MenuItem("CardboardCrew/Build Sandbox Scene")]
        public static void Build()
        {
            DataAssetGenerator.GenerateAll();
            EnsureWallsLayer();
            var sprites = PlaceholderArt.EnsureAll();
            BoosterAssetBuilder.BuildAll();
            var boosterPrefabs = AssetDatabase.LoadAssetAtPath<BoosterPrefabs>(BoosterAssetBuilder.PrefabsAssetPath);
            var spriteMat = SpriteMaterial();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Static world first: the NavMesh must be baked before characters (their meshes would be collected).
            var light = new GameObject("Sun").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(MapHalf * 2f / 10f, 1f, MapHalf * 2f / 10f);
            ground.GetComponent<Renderer>().sharedMaterial = LitMaterial("Ground", new Color(0.55f, 0.75f, 0.4f));

            var wallMat = LitMaterial("Wall", new Color(0.55f, 0.42f, 0.3f));
            var walls = new GameObject("Walls");
            Wall(walls, wallMat, new Vector3(0, 0.75f, MapHalf), new Vector3(MapHalf * 2, 1.5f, 0.5f));
            Wall(walls, wallMat, new Vector3(0, 0.75f, -MapHalf), new Vector3(MapHalf * 2, 1.5f, 0.5f));
            Wall(walls, wallMat, new Vector3(MapHalf, 0.75f, 0), new Vector3(0.5f, 1.5f, MapHalf * 2));
            Wall(walls, wallMat, new Vector3(-MapHalf, 0.75f, 0), new Vector3(0.5f, 1.5f, MapHalf * 2));
            Wall(walls, wallMat, new Vector3(-6, 0.75f, 2), new Vector3(4, 1.5f, 0.6f));
            Wall(walls, wallMat, new Vector3(6, 0.75f, 2), new Vector3(4, 1.5f, 0.6f));
            Wall(walls, wallMat, new Vector3(0, 0.75f, 5), new Vector3(0.6f, 1.5f, 4));
            Wall(walls, wallMat, new Vector3(-7, 0.75f, -4), new Vector3(0.6f, 1.5f, 4));
            Wall(walls, wallMat, new Vector3(7, 0.75f, -4), new Vector3(0.6f, 1.5f, 4));
            Wall(walls, wallMat, new Vector3(0, 0.75f, -3), new Vector3(3, 1.5f, 0.6f));

            var surface = ground.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var navPath = "Assets/Game/Scenes/Sandbox_NavMesh.asset";
            AssetDatabase.DeleteAsset(navPath);
            AssetDatabase.CreateAsset(surface.navMeshData, navPath);

            // Hiding spots and items.
            var spots = new GameObject("HidingSpots");
            Spot(spots, "Bush", sprites["bush"], spriteMat, new Vector3(-9, 0, 8), 1.6f);
            Spot(spots, "Crate", sprites["crate"], spriteMat, new Vector3(9, 0, 8), 1.4f);
            Spot(spots, "Well", sprites["well"], spriteMat, new Vector3(-3, 0, -6), 1.5f);
            Spot(spots, "Wardrobe", sprites["wardrobe"], spriteMat, new Vector3(4, 0, -1), 1.8f);

            var items = new GameObject("Items");
            var itemSpots = new[]
            {
                new Vector3(-10, 0, 10), new Vector3(-4, 0, 9), new Vector3(3, 0, 10), new Vector3(10, 0, 10),
                new Vector3(-10, 0, 4), new Vector3(-3, 0, 4), new Vector3(3, 0, 3), new Vector3(10, 0, 4),
                new Vector3(-9, 0, -2), new Vector3(-4, 0, -1), new Vector3(9, 0, -2), new Vector3(-10, 0, -10),
                new Vector3(5, 0, -8), new Vector3(10, 0, -10),
            };
            foreach (var pos in itemSpots) Item(items, sprites["item"], spriteMat, pos);

            // Level rules.
            var mid = AssetDatabase.LoadAssetAtPath<NpcSkillProfile>($"{DataAssetGenerator.DataRoot}/Npc/NpcSkill_Mid.asset");
            var level = DataAssetGenerator.CreateIfMissing<LevelDefinition>(LevelPath, l =>
            {
                l.TimeLimitSeconds = 120f;
                l.TargetItems = 12;
                l.NpcSkill = mid;
            });
            new GameObject("Audio").AddComponent<AudioInstaller>().Catalog = AssetDatabase.LoadAssetAtPath<AudioCatalog>(AudioCatalogBuilder.CatalogPath);
            var match = new GameObject("Match").AddComponent<MatchController>();
            match.Level = level;

            // Characters (prefabs rebuilt each run).
            Directory.CreateDirectory(PrefabDir);
            var player = Place(PlayerPrefab(sprites, spriteMat, boosterPrefabs), new Vector3(0, 0, -9));
            var npcFolders = new[] { "Char_2", "Char_3", "Char_4", "Char_5" };
            var npcSpawns = new[] { new Vector3(-2, 0, -9), new Vector3(2, 0, -9), new Vector3(-4, 0, -8), new Vector3(4, 0, -8) };
            for (int i = 0; i < npcFolders.Length; i++)
            {
                var npc = Place(NpcPrefab(npcFolders[i], sprites["box"], spriteMat, mid), npcSpawns[i]);
                npc.GetComponent<NpcController>().Skill = level.NpcSkill;
            }

            var routes = new GameObject("PatrolRoutes");
            Monster("Enemy_2", 0, routes, sprites["stars"], new[] { new Vector3(-9, 0, 6), new Vector3(-3, 0, 7), new Vector3(-3, 0, 0), new Vector3(-9, 0, 0) });
            Monster("Enemy_4", 1, routes, sprites["stars"], new[] { new Vector3(9, 0, 6), new Vector3(3, 0, 7), new Vector3(3, 0, 0), new Vector3(9, 0, 0) });
            Monster("Shark", 2, routes, sprites["stars"], new[] { new Vector3(-8, 0, -7), new Vector3(-2, 0, -10), new Vector3(8, 0, -10), new Vector3(9, 0, -6) });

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
                Place(prefab, pos).transform.SetParent(pickups.transform);
            }

            // Camera, input, HUD.
            var cam = new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.fieldOfView = 40f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.45f, 0.65f, 0.85f);
            var follow = cam.gameObject.AddComponent<CameraFollow>();
            follow.Target = player.transform;
            cam.transform.position = player.transform.position + follow.Offset;
            cam.transform.LookAt(player.transform.position);
            cam.gameObject.AddComponent<AudioListener>();

            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
            BuildHud();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuild(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[SandboxSceneBuilder] Built " + ScenePath);
        }

        // ---- world pieces --------------------------------------------------------------------------------------

        static void Wall(GameObject parent, Material mat, Vector3 center, Vector3 size)
        {
            var w = GameObject.CreatePrimitive(PrimitiveType.Cube);
            w.name = "Wall";
            w.layer = WallsLayer;
            w.transform.SetParent(parent.transform);
            w.transform.position = center;
            w.transform.localScale = size;
            w.GetComponent<Renderer>().sharedMaterial = mat;
            w.isStatic = true;
        }

        static void Spot(GameObject parent, string name, Sprite sprite, Material mat, Vector3 pos, float size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform);
            go.transform.position = pos;
            go.AddComponent<HidingSpot>();
            Billboarded(go.transform, "Visual", sprite, mat, size);
        }

        static void Item(GameObject parent, Sprite sprite, Material mat, Vector3 pos)
        {
            var go = new GameObject("Item");
            go.transform.SetParent(parent.transform);
            go.transform.position = pos;
            go.AddComponent<Collectible>();
            var v = Billboarded(go.transform, "Visual", sprite, mat, 0.6f);
            v.transform.localPosition = new Vector3(0, 0.5f, 0);
        }

        static GameObject Billboarded(Transform parent, string name, Sprite sprite, Material mat, float size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0, size * 0.5f, 0);
            go.transform.rotation = Quaternion.Euler(CameraPitch, 0f, 0f);
            go.transform.localScale = Vector3.one * size;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            if (mat != null) sr.sharedMaterial = mat;
            go.AddComponent<Billboard>();
            return go;
        }

        // ---- characters ----------------------------------------------------------------------------------------

        static GameObject PlayerPrefab(Dictionary<string, Sprite> sprites, Material mat, BoosterPrefabs boosterPrefabs)
        {
            var root = CharacterRoot("Player", "char_1", 1.6f, sprites["box"], mat, TargetKind.Player);
            root.AddComponent<PlayerController>();
            root.AddComponent<BoosterController>().Prefabs = boosterPrefabs;
            root.AddComponent<SpeedBoost>().WindSprite = sprites["wind"];
            root.AddComponent<ItemPointers>().ArrowSprite = sprites["arrow"];
            root.AddComponent<TurtleRide>();
            root.GetComponent<NavMeshAgent>().speed = PlayerController.BaseSpeed;
            return SavePrefab(root, "Player");
        }

        static GameObject NpcPrefab(string folder, Sprite box, Material mat, NpcSkillProfile skill)
        {
            var root = CharacterRoot("Npc_" + folder, folder, 1.5f, box, mat, TargetKind.Npc);
            root.AddComponent<NpcController>().Skill = skill;
            return SavePrefab(root, "Npc_" + folder);
        }

        static void Monster(string folder, int tierLevel, GameObject routesParent, Sprite stars, Vector3[] waypoints)
        {
            var tier = AssetDatabase.LoadAssetAtPath<MonsterTierProfile>($"{DataAssetGenerator.DataRoot}/Tiers/Tier{tierLevel}.asset");
            var root = CharacterRoot("Monster_" + folder, folder, 1.8f, null, null, null);
            var mc = root.AddComponent<MonsterController>();
            mc.Tier = tier;
            root.GetComponent<NavMeshAgent>().speed = tier.Data.MoveSpeed;
            root.AddComponent<StunVisual>().StarsSprite = stars;
            var prefab = SavePrefab(root, "Monster_" + folder);

            var route = new GameObject("Route_" + folder).AddComponent<PatrolRoute>();
            route.transform.SetParent(routesParent.transform);
            route.Points = waypoints.Select((p, i) =>
            {
                var t = new GameObject("P" + i).transform;
                t.SetParent(route.transform);
                t.position = p;
                return t;
            }).ToArray();

            var instance = Place(prefab, waypoints[0]);
            var controller = instance.GetComponent<MonsterController>();
            controller.Route = route;
            controller.Tier = tier;
        }

        static GameObject CharacterRoot(string name, string folder, float height, Sprite box, Material mat, TargetKind? kind)
        {
            var root = new GameObject(name);
            var agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.5f;
            agent.height = height;
            agent.angularSpeed = 0f;
            agent.acceleration = 30f;

            var data = FindSkeletonData(folder);
            var skeleton = SkeletonAnimation.NewSkeletonAnimationGameObject(data);
            skeleton.name = "Body";
            skeleton.transform.SetParent(root.transform, false);
            skeleton.transform.rotation = Quaternion.Euler(CameraPitch, 0f, 0f);
            if (data.GetSkeletonData(true).FindAnimation("idle") != null)
            {
                skeleton.AnimationName = "idle";
                skeleton.loop = true;
            }
            ScaleToHeight(skeleton, height);
            skeleton.gameObject.AddComponent<Billboard>();
            root.AddComponent<CharacterVoice>().Folder = folder;
            var animator = skeleton.gameObject.AddComponent<CharacterAnimator>();
            animator.Profile = AssetDatabase.LoadAssetAtPath<AnimationProfile>($"{DataAssetGenerator.DataRoot}/Animation/Anim_{folder}.asset");

            if (kind.HasValue)
            {
                var body = root.AddComponent<Hideable>();
                body.Kind = kind.Value;
                body.BodyVisual = skeleton.gameObject;
                var boxGo = Billboarded(root.transform, "Box", box, mat, 1.2f);
                boxGo.SetActive(false);
                body.BoxVisual = boxGo;
            }
            return root;
        }

        static void ScaleToHeight(SkeletonAnimation skeleton, float height)
        {
            skeleton.transform.localScale = Vector3.one;
            skeleton.Initialize(true);
            skeleton.LateUpdate();
            // Local mesh bounds are in skeleton space, so the camera-facing rotation does not affect the height.
            var filter = skeleton.GetComponent<MeshFilter>();
            var mesh = filter != null ? filter.sharedMesh : null;
            float h = mesh != null ? mesh.bounds.size.y : 0f;
            if (h > 0.001f) skeleton.transform.localScale = Vector3.one * (height / h);
            else Debug.LogWarning($"[SandboxSceneBuilder] Could not measure {skeleton.name}; keeping scale 1.");
        }

        static SkeletonDataAsset FindSkeletonData(string folder)
        {
            var guid = AssetDatabase.FindAssets("t:SkeletonDataAsset", new[] { "Assets/MyAsset/" + folder }).FirstOrDefault();
            var data = guid == null ? null : AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(AssetDatabase.GUIDToAssetPath(guid));
            if (data == null) throw new FileNotFoundException("No SkeletonDataAsset in Assets/MyAsset/" + folder);
            return data;
        }

        static GameObject SavePrefab(GameObject root, string name)
        {
            var path = $"{PrefabDir}/{name}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        static GameObject Place(GameObject prefab, Vector3 position)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.position = position;
            return go;
        }

        // ---- HUD ----------------------------------------------------------------------------------------------

        static void BuildHud()
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvasGo = new GameObject("HUD");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            var hud = canvasGo.AddComponent<Hud>();

            hud.TimerText = Label(canvasGo.transform, "Timer", font, 64, new Vector2(0.5f, 1f), new Vector2(0, -60), "02:00");
            hud.ItemsText = Label(canvasGo.transform, "Items", font, 40, new Vector2(0f, 1f), new Vector2(220, -50), "Vật phẩm 0/12");
            hud.NpcText = Label(canvasGo.transform, "Npcs", font, 40, new Vector2(0f, 1f), new Vector2(220, -105), "NPC còn: 4");

            hud.BoxButton = ButtonWidget(canvasGo.transform, "BoxButton", font, "Hộp giấy", new Vector2(1f, 0f), new Vector2(-170, 150), new Vector2(240, 120));
            hud.HideButton = ButtonWidget(canvasGo.transform, "HideButton", font, "Nấp", new Vector2(1f, 0f), new Vector2(-170, 300), new Vector2(240, 110));

            var stickBase = Panel(canvasGo.transform, "Joystick", new Color(1, 1, 1, 0.15f), new Vector2(0f, 0f), new Vector2(200, 200), new Vector2(260, 260));
            var knob = Panel(stickBase.transform, "Knob", new Color(1, 1, 1, 0.55f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(110, 110));
            var stick = knob.AddComponent<OnScreenStick>();
            stick.controlPath = GameControls.StickPath;
            stick.movementRange = 80f;
            hud.Joystick = stickBase;

            BuildBoosterBar(canvasGo.transform, font);
            BuildPauseAndResult(canvasGo, font);
        }

        static void BuildPauseAndResult(GameObject canvasGo, Font font)
        {
            var t = canvasGo.transform;
            var pause = canvasGo.AddComponent<PauseMenu>();
            pause.PauseButton = ButtonWidget(t, "PauseButton", font, "II", new Vector2(1f, 1f), new Vector2(-90, -80), new Vector2(110, 100));
            // Full-screen so its Image swallows every click behind the pause dialog (booster bar, Box / Hide buttons).
            var panel = Panel(t, "PausePanel", new Color(0, 0, 0, 0.7f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700, 500));
            var panelRt = (RectTransform)panel.transform;
            panelRt.anchorMin = Vector2.zero;
            panelRt.anchorMax = Vector2.one;
            panelRt.offsetMin = panelRt.offsetMax = Vector2.zero;
            Label(panel.transform, "Title", font, 80, new Vector2(0.5f, 0.5f), new Vector2(0, 150), "TẠM DỪNG");
            pause.ResumeButton = ButtonWidget(panel.transform, "Resume", font, "Tiếp tục", new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(360, 110));
            pause.MenuButton = ButtonWidget(panel.transform, "Menu", font, "Về menu", new Vector2(0.5f, 0.5f), new Vector2(0, -130), new Vector2(360, 110));
            pause.Panel = panel;
            panel.SetActive(false);

            var result = canvasGo.AddComponent<ResultPanel>();
            var end = Panel(t, "ResultPanel", new Color(0, 0, 0, 0.7f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800, 560));
            result.Title = Label(end.transform, "Title", font, 90, new Vector2(0.5f, 0.5f), new Vector2(0, 180), "THẮNG!");
            result.NextButton = ButtonWidget(end.transform, "Next", font, "Tiếp", new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(360, 110));
            result.RetryButton = ButtonWidget(end.transform, "Retry", font, "Chơi lại", new Vector2(0.5f, 0.5f), new Vector2(0, -90), new Vector2(360, 110));
            result.MenuButton = ButtonWidget(end.transform, "Menu", font, "Menu", new Vector2(0.5f, 0.5f), new Vector2(0, -220), new Vector2(360, 110));
            result.Panel = end;
            end.SetActive(false);
        }

        static void BuildBoosterBar(Transform parent, Font font)
        {
            var barGo = new GameObject("BoosterBar", typeof(RectTransform));
            barGo.transform.SetParent(parent, false);
            var rt = (RectTransform)barGo.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0, 20);
            // Narrow enough to sit between the joystick (right edge x=330) and the Box/Hide buttons (left edge x=1630) at 1920x1080.
            const float w = 130f, gap = 6f;
            int count = BoosterCatalog.RewardedKinds.Count;
            rt.sizeDelta = new Vector2((count + 1) * w + count * gap, 120);
            var bar = barGo.AddComponent<BoosterBar>();
            bar.Buttons = new Button[count];
            bar.Captions = new Text[count];
            for (int i = 0; i < count; i++)
            {
                var b = ButtonWidget(barGo.transform, "Booster_" + BoosterCatalog.RewardedKinds[i], font, BoosterBar.Labels[i], new Vector2(0f, 0.5f),
                    new Vector2(w * 0.5f + i * (w + gap), 0), new Vector2(w, 110));
                var label = b.GetComponentInChildren<Text>();
                label.fontSize = 26;
                label.rectTransform.sizeDelta = new Vector2(w, 100);
                bar.Buttons[i] = b;
                bar.Captions[i] = label;
            }
            var slot = ButtonWidget(barGo.transform, "PickupSlot", font, "", new Vector2(0f, 0.5f),
                new Vector2(w * 0.5f + count * (w + gap), 0), new Vector2(w, 110));
            var slotLabel = slot.GetComponentInChildren<Text>();
            slotLabel.fontSize = 26;
            slotLabel.rectTransform.sizeDelta = new Vector2(w, 100);
            bar.SlotButton = slot;
            bar.SlotCaption = slotLabel;
            bar.SlotImage = slot.GetComponent<Image>();
            bar.SlotImage.color = new Color(1f, 1f, 1f, 0.35f);
        }

        internal static Text Label(Transform parent, string name, Font font, int size, Vector2 anchor, Vector2 pos, string text)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(500, size * 1.4f);
            var t = go.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = Color.white;
            t.text = text;
            go.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.8f);
            return t;
        }

        internal static GameObject Panel(Transform parent, string name, Color color, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            go.AddComponent<Image>().color = color;
            return go;
        }

        internal static Button ButtonWidget(Transform parent, string name, Font font, string caption, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var go = Panel(parent, name, Color.white, anchor, pos, size);
            var b = go.AddComponent<Button>();
            var label = Label(go.transform, "Label", font, 40, new Vector2(0.5f, 0.5f), Vector2.zero, caption);
            label.color = new Color(0.2f, 0.15f, 0.1f);
            Object.DestroyImmediate(label.GetComponent<Outline>());
            return b;
        }

        // ---- project plumbing -----------------------------------------------------------------------------------

        static Material LitMaterial(string name, Color color)
        {
            Directory.CreateDirectory(MaterialDir);
            var path = $"{MaterialDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        static Material SpriteMaterial()
        {
            Directory.CreateDirectory(MaterialDir);
            var path = $"{MaterialDir}/SpriteUnlit.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        static void EnsureWallsLayer()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            var slot = layers.GetArrayElementAtIndex(WallsLayer);
            if (slot.stringValue != "Walls")
            {
                slot.stringValue = "Walls";
                tagManager.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static void AddSceneToBuild(string path)
        {
            // Keep the existing position (Boot, Menu, Sandbox order is owned by FlowSceneBuilder).
            if (EditorBuildSettings.scenes.Any(s => s.path == path)) return;
            var scenes = EditorBuildSettings.scenes.ToList();
            scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
