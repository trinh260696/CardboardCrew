using System.Collections;
using System.Linq;
using CardboardCrew.Core;
using CardboardCrew.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CardboardCrew.Tests.PlayMode
{
    public class HudSkinTests
    {
        sealed class MemoryStore : IBoosterStore
        {
            string _d = "";
            public string Load() => _d;
            public void Save(string data) => _d = data;
        }

        TestWorld _world;
        GameObject _root, _holder;

        [SetUp]
        public void SetUp()
        {
            Time.timeScale = 1f;
            Platform.ResetForTests();
            AudioService.ResetForTests();
            AudioService.RecordPlays = true;
            BoosterController.Store = new MemoryStore();
            _world = new TestWorld();
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.Destroy(_root);
            if (_holder != null) Object.Destroy(_holder);
            _world.Dispose();
            BoosterController.ResetDefaults();
            Platform.ResetForTests();
            AudioService.ResetForTests();
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator Timer_AtOrBelow10s_ShowsWarningAndPlaysOnce()
        {
            var match = _world.Match(5, 60f);
            _root = new GameObject("Hud", typeof(RectTransform));
            var hud = _root.AddComponent<Hud>();
            hud.TimerText = new GameObject("T", typeof(RectTransform)).AddComponent<Text>();
            hud.TimerText.transform.SetParent(_root.transform, false);
            hud.WarningIcon = new GameObject("W", typeof(RectTransform));
            hud.WarningIcon.transform.SetParent(_root.transform, false);
            hud.WarningIcon.SetActive(false);

            match.Rules.Tick(49.5f); // ~10.5 s left
            yield return null;
            yield return null;
            Assert.IsFalse(hud.WarningIcon.activeSelf);
            Assert.AreEqual(0, AudioService.Recorded.Count(r => r.Event == AudioEvent.TimeWarning));

            match.Rules.Tick(1f); // ~9.5 s left
            for (int i = 0; i < 5; i++) yield return null;
            Assert.IsTrue(hud.WarningIcon.activeSelf);
            Assert.AreEqual(1, AudioService.Recorded.Count(r => r.Event == AudioEvent.TimeWarning));
        }

        [UnityTest]
        public IEnumerator Timer_Warning_TextTurnsWarningColor()
        {
            var match = _world.Match(5, 60f);
            _root = new GameObject("Hud", typeof(RectTransform));
            var hud = _root.AddComponent<Hud>();
            hud.TimerText = new GameObject("T", typeof(RectTransform)).AddComponent<Text>();
            hud.TimerText.transform.SetParent(_root.transform, false);
            match.Rules.Tick(50.5f);
            yield return null;
            var seen = false;
            float end = Time.realtimeSinceStartup + 1.5f;
            while (!seen && Time.realtimeSinceStartup < end)
            {
                if (hud.TimerText.color == hud.WarningColor) seen = true;
                yield return null;
            }
            Assert.IsTrue(seen, "timer text never took the warning colour");
        }

        BoosterBar BuildBar(int n)
        {
            _holder = new GameObject("PlayerHolder");
            var boosters = _holder.AddComponent<BoosterController>();
            var bar = new GameObject("Bar", typeof(RectTransform)).AddComponent<BoosterBar>();
            _root = bar.gameObject;
            bar.Buttons = new Button[n];
            bar.Captions = new Text[n];
            bar.AdIcons = new GameObject[n];
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("B" + i, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(_root.transform, false);
                bar.Buttons[i] = go.AddComponent<Button>();
                var t = new GameObject("T", typeof(RectTransform)).AddComponent<Text>();
                t.transform.SetParent(go.transform, false);
                bar.Captions[i] = t;
                bar.AdIcons[i] = new GameObject("Ad", typeof(RectTransform));
                bar.AdIcons[i].transform.SetParent(go.transform, false);
            }
            return bar;
        }

        [UnityTest]
        public IEnumerator Booster_Empty_ShowsAdIcon_Stocked_HidesIt()
        {
            int n = BoosterCatalog.RewardedKinds.Count;
            var bar = BuildBar(n);
            yield return null;
            yield return null;
            var inv = _holder.GetComponent<BoosterController>().Inventory;
            var kind = BoosterCatalog.RewardedKinds[0];
            while (inv.Count(kind) > 0) inv.TryUse(kind);
            bar.Refresh();
            Assert.IsTrue(bar.AdIcons[0].activeSelf);
            Assert.AreEqual(BoosterBar.Name(kind), bar.Captions[0].text);

            inv.Add(kind, 1);
            Assert.IsFalse(bar.AdIcons[0].activeSelf);
            Assert.IsTrue(bar.Captions[0].text.Contains(inv.Count(kind).ToString()));
        }

        [UnityTest]
        public IEnumerator Booster_Adblock_HidesIcon_CaptionDash()
        {
            var local = new LocalPlatform { Adblock = true };
            Platform.Use(local);
            int n = BoosterCatalog.RewardedKinds.Count;
            var bar = BuildBar(n);
            yield return null;
            yield return null;
            var inv = _holder.GetComponent<BoosterController>().Inventory;
            var kind = BoosterCatalog.RewardedKinds[0];
            while (inv.Count(kind) > 0) inv.TryUse(kind);
            bar.Refresh();
            Assert.IsFalse(bar.AdIcons[0].activeSelf);
            Assert.IsTrue(bar.Captions[0].text.EndsWith("\n-"));
        }
    }
}
