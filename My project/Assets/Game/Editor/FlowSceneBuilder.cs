using System.Collections.Generic;
using System.IO;
using System.Linq;
using CardboardCrew.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace CardboardCrew.EditorTools
{
    /// <summary>Builds the Boot and Menu scenes and the level catalog, and puts Boot, Menu, Level01..Level10 first in Build Settings.</summary>
    public static class FlowSceneBuilder
    {
        public const string BootPath = "Assets/Game/Scenes/Boot.unity";
        public const string MenuPath = "Assets/Game/Scenes/Menu.unity";
        public const string CatalogPath = "Assets/Game/Data/Levels/LevelCatalog.asset";

        [MenuItem("CardboardCrew/Build Flow Scenes")]
        public static void Build()
        {
            var catalog = EnsureCatalog();
            Directory.CreateDirectory("Assets/Game/Scenes");
            BuildBoot(catalog);
            BuildMenu(catalog);
            SetBuildOrder();
            AssetDatabase.SaveAssets();
            Debug.Log("[FlowSceneBuilder] Built Boot and Menu");
        }

        static LevelCatalog EnsureCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<LevelCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            catalog.Levels = new List<LevelCatalog.Entry>();
            for (int n = 1; n <= LevelBlueprints.All.Count; n++)
            {
                var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(LevelSceneBuilder.LevelPath(n));
                if (level == null) throw new FileNotFoundException("Run LevelSceneBuilder.BuildAll first: " + LevelSceneBuilder.LevelPath(n));
                catalog.Levels.Add(new LevelCatalog.Entry { SceneName = LevelSceneBuilder.SceneName(n), Level = level });
            }
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            return catalog;
        }

        static GameObject NewCanvas(string name, Font font)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return go;
        }

        static void AddCameraAndEvents()
        {
            var cam = new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.45f, 0.65f, 0.85f);
            cam.gameObject.AddComponent<AudioListener>();
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        static void BuildBoot(LevelCatalog catalog)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var font = LevelSceneKit.UiFont();
            AddCameraAndEvents();
            var canvas = NewCanvas("Canvas", font);
            LevelSceneKit.Localize(LevelSceneKit.Label(canvas.transform, "Loading", font, 64, new Vector2(0.5f, 0.5f), Vector2.zero, ""), L.Loading);
            new GameObject("Boot").AddComponent<BootController>().Catalog = catalog;
            EditorSceneManager.SaveScene(scene, BootPath);
        }

        static void BuildMenu(LevelCatalog catalog)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var font = LevelSceneKit.UiFont();
            AddCameraAndEvents();
            var canvas = NewCanvas("Canvas", font);
            var t = canvas.transform;
            var menu = canvas.AddComponent<MenuController>();
            menu.Catalog = catalog;

            LevelSceneKit.Label(t, "Title", font, 110, new Vector2(0.5f, 1f), new Vector2(0, -150), "Cardboard Crew");
            menu.PlayButton = LevelSceneKit.Localize(LevelSceneKit.ButtonWidget(t, "PlayButton", font, "", new Vector2(0.5f, 0.5f), new Vector2(0, 80), new Vector2(420, 130), UiSkin.Get(UiSkin.BtnGreen)), L.MenuPlay);
            menu.LevelsButton = LevelSceneKit.Localize(LevelSceneKit.ButtonWidget(t, "LevelsButton", font, "", new Vector2(0.5f, 0.5f), new Vector2(0, -90), new Vector2(420, 130), UiSkin.Get(UiSkin.BtnBlue)), L.MenuLevels);
            menu.SettingsButton = UiKit.IconButton(t, "SettingsButton", UiSkin.Get(UiSkin.Setting), new Vector2(1f, 1f), new Vector2(-90, -90), 120f);

            menu.LevelSelect = BuildLevelSelectPopup(t, font);
            menu.Settings = LevelSceneKit.BuildSettingsPopup(t, font);

            LevelSceneKit.AudioInstaller(AudioEvent.MusicMenu);

            EditorSceneManager.SaveScene(scene, MenuPath);
        }

        static LevelSelectPopup BuildLevelSelectPopup(Transform parent, Font font)
        {
            var parts = UiKit.Popup(parent, "LevelSelectPopup", font, L.LevelsTitle, new Vector2(1000, 620), true);
            var popup = parts.Root.AddComponent<LevelSelectPopup>();
            popup.Root = parts.Root;
            popup.CloseButton = parts.Close;
            popup.Locked = UiSkin.Get(UiSkin.LevelLocked);
            popup.Passed = UiSkin.Get(UiSkin.LevelPassed);
            popup.Current = UiSkin.Get(UiSkin.LevelSelected);

            var grid = LevelSceneKit.Panel(parts.Body, "Grid", Color.clear, new Vector2(0.5f, 0.5f), new Vector2(0, -30), new Vector2(900, 380));
            grid.GetComponent<Image>().raycastTarget = false;
            var layout = grid.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(150, 155);
            layout.spacing = new Vector2(30, 30);
            layout.padding = new RectOffset(15, 15, 15, 15);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount; // 10 levels as 5 x 2
            layout.constraintCount = 5;
            popup.Grid = (RectTransform)grid.transform;

            var template = UiKit.IconButton(grid.transform, "CellTemplate", popup.Current, new Vector2(0.5f, 0.5f), Vector2.zero, 155f);
            LevelSceneKit.Label(template.transform, "Label", font, 56, new Vector2(0.5f, 0.5f), Vector2.zero, "1");
            template.gameObject.SetActive(false);
            popup.CellTemplate = template;
            parts.Root.SetActive(false);
            return popup;
        }

        static void SetBuildOrder()
        {
            var first = new[] { BootPath, MenuPath }
                .Concat(Enumerable.Range(1, LevelBlueprints.All.Count).Select(LevelSceneBuilder.ScenePath)).ToArray();
            // Only the flow scenes ship; any other scene stays listed but disabled.
            var rest = EditorBuildSettings.scenes.Where(s => !first.Contains(s.path)).Select(s => new EditorBuildSettingsScene(s.path, false));
            var all = first.Select(p => new EditorBuildSettingsScene(p, true)).Concat(rest);
            EditorBuildSettings.scenes = all.ToArray();
        }
    }
}
