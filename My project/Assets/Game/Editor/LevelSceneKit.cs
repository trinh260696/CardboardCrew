using System.Collections.Generic;
using System.IO;
using System.Linq;
using CardboardCrew.Core;
using CardboardCrew.Game;
using Spine.Unity;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace CardboardCrew.EditorTools
{
    /// <summary>
    /// Reusable scene-building blocks shared by every level builder (walls, hiding spots, items, Spine characters as
    /// prefabs, HUD, camera, NavMesh bake, build-settings helper). Extracted unchanged from the sandbox builder.
    /// </summary>
    public static class LevelSceneKit
    {
        public const string PrefabDir = "Assets/Game/Prefabs";
        public const string MaterialDir = "Assets/Game/Art/Materials";
        public const int WallsLayer = MonsterController.DefaultWallsLayer;
        public const float CameraPitch = 52f;

        // ---- world pieces --------------------------------------------------------------------------------------

        public static void Wall(GameObject parent, Material mat, Vector3 center, Vector3 size)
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

        public static void Spot(GameObject parent, string name, Sprite sprite, Material mat, Vector3 pos, float size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform);
            go.transform.position = pos;
            go.AddComponent<HidingSpot>();
            Billboarded(go.transform, "Visual", sprite, mat, size);
        }

        public static void Item(GameObject parent, Sprite sprite, Material mat, Vector3 pos)
        {
            var go = new GameObject("Item");
            go.transform.SetParent(parent.transform);
            go.transform.position = pos;
            go.AddComponent<Collectible>();
            var v = Billboarded(go.transform, "Visual", sprite, mat, 0.6f);
            v.transform.localPosition = new Vector3(0, 0.5f, 0);
        }

        public static GameObject Billboarded(Transform parent, string name, Sprite sprite, Material mat, float size, bool upright = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0, size * 0.5f, 0);
            go.transform.rotation = upright ? Quaternion.identity : Quaternion.Euler(CameraPitch, 0f, 0f);
            go.transform.localScale = Vector3.one * size;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            if (mat != null) sr.sharedMaterial = mat;
            go.AddComponent<Billboard>().Upright = upright;
            return go;
        }

        // ---- characters ----------------------------------------------------------------------------------------

        public static GameObject PlayerPrefab(Dictionary<string, Sprite> sprites, Material mat, BoosterPrefabs boosterPrefabs)
        {
            var root = CharacterRoot("Player", "char_1", CharacterSizes.PlayerHeight, sprites["box"], mat, TargetKind.Player);
            root.AddComponent<PlayerController>();
            root.AddComponent<BoosterController>().Prefabs = boosterPrefabs;
            root.AddComponent<SpeedBoost>().WindSprite = sprites["wind"];
            root.AddComponent<ItemPointers>().ArrowSprite = UiSkin.Get(UiSkin.Arrow);
            root.AddComponent<TurtleRide>();
            root.GetComponent<NavMeshAgent>().speed = PlayerController.BaseSpeed;
            return SavePrefab(root, "Player");
        }

        public static GameObject NpcPrefab(string folder, Sprite box, Material mat, NpcSkillProfile skill)
        {
            var root = CharacterRoot("Npc_" + folder, folder, CharacterSizes.NpcHeight, box, mat, TargetKind.Npc);
            root.AddComponent<NpcController>().Skill = skill;
            return SavePrefab(root, "Npc_" + folder);
        }

        public static void Monster(string folder, int tierLevel, GameObject routesParent, Sprite stars, Vector3[] waypoints)
        {
            var tier = AssetDatabase.LoadAssetAtPath<MonsterTierProfile>($"{DataAssetGenerator.DataRoot}/Tiers/Tier{tierLevel}.asset");
            var root = CharacterRoot("Monster_" + folder, folder, CharacterSizes.MonsterHeight, null, null, null);
            var mc = root.AddComponent<MonsterController>();
            // The shared prefab carries no tier: each scene instance overrides it (recorded), so rebuilding another level can never change it.
            mc.Tier = null;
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
            PrefabUtility.RecordPrefabInstancePropertyModifications(controller);
        }

        public static GameObject CharacterRoot(string name, string folder, float height, Sprite box, Material mat, TargetKind? kind)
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
            // Characters stand upright (Billboard.Upright) so they never lean back into a wall behind them.
            skeleton.transform.rotation = Quaternion.identity;
            if (data.GetSkeletonData(true).FindAnimation("idle") != null)
            {
                skeleton.AnimationName = "idle";
                skeleton.loop = true;
            }
            ScaleToHeight(skeleton, height);
            skeleton.gameObject.AddComponent<Billboard>().Upright = true;
            root.AddComponent<CharacterVoice>().Folder = folder;
            var animator = skeleton.gameObject.AddComponent<CharacterAnimator>();
            animator.Profile = AssetDatabase.LoadAssetAtPath<AnimationProfile>($"{DataAssetGenerator.DataRoot}/Animation/Anim_{folder}.asset");

            if (kind.HasValue)
            {
                var body = root.AddComponent<Hideable>();
                body.Kind = kind.Value;
                body.BodyVisual = skeleton.gameObject;
                var boxGo = Billboarded(root.transform, "Box", box, mat, CharacterSizes.BoxHeight, upright: true);
                boxGo.SetActive(false);
                body.BoxVisual = boxGo;
            }
            return root;
        }

        public static void ScaleToHeight(SkeletonAnimation skeleton, float height)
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

        public static SkeletonDataAsset FindSkeletonData(string folder)
        {
            var guid = AssetDatabase.FindAssets("t:SkeletonDataAsset", new[] { "Assets/MyAsset/" + folder }).FirstOrDefault();
            var data = guid == null ? null : AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(AssetDatabase.GUIDToAssetPath(guid));
            if (data == null) throw new FileNotFoundException("No SkeletonDataAsset in Assets/MyAsset/" + folder);
            return data;
        }

        public static GameObject SavePrefab(GameObject root, string name)
        {
            var path = $"{PrefabDir}/{name}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        public static GameObject Place(GameObject prefab, Vector3 position)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.position = position;
            return go;
        }

        // ---- HUD ----------------------------------------------------------------------------------------------

        public const string UiPrefabDir = PrefabDir + "/UI";
        public const string HudPrefabPath = UiPrefabDir + "/HUD.prefab";
        public const string EventSystemPrefabPath = UiPrefabDir + "/EventSystem.prefab";

        /// <summary>
        /// Places the shared HUD prefab in the open scene. The prefab is the one place to edit the HUD: it is generated
        /// from code only when it is missing (or on <see cref="RegenerateHudPrefab"/>), so rebuilding scenes keeps hand edits.
        /// </summary>
        public static GameObject BuildHud() => (GameObject)PrefabUtility.InstantiatePrefab(HudPrefab());

        public static GameObject HudPrefab() =>
            AssetDatabase.LoadAssetAtPath<GameObject>(HudPrefabPath) ?? SaveUiPrefab(CreateHudObject(), HudPrefabPath);

        public static GameObject EventSystemPrefab() =>
            AssetDatabase.LoadAssetAtPath<GameObject>(EventSystemPrefabPath) ?? SaveUiPrefab(CreateEventSystemObject(), EventSystemPrefabPath);

        /// <summary>Throws away hand edits to HUD.prefab and rebuilds it from code; scenes keep their (linked) instances.</summary>
        [MenuItem("CardboardCrew/Regenerate HUD Prefab (discards prefab edits)")]
        public static void RegenerateHudPrefab()
        {
            if (!Application.isBatchMode && !EditorUtility.DisplayDialog("Regenerate HUD prefab",
                    "Rebuild " + HudPrefabPath + " from code? Hand edits to the prefab will be lost.", "Regenerate", "Cancel"))
                return;
            SaveUiPrefab(CreateHudObject(), HudPrefabPath);
            AssetDatabase.SaveAssets();
        }

        static GameObject SaveUiPrefab(GameObject root, string path)
        {
            if (!AssetDatabase.IsValidFolder(UiPrefabDir)) AssetDatabase.CreateFolder(PrefabDir, "UI");
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        static GameObject CreateHudObject()
        {
            var font = UiFont();
            var canvasGo = new GameObject("HUD");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            var hud = canvasGo.AddComponent<Hud>();

            // Clock (top centre) with the time to its right and the 10-second warning icon beyond it.
            var clock = UiSkin.Get(UiSkin.Clock);
            float clockW = 90f * clock.rect.width / clock.rect.height;
            HudImage(canvasGo.transform, "Clock", clock, new Vector2(0.5f, 1f), new Vector2(-clockW * 0.5f - 90f, -60), 90f);
            float textX = -90f + 20f + 100f;
            hud.TimerText = Label(canvasGo.transform, "Timer", font, 64, new Vector2(0.5f, 1f), new Vector2(textX, -60), "02:00");
            hud.TimerText.rectTransform.sizeDelta = new Vector2(200, 90);
            var warning = UiSkin.Get(UiSkin.Warning);
            float warnW = 60f * warning.rect.width / warning.rect.height;
            hud.WarningIcon = HudImage(canvasGo.transform, "WarningIcon", warning, new Vector2(0.5f, 1f), new Vector2(textX + 100f + 20f + warnW * 0.5f, -60), 60f);
            hud.WarningIcon.SetActive(false);

            // Item / NPC counters in text boxes (top left), text centred in the box.
            hud.ItemsText = HudTextBox(canvasGo.transform, "ItemsBox", UiSkin.TextBox1, font, new Vector2(190, -60), EnglishFormat(L.HudItems, 0, 12));
            hud.NpcText = HudTextBox(canvasGo.transform, "NpcsBox", UiSkin.TextBox2, font, new Vector2(190, -160), EnglishFormat(L.HudNpcs, 4));

            var blue = UiSkin.Get(UiSkin.BtnBlue);
            hud.BoxButton = Localize(ButtonWidget(canvasGo.transform, "BoxButton", font, "", new Vector2(1f, 0f), new Vector2(-170, 150), new Vector2(240, 120), blue), L.HudBox);
            hud.HideButton = Localize(ButtonWidget(canvasGo.transform, "HideButton", font, "", new Vector2(1f, 0f), new Vector2(-170, 300), new Vector2(240, 110), blue), L.HudHide);

            var round = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            var stickBase = Panel(canvasGo.transform, "Joystick", new Color(1, 1, 1, 0.15f), new Vector2(0f, 0f), new Vector2(200, 200), new Vector2(260, 260));
            stickBase.GetComponent<Image>().sprite = round; // faded circles (spec 6.7: the image set has no joystick)
            var knob = Panel(stickBase.transform, "Knob", new Color(1, 1, 1, 0.55f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(110, 110));
            knob.GetComponent<Image>().sprite = round;
            var stick = knob.AddComponent<OnScreenStick>();
            stick.controlPath = GameControls.StickPath;
            stick.movementRange = 80f;
            hud.Joystick = stickBase;

            var tutorial = canvasGo.AddComponent<TutorialHand>();
            tutorial.Joystick = stickBase;
            tutorial.Hint = Localize(Label(canvasGo.transform, "TutorialHint", font, 40, new Vector2(0.5f, 0f), new Vector2(0, 180), ""), L.TutorialMove); // above the booster bar (top y=140)
            tutorial.Hint.raycastTarget = false;
            // Hand: bottom centre above the hint for keyboard play; on touch it moves onto the joystick base.
            tutorial.Hand = (RectTransform)HudImage(canvasGo.transform, "TutorialHand", UiSkin.Get(UiSkin.Hand), new Vector2(0.5f, 0f), new Vector2(0, 300), 160f).transform;

            BuildBoosterBar(canvasGo.transform, font);
            BuildPauseAndResult(canvasGo, font);
            return canvasGo;
        }

        /// <summary>Non-interactive HUD image: height as given, width from the sprite aspect.</summary>
        static GameObject HudImage(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 pos, float height)
        {
            var go = Panel(parent, name, Color.white, anchor, pos, new Vector2(height * sprite.rect.width / sprite.rect.height, height));
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return go;
        }

        /// <summary>Sprite text box (top-left anchored) with its label centred inside.</summary>
        static Text HudTextBox(Transform parent, string name, string spritePath, Font font, Vector2 pos, string text)
        {
            var sprite = UiSkin.Get(spritePath);
            var box = HudImage(parent, name, sprite, new Vector2(0f, 1f), pos, 80f);
            var rt = (RectTransform)box.transform;
            if (sprite.border != Vector4.zero)
            {
                rt.sizeDelta = new Vector2(300f, 80f);
                var image = box.GetComponent<Image>();
                image.type = Image.Type.Sliced;
                image.preserveAspect = false;
            }
            var label = Label(box.transform, "Text", font, 36, new Vector2(0.5f, 0.5f), Vector2.zero, text);
            label.rectTransform.sizeDelta = rt.sizeDelta;
            label.raycastTarget = false;
            return label;
        }

        public static void BuildPauseAndResult(GameObject canvasGo, Font font)
        {
            var t = canvasGo.transform;
            var pause = canvasGo.AddComponent<PauseMenu>();

            // Pause button: a dim round backing (the whole circle is the button) with the skinned two-bar icon inside it, top right.
            // Btn_Pause's bars fill the sprite's full height, so the icon is kept well inside the circle.
            var backing = Panel(t, "PauseButton", new Color(0, 0, 0, 0.45f), new Vector2(1f, 1f), new Vector2(-90, -80), new Vector2(120, 120));
            backing.GetComponent<Image>().sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            pause.PauseButton = backing.AddComponent<Button>();
            HudImage(backing.transform, "Icon", UiSkin.Get(UiSkin.Pause), new Vector2(0.5f, 0.5f), Vector2.zero, 62f);

            // Full-screen popup overlay, so its dim image swallows every click behind the dialog (booster bar, Box / Hide buttons).
            var pausePopup = UiKit.Popup(t, "PausePanel", font, L.PauseTitle, new Vector2(760, 600), true);
            var pb = pausePopup.Body;
            pause.CloseButton = pausePopup.Close;
            pause.ResumeButton = Localize(ButtonWidget(pb, "Resume", font, "", new Vector2(0.5f, 0.5f), new Vector2(0, 90), new Vector2(380, 120), UiSkin.Get(UiSkin.BtnGreen)), L.PauseResume);
            pause.MenuButton = Localize(ButtonWidget(pb, "Menu", font, "", new Vector2(0.5f, 0.5f), new Vector2(0, -50), new Vector2(380, 120), UiSkin.Get(UiSkin.BtnRed)), L.PauseMenu);
            pause.RetryButton = UiKit.IconButton(pb, "Replay", UiSkin.Get(UiSkin.Replay), new Vector2(0.5f, 0.5f), new Vector2(-90, -190), 110f);
            pause.SettingsButton = UiKit.IconButton(pb, "Setting", UiSkin.Get(UiSkin.Setting), new Vector2(0.5f, 0.5f), new Vector2(90, -190), 110f);
            pause.Panel = pausePopup.Root;
            pausePopup.Root.SetActive(false);

            var result = canvasGo.AddComponent<ResultPanel>();
            var endPopup = UiKit.Popup(t, "ResultPanel", font, L.ResultLose, new Vector2(820, 640), false);
            var eb = endPopup.Body;
            result.Title = endPopup.Title;
            result.TitleBox = endPopup.Title.transform.parent.gameObject;

            // Win banner sits over the title position: spinning light behind the "level complete" icon.
            var banner = new GameObject("WinBanner", typeof(RectTransform));
            banner.transform.SetParent(eb, false);
            var bannerRt = (RectTransform)banner.transform;
            bannerRt.anchorMin = bannerRt.anchorMax = new Vector2(0.5f, 1f);
            bannerRt.anchoredPosition = new Vector2(0, 40);
            bannerRt.sizeDelta = Vector2.zero;
            var lightSprite = UiSkin.Get(UiSkin.Light);
            var light = HudImage(banner.transform, "light", lightSprite, new Vector2(0.5f, 0.5f), Vector2.zero, 640f);
            light.AddComponent<UiSpin>();
            HudImage(banner.transform, "icon_level_complete", UiSkin.Get(UiSkin.LevelComplete), new Vector2(0.5f, 0.5f), Vector2.zero, 300f);
            result.WinBanner = banner;

            result.NextButton = Localize(ButtonWidget(eb, "Next", font, "", new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(380, 120), UiSkin.Get(UiSkin.BtnGreen)), L.ResultNext);
            result.RetryButton = Localize(ButtonWidget(eb, "Retry", font, "", new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(380, 120), UiSkin.Get(UiSkin.BtnYellow)), L.ResultRetry);
            result.MenuButton = Localize(ButtonWidget(eb, "Menu", font, "", new Vector2(0.5f, 0.5f), new Vector2(result.MenuWinX, -140), new Vector2(300, 110), UiSkin.Get(UiSkin.BtnRed)), L.ResultMenu);
            result.ReplayButton = UiKit.IconButton(eb, "Replay", UiSkin.Get(UiSkin.Replay), new Vector2(0.5f, 0.5f), new Vector2(-190, -140), 110f);

            var soon = new GameObject("ComingSoon", typeof(RectTransform));
            soon.transform.SetParent(eb, false);
            var soonRt = (RectTransform)soon.transform;
            soonRt.anchorMin = soonRt.anchorMax = new Vector2(0.5f, 0.5f);
            soonRt.anchoredPosition = new Vector2(0, 20);
            soonRt.sizeDelta = Vector2.zero;
            HudImage(soon.transform, "icon_comingsoon", UiSkin.Get(UiSkin.ComingSoon), new Vector2(0.5f, 0.5f), new Vector2(0, 50), 160f);
            Localize(BodyLabel(soon.transform, "Text", font, 40, new Vector2(0.5f, 0.5f), new Vector2(0, -50), ""), L.ResultComingSoon);
            result.ComingSoon = soon;
            endPopup.Root.SetActive(false);
            result.Panel = endPopup.Root;

            // The HUD's own Settings popup (last, so it draws above pause and result).
            pause.Settings = BuildSettingsPopup(t, font);
        }

        public static void BuildBoosterBar(Transform parent, Font font)
        {
            var barGo = new GameObject("BoosterBar", typeof(RectTransform));
            barGo.transform.SetParent(parent, false);
            var rt = (RectTransform)barGo.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0, 20);
            // Narrow enough to sit between the joystick (right edge x=330) and the Box/Hide buttons (left edge x=1630) at 1920x1080.
            const float w = 104f, gap = 6f; // also clears both at 4:3, where the canvas is ~1663 wide
            int count = BoosterCatalog.RewardedKinds.Count;
            rt.sizeDelta = new Vector2((count + 1) * w + count * gap, 120);
            var bar = barGo.AddComponent<BoosterBar>();
            bar.Buttons = new Button[count];
            bar.Captions = new Text[count];
            bar.AdIcons = new GameObject[count];
            for (int i = 0; i < count; i++)
            {
                var b = ButtonWidget(barGo.transform, "Booster_" + BoosterCatalog.RewardedKinds[i], font, English(L.Booster(BoosterCatalog.RewardedKinds[i])), new Vector2(0f, 0.5f),
                    new Vector2(w * 0.5f + i * (w + gap), 0), new Vector2(w, 110), UiSkin.Get(UiSkin.BtnBlue));
                var label = b.GetComponentInChildren<Text>();
                label.fontSize = label.resizeTextMaxSize = 26;
                label.rectTransform.sizeDelta = new Vector2(w - 12f, 96); // keep the caption on the button face
                bar.Buttons[i] = b;
                bar.Captions[i] = label;
                var ads = UiSkin.Get(UiSkin.Ads);
                // Badge on the top-right corner, half outside the button, so it does not cover a two-line caption.
                bar.AdIcons[i] = HudImage(b.transform, "AdIcon", ads, new Vector2(1f, 1f), new Vector2(-14f, -6f), 44f);
            }
            var slot = ButtonWidget(barGo.transform, "PickupSlot", font, "", new Vector2(0f, 0.5f),
                new Vector2(w * 0.5f + count * (w + gap), 0), new Vector2(w, 110), UiSkin.Get(UiSkin.BtnBlue));
            var slotLabel = slot.GetComponentInChildren<Text>();
            slotLabel.fontSize = slotLabel.resizeTextMaxSize = 26;
            slotLabel.rectTransform.sizeDelta = new Vector2(w - 12f, 96);
            bar.SlotButton = slot;
            bar.SlotCaption = slotLabel;
            bar.SlotImage = slot.GetComponent<Image>();
            bar.SlotImage.color = new Color(1f, 1f, 1f, 0.35f);
        }

        public static Text Label(Transform parent, string name, Font font, int size, Vector2 anchor, Vector2 pos, string text)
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
            // Free labels never clip (translations differ in length); button labels switch back to wrapping.
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            go.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.8f);
            return t;
        }

        /// <summary>Text on a cream popup body: dark brown, no outline (white text washes out on the Popup background).</summary>
        public static Text BodyLabel(Transform parent, string name, Font font, int size, Vector2 anchor, Vector2 pos, string text)
        {
            var t = Label(parent, name, font, size, anchor, pos, text);
            t.color = new Color(0.4f, 0.24f, 0.12f);
            Object.DestroyImmediate(t.GetComponent<Outline>());
            return t;
        }

        /// <summary>
        /// Settings popup (hidden): music and sound icon buttons with captions, and the language button. The popup wires its own
        /// buttons on first Open, so callers must not add listeners to them.
        /// </summary>
        public static SettingsPopup BuildSettingsPopup(Transform parent, Font font)
        {
            var parts = UiKit.Popup(parent, "SettingsPopup", font, L.SettingsTitle, new Vector2(760, 560), true);
            var popup = parts.Root.AddComponent<SettingsPopup>();
            popup.Root = parts.Root;
            popup.CloseButton = parts.Close;
            popup.MusicOn = UiSkin.Get(UiSkin.MusicOn);
            popup.MusicOff = UiSkin.Get(UiSkin.MusicOff);
            popup.SoundOn = UiSkin.Get(UiSkin.SoundOn);
            popup.SoundOff = UiSkin.Get(UiSkin.SoundOff);

            var body = parts.Body;
            popup.MusicButton = UiKit.IconButton(body, "MusicButton", popup.MusicOn, new Vector2(0.5f, 0.5f), new Vector2(-150, 60), 150f);
            popup.SoundButton = UiKit.IconButton(body, "SoundButton", popup.SoundOn, new Vector2(0.5f, 0.5f), new Vector2(150, 60), 150f);
            Localize(BodyLabel(body, "MusicCaption", font, 40, new Vector2(0.5f, 0.5f), new Vector2(-150, -50), ""), L.SettingsMusic);
            Localize(BodyLabel(body, "SoundCaption", font, 40, new Vector2(0.5f, 0.5f), new Vector2(150, -50), ""), L.SettingsSound);

            popup.LanguageButton = ButtonWidget(body, "LanguageButton", font, English(L.LanguageName), new Vector2(0.5f, 0.5f), new Vector2(0, -160), new Vector2(380, 110), UiSkin.Get(UiSkin.BtnBlue));
            popup.LanguageLabel = popup.LanguageButton.GetComponentInChildren<Text>();
            popup.LanguageLabel.rectTransform.sizeDelta = new Vector2(340, 80);
            parts.Root.SetActive(false);
            return popup;
        }

        public static GameObject Panel(Transform parent, string name, Color color, Vector2 anchor, Vector2 pos, Vector2 size)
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

        public static Button ButtonWidget(Transform parent, string name, Font font, string caption, Vector2 anchor, Vector2 pos, Vector2 size, Sprite background = null)
        {
            var go = Panel(parent, name, Color.white, anchor, pos, size);
            var image = go.GetComponent<Image>();
            if (background != null)
            {
                image.sprite = background;
                bool sliced = background.border != Vector4.zero;
                image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
                image.preserveAspect = !sliced;
            }
            else
            {
                image.color = new Color(0.35f, 0.28f, 0.2f); // plain fallback, dark enough for the white caption
            }
            var b = go.AddComponent<Button>();
            var label = Label(go.transform, "Label", font, 40, new Vector2(0.5f, 0.5f), Vector2.zero, caption);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.resizeTextForBestFit = true; // long translations shrink to fit the button instead of spilling out
            label.resizeTextMinSize = 18;
            label.resizeTextMaxSize = label.fontSize;
            label.GetComponent<Outline>().effectColor = new Color(0.1f, 0.05f, 0f, 0.9f); // white text, dark outline
            return b;
        }

        // ---- text and font ----------------------------------------------------------------------------------------

        /// <summary>UI font with full Vietnamese (and Latin) coverage; the built-in LegacyRuntime font has none on the web.</summary>
        public const string UiFontPath = "Assets/Game/Fonts/Roboto-Bold.ttf";
        public const string EnglishTextPath = "Assets/Game/Resources/Localization/en.txt";

        public static Font UiFont()
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(UiFontPath);
            if (font == null) throw new System.InvalidOperationException("UI font missing or not imported: " + UiFontPath);
            return font;
        }

        /// <summary>English text for a key (what the scene shows before the runtime picks a language).</summary>
        public static string English(string key)
        {
            if (LocalizationTable.Parse(File.ReadAllText(EnglishTextPath)).TryGetValue(key, out var s)) return s;
            throw new System.ArgumentException($"Text key '{key}' is not in {EnglishTextPath}");
        }

        public static string EnglishFormat(string key, params object[] args) =>
            string.Format(System.Globalization.CultureInfo.InvariantCulture, English(key), args);

        /// <summary>Gives a label (or a button's label) a fixed text key: English in the scene, then the current language at runtime.</summary>
        public static T Localize<T>(T target, string key) where T : Component
        {
            var text = target as Text ?? target.GetComponentInChildren<Text>(true);
            text.text = English(key);
            text.gameObject.AddComponent<LocalizedText>().Key = key;
            return target;
        }

        // ---- project plumbing -----------------------------------------------------------------------------------

        public static Material LitMaterial(string name, Color color)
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

        public static Material SpriteMaterial()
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

        public static void EnsureWallsLayer()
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

        public static void AddSceneToBuild(string path)
        {
            // Keep the existing position (Boot, Menu, Sandbox order is owned by FlowSceneBuilder).
            if (EditorBuildSettings.scenes.Any(s => s.path == path)) return;
            var scenes = EditorBuildSettings.scenes.ToList();
            scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ---- scene-level blocks --------------------------------------------------------------------------------

        /// <summary>Directional light as used by every level.</summary>
        public static GameObject Sun()
        {
            var light = new GameObject("Sun").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            return light.gameObject;
        }

        /// <summary>Square ground plane of side <c>mapHalf * 2</c> centred on the origin.</summary>
        public static GameObject Ground(float mapHalf, Material mat)
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(mapHalf * 2f / 10f, 1f, mapHalf * 2f / 10f);
            ground.GetComponent<Renderer>().sharedMaterial = mat;
            return ground;
        }

        /// <summary>Bakes the NavMesh on <paramref name="ground"/> (call before characters exist) and saves it as an asset.</summary>
        public static void BakeNavMesh(GameObject ground, string navAssetPath)
        {
            var surface = ground.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            Directory.CreateDirectory(Path.GetDirectoryName(navAssetPath));
            AssetDatabase.DeleteAsset(navAssetPath);
            AssetDatabase.CreateAsset(surface.navMeshData, navAssetPath);
        }

        public static AudioInstaller AudioInstaller(AudioEvent music)
        {
            var installer = new GameObject("Audio").AddComponent<AudioInstaller>();
            installer.gameObject.AddComponent<MusicCue>().Track = music;
            installer.Catalog = AssetDatabase.LoadAssetAtPath<AudioCatalog>(AudioCatalogBuilder.CatalogPath);
            return installer;
        }

        /// <summary>Follow camera aimed at <paramref name="target"/>, plus its audio listener.</summary>
        public static Camera Camera(Transform target, Color background)
        {
            var cam = new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.fieldOfView = 40f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background;
            var follow = cam.gameObject.AddComponent<CameraFollow>();
            follow.Target = target;
            cam.transform.position = target.position + follow.Offset;
            cam.transform.LookAt(target.position);
            cam.gameObject.AddComponent<AudioListener>();
            return cam;
        }

        /// <summary>Places the shared EventSystem prefab in the open scene.</summary>
        public static GameObject EventSystemObject() => (GameObject)PrefabUtility.InstantiatePrefab(EventSystemPrefab());

        static GameObject CreateEventSystemObject()
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
            return es;
        }
    }
}
