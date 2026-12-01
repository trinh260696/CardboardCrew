using System.Collections.Generic;
using CardboardCrew.Core;
using CardboardCrew.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace CardboardCrew.Tests.PlayMode
{
    public class PopupTests
    {
        sealed class MemKv : IKeyValueStore
        {
            public readonly Dictionary<string, string> D = new Dictionary<string, string>();
            public bool HasKey(string k) => D.ContainsKey(k);
            public string GetString(string k, string fallback) => D.TryGetValue(k, out var v) ? v : fallback;
            public void SetString(string k, string v) => D[k] = v;
            public void DeleteKey(string k) => D.Remove(k);
        }

        readonly List<Object> _junk = new List<Object>();
        Sprite _a, _b, _c, _d;

        Sprite NewSprite()
        {
            var tex = new Texture2D(4, 4);
            _junk.Add(tex);
            var s = Sprite.Create(tex, new Rect(0, 0, 4, 4), Vector2.zero);
            _junk.Add(s);
            return s;
        }

        [SetUp]
        public void SetUp()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            Platform.ResetForTests();
            SaveService.ResetForTests();
            AudioService.ResetForTests();
            var local = new LocalPlatform();
            local.Store = new MemKv();
            Platform.Use(local);
            _a = NewSprite(); _b = NewSprite(); _c = NewSprite(); _d = NewSprite();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _junk) if (o != null) Object.DestroyImmediate(o);
            _junk.Clear();
            AudioService.ResetForTests();
            MusicPlayer.ResetForTests();
            SaveService.ResetForTests();
            Platform.ResetForTests();
            GameFlow.ResetForTests();
        }

        Button NewButton(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var b = go.GetComponent<Button>();
            b.targetGraphic = go.GetComponent<Image>();
            return b;
        }

        [Test]
        public void LevelSelect_Open_CellsMatchProgress()
        {
            var cat = ScriptableObject.CreateInstance<LevelCatalog>();
            _junk.Add(cat);
            for (int i = 0; i < 10; i++) cat.Levels.Add(new LevelCatalog.Entry { SceneName = "L" + i });
            GameFlow.Catalog = cat;
            SaveService.Progress.Unlock(2);

            var root = new GameObject("Popup", typeof(RectTransform));
            _junk.Add(root);
            var grid = new GameObject("Grid", typeof(RectTransform));
            grid.transform.SetParent(root.transform, false);
            var template = NewButton(grid.transform, "Template");
            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelGo.transform.SetParent(template.transform, false);

            var popup = root.AddComponent<LevelSelectPopup>();
            popup.Root = root;
            popup.Grid = (RectTransform)grid.transform;
            popup.CellTemplate = template;
            popup.Locked = _a; popup.Passed = _b; popup.Current = _c;
            root.SetActive(false);

            popup.Open();
            Assert.IsTrue(popup.IsOpen);

            var cells = new List<Button>();
            foreach (Transform t in grid.transform)
                if (t.gameObject.activeSelf) cells.Add(t.GetComponent<Button>());
            Assert.AreEqual(10, cells.Count);
            for (int i = 0; i < 10; i++)
            {
                var label = cells[i].GetComponentInChildren<Text>(true);
                if (i < 2) { Assert.AreSame(_b, cells[i].image.sprite); Assert.IsTrue(cells[i].interactable); }
                else if (i == 2) { Assert.AreSame(_c, cells[i].image.sprite); Assert.IsTrue(cells[i].interactable); Assert.IsTrue(label.gameObject.activeSelf); }
                else { Assert.AreSame(_a, cells[i].image.sprite); Assert.IsFalse(cells[i].interactable); Assert.IsFalse(label.gameObject.activeSelf); }
            }
        }

        SettingsPopup NewSettings()
        {
            var root = new GameObject("Settings", typeof(RectTransform));
            _junk.Add(root);
            var p = root.AddComponent<SettingsPopup>();
            p.Root = root;
            p.MusicButton = NewButton(root.transform, "Music");
            p.SoundButton = NewButton(root.transform, "Sound");
            p.LanguageButton = NewButton(root.transform, "Lang");
            p.CloseButton = NewButton(root.transform, "Close");
            var labelGo = new GameObject("LangLabel", typeof(RectTransform), typeof(Text));
            labelGo.transform.SetParent(root.transform, false);
            p.LanguageLabel = labelGo.GetComponent<Text>();
            p.MusicOn = _a; p.MusicOff = _b; p.SoundOn = _c; p.SoundOff = _d;
            root.SetActive(false);
            return p;
        }

        [Test]
        public void Settings_MusicToggle_FlipsFlagAndSprite()
        {
            var p = NewSettings();
            p.Open();
            Assert.AreSame(_a, p.MusicButton.image.sprite);
            p.MusicButton.onClick.Invoke();
            Assert.IsTrue(SaveService.Progress.MusicMuted);
            Assert.IsFalse(SaveService.Progress.SoundMuted);
            Assert.AreSame(_b, p.MusicButton.image.sprite);
        }

        [Test]
        public void Settings_SoundToggle_FlipsFlagAndSprite()
        {
            var p = NewSettings();
            p.Open();
            p.SoundButton.onClick.Invoke();
            Assert.IsTrue(SaveService.Progress.SoundMuted);
            Assert.IsFalse(SaveService.Progress.MusicMuted);
            Assert.AreSame(_d, p.SoundButton.image.sprite);
        }

        [Test]
        public void Settings_Open_ReflectsSavedFlags()
        {
            SaveService.Progress.SoundMuted = true;
            var p = NewSettings();
            p.Open();
            Assert.AreSame(_d, p.SoundButton.image.sprite);
            Assert.AreSame(_a, p.MusicButton.image.sprite);
        }

        [Test]
        public void Settings_Close_RaisesClosed()
        {
            var p = NewSettings();
            int closed = 0;
            p.Closed += () => closed++;
            p.Open();
            p.CloseButton.onClick.Invoke();
            Assert.AreEqual(1, closed);
            Assert.IsFalse(p.IsOpen);
        }

        [Test]
        public void Settings_CloseWhenClosed_DoesNotRaiseClosed()
        {
            var p = NewSettings();
            int closed = 0;
            p.Closed += () => closed++;
            p.Close();
            Assert.AreEqual(0, closed);
            p.Open();
            p.Close();
            p.Close();
            Assert.AreEqual(1, closed);
        }
    }
}
