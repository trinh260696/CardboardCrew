using System.Linq;
using CardboardCrew.Core;
using CardboardCrew.Game;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CardboardCrew.Tests.EditMode
{
    public class SandboxSceneTests
    {
        const string ScenePath = "Assets/Game/Scenes/Sandbox.unity";

        [SetUp]
        public void Open() => EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        [Test]
        public void Scene_HasEnoughItemsForTarget()
        {
            var match = Object.FindAnyObjectByType<MatchController>();
            Assert.IsNotNull(match);
            Assert.IsNotNull(match.Level);
            Assert.AreEqual(12, match.Level.TargetItems);
            Assert.AreEqual(120f, match.Level.TimeLimitSeconds);
            int items = Object.FindObjectsByType<Collectible>(FindObjectsSortMode.None).Length;
            Assert.GreaterOrEqual(items, match.Level.TargetItems);
            Assert.AreEqual(14, items);
        }

        [Test]
        public void Scene_HasCastFromDesign()
        {
            Assert.AreEqual(1, Object.FindObjectsByType<PlayerController>(FindObjectsSortMode.None).Length);
            Assert.AreEqual(4, Object.FindObjectsByType<NpcController>(FindObjectsSortMode.None).Length);
            var monsters = Object.FindObjectsByType<MonsterController>(FindObjectsSortMode.None);
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2 }, monsters.Select(m => m.Tier.Data.Level).ToArray());
            Assert.IsTrue(monsters.All(m => m.Route != null && m.Route.Points.Length >= 3));
            Assert.AreEqual(4, Object.FindObjectsByType<HidingSpot>(FindObjectsSortMode.None).Length);
        }

        [Test]
        public void Scene_HasCameraNavMeshAndHud()
        {
            Assert.IsNotNull(Camera.main);
            Assert.IsNotNull(Camera.main.GetComponent<CameraFollow>().Target);
            Assert.IsNotNull(Object.FindAnyObjectByType<Unity.AI.Navigation.NavMeshSurface>().navMeshData);
            Assert.IsNotNull(Object.FindAnyObjectByType<Hud>());
        }

        [Test]
        public void Characters_UseSpineAnimationProfiles()
        {
            foreach (var anim in Object.FindObjectsByType<CharacterAnimator>(FindObjectsSortMode.None))
                Assert.IsNotNull(anim.Profile, anim.name);
            Assert.AreEqual(8, Object.FindObjectsByType<CharacterAnimator>(FindObjectsSortMode.None).Length);
        }

        [Test]
        public void Scene_HasBoosterSetup()
        {
            var player = Object.FindAnyObjectByType<PlayerController>();
            Assert.IsNotNull(player.GetComponent<BoosterController>().Prefabs);
            Assert.IsNotNull(player.GetComponent<TurtleRide>());
            CollectionAssert.AreEquivalent(new[] { BoosterKind.Turtle, BoosterKind.Bomb, BoosterKind.Wand, BoosterKind.PoisonSmoke, BoosterKind.Food },
                Object.FindObjectsByType<BoosterPickup>(FindObjectsSortMode.None).Select(p => p.Kind).ToArray());
            Assert.IsNotNull(Object.FindAnyObjectByType<BoosterBar>());
        }

        [Test]
        public void Scene_WiresBoosterSprites()
        {
            var player = Object.FindAnyObjectByType<PlayerController>();
            Assert.IsNotNull(player.GetComponent<SpeedBoost>().WindSprite, "WindSprite");
            Assert.IsNotNull(player.GetComponent<ItemPointers>().ArrowSprite, "ArrowSprite");
            var monsters = Object.FindObjectsByType<MonsterController>(FindObjectsSortMode.None);
            Assert.AreEqual(3, monsters.Length);
            foreach (var m in monsters)
            {
                var sv = m.GetComponent<StunVisual>();
                Assert.IsNotNull(sv, m.name + " StunVisual");
                Assert.IsNotNull(sv.StarsSprite, m.name + " StarsSprite");
            }
        }

        /// <summary>Rect in reference-resolution canvas space (bottom-left origin) from anchors, anchoredPosition, sizeDelta and pivot.</summary>
        static Rect CanvasRect(RectTransform rt, Rect parent)
        {
            Assert.AreEqual(rt.anchorMin, rt.anchorMax, rt.name + " uses stretched anchors");
            var anchorPoint = parent.min + Vector2.Scale(rt.anchorMin, parent.size);
            var min = anchorPoint + rt.anchoredPosition - Vector2.Scale(rt.pivot, rt.sizeDelta);
            return new Rect(min, rt.sizeDelta);
        }

        static Rect CanvasRect(RectTransform rt, Vector2 reference)
        {
            var parent = rt.parent as RectTransform;
            var parentRect = parent == null || parent.GetComponent<Canvas>() != null ? new Rect(Vector2.zero, reference) : CanvasRect(parent, reference);
            return CanvasRect(rt, parentRect);
        }

        /// <summary>16:9 and 4:3 (1440x1080) screens: the canvas size the CanvasScaler gives them (1920x1080 reference, match 0.5).</summary>
        [TestCase(1920, 1080)]
        [TestCase(1440, 1080)]
        public void Hud_ControlsAndBoosterBar_DoNotOverlap(int screenW, int screenH)
        {
            var hud = Object.FindAnyObjectByType<Hud>();
            var bar = Object.FindAnyObjectByType<BoosterBar>();
            var scaler = hud.GetComponent<UnityEngine.UI.CanvasScaler>();
            Assert.AreEqual(new Vector2(1920, 1080), scaler.referenceResolution);
            Assert.AreEqual(0.5f, scaler.matchWidthOrHeight);
            float scale = Mathf.Pow(2f, Mathf.Lerp(Mathf.Log(screenW / 1920f, 2f), Mathf.Log(screenH / 1080f, 2f), 0.5f));
            var reference = new Vector2(screenW / scale, screenH / scale);

            var named = new System.Collections.Generic.List<(string name, Rect rect)>
            {
                ("Joystick", CanvasRect(hud.Joystick.GetComponent<RectTransform>(), reference)),
                ("BoxButton", CanvasRect((RectTransform)hud.BoxButton.transform, reference)),
                ("HideButton", CanvasRect((RectTransform)hud.HideButton.transform, reference)),
                ("PickupSlot", CanvasRect((RectTransform)bar.SlotButton.transform, reference)),
            };
            // Level 1 keyboard hint and its hand sit above the bar, not behind it.
            var tutorial = Object.FindAnyObjectByType<TutorialHand>();
            named.Add(("TutorialHint", CanvasRect(tutorial.Hint.rectTransform, reference)));
            named.Add(("TutorialHand", CanvasRect(tutorial.Hand, reference)));
            foreach (var b in bar.Buttons) named.Add((b.name, CanvasRect((RectTransform)b.transform, reference)));
            Assert.AreEqual(6 + bar.Buttons.Length, named.Count);

            var screen = new Rect(Vector2.zero, reference);
            foreach (var n in named)
                Assert.IsTrue(screen.Contains(n.rect.min) && screen.Contains(n.rect.max), n.name + " leaves the screen: " + n.rect);
            for (int i = 0; i < named.Count; i++)
                for (int j = i + 1; j < named.Count; j++)
                    Assert.IsFalse(named[i].rect.Overlaps(named[j].rect), $"{named[i].name} {named[i].rect} overlaps {named[j].name} {named[j].rect}");
        }
    }
}
