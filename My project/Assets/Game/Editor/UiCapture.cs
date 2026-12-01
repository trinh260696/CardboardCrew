using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using CardboardCrew.Core;
using CardboardCrew.Game;
using Spine.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace CardboardCrew.EditorTools
{
    /// <summary>
    /// Screenshots of every reskinned screen in each language at 16:9 and 4:3 (run in batch mode WITH graphics, Editor closed):
    /// <c>-batchmode -projectPath . -executeMethod CardboardCrew.EditorTools.UiCapture.CaptureAll -quit</c>.
    /// A camera render skips Screen Space - Overlay canvases, so each shot opens the scene, switches its overlay canvases to
    /// Screen Space - Camera on the main camera, sets the UI state directly (popups open, ResultPanel.Show, HUD texts) and
    /// renders into a RenderTexture. Nothing is saved back to the scenes. Writes PNGs (downscaled to 1280 wide) to
    /// <see cref="OutDir"/>. Env var UI_CAPTURE_FILTER="win,lose" limits the shots by name.
    /// </summary>
    public static class UiCapture
    {
        public const string OutDir = "docs/superpowers/plans/ui-reskin-screens";
        const int OutWidth = 1280;

        static readonly string[] Languages = { "en", "vi" };
        static readonly Vector2Int[] Sizes = { new Vector2Int(1920, 1080), new Vector2Int(1440, 1080) };

        struct Shot
        {
            public string Name;
            public bool Level; // level scene (else menu)
            public Action Setup;
            public bool OnlyOnce; // language / aspect independent: en 16:9 only
        }

        public static void CaptureAll()
        {
            var filter = (Environment.GetEnvironmentVariable("UI_CAPTURE_FILTER") ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            Directory.CreateDirectory(OutDir);
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(FlowSceneBuilder.CatalogPath);
            int written = 0;
            foreach (var shot in Shots())
            {
                if (filter.Length > 0 && Array.IndexOf(filter, shot.Name) < 0) continue;
                foreach (var lang in Languages)
                foreach (var size in Sizes)
                {
                    if (shot.OnlyOnce && (lang != "en" || size.x != 1920)) continue;
                    ResetState(catalog, lang);
                    EditorSceneManager.OpenScene(shot.Level ? LevelSceneBuilder.ScenePath(1) : FlowSceneBuilder.MenuPath, OpenSceneMode.Single);
                    RefreshTexts();
                    shot.Setup();
                    var aspect = size.x * 3 == size.y * 4 ? "4x3" : "16x9";
                    var path = shot.OnlyOnce ? $"{OutDir}/{shot.Name}.png" : $"{OutDir}/{shot.Name}_{lang}_{aspect}.png";
                    Render(size, path);
                    written++;
                }
            }
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Debug.Log($"[UiCapture] wrote {written} screenshots to {OutDir}");
        }

        static IEnumerable<Shot> Shots()
        {
            yield return new Shot { Name = "menu", Setup = () => { } };
            yield return new Shot { Name = "level_select", Setup = () => Find<MenuController>().LevelSelect.Open() };
            yield return new Shot
            {
                Name = "settings_menu", Setup = () =>
                {
                    SaveService.Progress.MusicMuted = true;
                    Find<MenuController>().Settings.Open();
                }
            };
            yield return new Shot { Name = "hud", Level = true, Setup = () => Hud(false) };
            yield return new Shot { Name = "hud_warning", Level = true, Setup = () => Hud(true) };
            yield return new Shot { Name = "pause", Level = true, Setup = () => { Hud(false); Find<PauseMenu>().Panel.SetActive(true); } };
            yield return new Shot
            {
                Name = "pause_settings", Level = true, Setup = () =>
                {
                    Hud(false);
                    Find<PauseMenu>().Settings.Open(); // the pause panel hides while Settings is open
                }
            };
            yield return new Shot { Name = "win", Level = true, Setup = () => { Hud(false); Find<ResultPanel>().Show(true); } };
            yield return new Shot
            {
                Name = "win_last", Level = true, Setup = () =>
                {
                    Hud(false);
                    SetCurrentLevel(GameFlow.LevelCount - 1);
                    Find<ResultPanel>().Show(true);
                }
            };
            yield return new Shot { Name = "lose", Level = true, Setup = () => { Hud(false); Find<ResultPanel>().Show(false); } };
            yield return new Shot { Name = "tutorial_hand", Level = true, Setup = () => { Hud(false); Tutorial(false); } };
            yield return new Shot { Name = "tutorial_hand_touch", Level = true, OnlyOnce = true, Setup = () => { Hud(false); Tutorial(true); } };
            yield return new Shot { Name = "item_arrows", Level = true, OnlyOnce = true, Setup = ItemArrows };
        }

        static void ResetState(LevelCatalog catalog, string lang)
        {
            SaveService.ResetForTests();
            ActorRegistry.ResetAll();
            GameFlow.ResetForTests();
            GameFlow.Catalog = catalog;
            var p = SaveService.Progress; // in-memory only: nothing here calls SaveProgress
            p.HighestUnlockedLevel = 2; // levels 1-2 passed, level 3 current, the rest locked
            p.MusicMuted = false;
            p.SoundMuted = false;
            p.TutorialSeen = false;
            Loc.ResetForTests();
            Loc.Apply(lang);
        }

        static T Find<T>() where T : UnityEngine.Object => UnityEngine.Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);

        static void RefreshTexts()
        {
            foreach (var t in UnityEngine.Object.FindObjectsByType<LocalizedText>(FindObjectsInactive.Include, FindObjectsSortMode.None)) t.Refresh();
        }

        static void SetCurrentLevel(int index) =>
            typeof(GameFlow).GetProperty(nameof(GameFlow.CurrentLevel)).GetSetMethod(true).Invoke(null, new object[] { index });

        static void Invoke(object target, string method) =>
            target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Invoke(target, null);

        /// <summary>HUD in a mid-match state as Hud.Update / BoosterBar.Refresh would show it (desktop: no joystick, no tutorial).</summary>
        static void Hud(bool warning)
        {
            var hud = Find<Game.Hud>();
            hud.TimerText.text = warning ? "00:08" : "01:25";
            hud.WarningIcon.SetActive(warning);
            if (warning) hud.TimerText.color = hud.WarningColor;
            hud.ItemsText.text = Loc.Format(L.HudItems, 3, 12);
            hud.NpcText.text = Loc.Format(L.HudNpcs, 4);
            hud.HideButton.gameObject.SetActive(true);
            hud.Joystick.SetActive(false);

            var tut = Find<TutorialHand>();
            tut.Hand.gameObject.SetActive(false);
            if (tut.Hint != null) tut.Hint.gameObject.SetActive(false);

            var bar = Find<BoosterBar>();
            var kinds = BoosterCatalog.RewardedKinds;
            for (int i = 0; i < bar.Captions.Length && i < kinds.Count; i++)
            {
                int n = i < 3 ? i + 1 : 0; // first three in stock, the rest show the ad badge
                bar.Captions[i].text = BoosterBar.Name(kinds[i]) + (n > 0 ? "\n" + n : "");
                bar.AdIcons[i].SetActive(n == 0);
            }
            // Pickup slot: empty (dim) normally, holding a booster in the warning shot.
            bar.SlotCaption.text = warning ? BoosterBar.Name(kinds[0]) : string.Empty;
            bar.SlotImage.color = new Color(1f, 1f, 1f, warning ? 1f : 0.35f);
        }

        /// <summary>Runs the real TutorialHand placement (Awake + one Update) for level 1, first time.</summary>
        static void Tutorial(bool touch)
        {
            var tut = Find<TutorialHand>();
            if (touch) tut.Joystick.SetActive(true);
            Invoke(tut, "Awake");
            Invoke(tut, "Update"); // samples the start position
            Invoke(tut, "Update"); // places the hand
        }

        /// <summary>Map reveal booster: the real ItemPointers arrows around the player, camera pulled back to show them.</summary>
        static void ItemArrows()
        {
            Hud(false);
            foreach (var c in UnityEngine.Object.FindObjectsByType<Collectible>(FindObjectsSortMode.None)) ActorRegistry.Items.Add(c);
            var player = GameObject.Find("Player");
            var pointers = player.GetComponent<ItemPointers>();
            pointers.Show(10f);
            var cam = Camera.main;
            cam.transform.position = player.transform.position + new Vector3(0f, 9f, -6f);
            cam.transform.LookAt(player.transform.position);
        }

        static void Render(Vector2Int size, string path)
        {
            foreach (var s in UnityEngine.Object.FindObjectsByType<SkeletonAnimation>(FindObjectsSortMode.None))
            {
                s.Initialize(true);
                s.LateUpdate();
            }
            var cam = Camera.main;
            var rt = new RenderTexture(size.x, size.y, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.nearClipPlane = 0.3f;
            // Same scale the CanvasScaler computes for 1920x1080 reference, match 0.5 (log-average of the two ratios).
            float scale = Mathf.Pow(2f, Mathf.Lerp(Mathf.Log(size.x / 1920f, 2f), Mathf.Log(size.y / 1080f, 2f), 0.5f));
            foreach (var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                var scaler = canvas.GetComponent<CanvasScaler>();
                if (scaler != null) scaler.enabled = false;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 1f;
                canvas.scaleFactor = scale;
            }
            Canvas.ForceUpdateCanvases();
            foreach (var layout in UnityEngine.Object.FindObjectsByType<LayoutGroup>(FindObjectsSortMode.None))
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)layout.transform);
            Canvas.ForceUpdateCanvases();
            cam.Render();

            // Downscale to OutWidth for a modest file size.
            int outH = Mathf.RoundToInt(OutWidth * (float)size.y / size.x);
            var small = new RenderTexture(OutWidth, outH, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(rt, small);
            RenderTexture.active = small;
            var tex = new Texture2D(OutWidth, outH, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, OutWidth, outH), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(tex);
            rt.Release();
            small.Release();
            Debug.Log("[UiCapture] wrote " + path);
        }
    }
}
