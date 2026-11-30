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
            menu.PlayButton = LevelSceneKit.Localize(LevelSceneKit.ButtonWidget(t, "PlayButton", font, "", new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(420, 130)), L.MenuPlay);

            var grid = LevelSceneKit.Panel(t, "LevelGrid", new Color(0, 0, 0, 0.25f), new Vector2(0.5f, 0.5f), new Vector2(0, -120), new Vector2(900, 320));
            var layout = grid.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(150, 110);
            layout.spacing = new Vector2(20, 20);
            layout.padding = new RectOffset(20, 20, 20, 20);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount; // 10 levels as 5 x 2
            layout.constraintCount = 5;
            menu.LevelGrid = (RectTransform)grid.transform;

            var template = LevelSceneKit.ButtonWidget(grid.transform, "LevelButtonTemplate", font, "1", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150, 110));
            // Padlock badge in the corner; MenuController shows it only on locked levels.
            var lockIcon = LevelSceneKit.Panel(template.transform, "Lock", Color.white, new Vector2(1f, 1f), new Vector2(-28, -28), new Vector2(52, 52));
            var lockImage = lockIcon.GetComponent<Image>();
            lockImage.sprite = PlaceholderArt.EnsureAll()["lock_icon"];
            lockImage.preserveAspect = true;
            lockImage.raycastTarget = false;
            lockIcon.SetActive(false);
            template.gameObject.SetActive(false);
            menu.LevelButtonTemplate = template;

            menu.SoundButton = LevelSceneKit.ButtonWidget(t, "SoundButton", font, LevelSceneKit.English(L.MenuSoundOn), new Vector2(0.5f, 0f), new Vector2(0, 110), new Vector2(480, 110));
            menu.SoundLabel = menu.SoundButton.GetComponentInChildren<Text>();
            menu.SoundLabel.rectTransform.sizeDelta = new Vector2(460, 80);

            // Language switch (top-right): cycles through the shipped languages, labelled with the current one's own name.
            menu.LanguageButton = LevelSceneKit.ButtonWidget(t, "LanguageButton", font, LevelSceneKit.English(L.LanguageName), new Vector2(1f, 1f), new Vector2(-200, -80), new Vector2(320, 100));
            menu.LanguageLabel = menu.LanguageButton.GetComponentInChildren<Text>();
            menu.LanguageLabel.rectTransform.sizeDelta = new Vector2(300, 80);

            EditorSceneManager.SaveScene(scene, MenuPath);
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
