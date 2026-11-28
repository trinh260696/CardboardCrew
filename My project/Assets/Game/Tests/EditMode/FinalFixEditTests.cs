using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using CardboardCrew.Game;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CardboardCrew.Tests.EditMode
{
    /// <summary>Regression tests for the final whole-branch review of the platform / flow / audio plan.</summary>
    public class FinalFixEditTests
    {
        sealed class Fake : ICrazyBackend
        {
            public bool IsInitialized { get; set; }
            Action _initDone;
            public int Starts;
            public readonly Dictionary<string, string> Data = new Dictionary<string, string>();
            public void Init(Action done) => _initDone = done;
            public void HasAdblock(Action<bool> cb) { }
            public void GameplayStart() => Starts++;
            public void GameplayStop() { }
            public void HappyTime() { }
            public void RequestAd(bool r, Action s, Action<string> e, Action f) { }
            public bool HasKey(string k) => Data.ContainsKey(k);
            public string GetString(string k, string fb) => Data.TryGetValue(k, out var v) ? v : fb;
            public void SetString(string k, string v) => Data[k] = v;
            public void DeleteKey(string k) => Data.Remove(k);
            public void CompleteInit() { IsInitialized = true; _initDone?.Invoke(); }
        }

        static Type Find(string name) =>
            AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
                .First(t => t.Name == name);

        [TearDown]
        public void Reset() { Platform.ResetForTests(); SaveService.ResetForTests(); GameFlow.ResetForTests(); }

        // 2 ---------------------------------------------------------------------------------------------

        [Test]
        public void Init_ThrowingReloadedSubscriber_StillReplaysGameplayAndCallsDone()
        {
            var f = new Fake();
            var p = (IGamePlatform)Activator.CreateInstance(Find("CrazyGamesPlatform"), f);
            Platform.Use(p);
            bool done = false, otherCalled = false;
            Action bad = () => throw new InvalidOperationException("subscriber boom");
            Action good = () => otherCalled = true;
            SaveService.Reloaded += bad;
            SaveService.Reloaded += good;
            try
            {
                p.GameplayStart(); // before the SDK was ready
                p.Init(() => done = true);
                LogAssert.Expect(LogType.Exception, new Regex("subscriber boom"));
                f.CompleteInit();
            }
            finally { SaveService.Reloaded -= bad; SaveService.Reloaded -= good; }
            Assert.IsTrue(done, "done must always run");
            Assert.AreEqual(1, f.Starts, "gameplay replay must always run");
            Assert.IsTrue(otherCalled, "other subscribers still run");
        }

        // 6 ---------------------------------------------------------------------------------------------

        [Test]
        public void LocalPlatform_AdsDisabled_ErrorsInsteadOfGranting()
        {
            var lp = new LocalPlatform { AdsDisabledOverride = true };
            string err = null; bool started = false, finished = false;
            lp.RequestRewarded(() => started = true, e => err = e, () => finished = true);
            Assert.AreEqual("adsDisabled", err);
            Assert.IsFalse(started);
            Assert.IsFalse(finished);
            err = null;
            lp.RequestMidgame(() => started = true, e => err = e, () => finished = true);
            Assert.AreEqual("adsDisabled", err);
            Assert.IsFalse(finished);
        }

        [Test]
        public void LocalPlatform_Default_StillFakesAdsInEditor()
        {
            var lp = new LocalPlatform(); // default: decided by Application.isEditor
            bool finished = false;
            lp.RequestRewarded(null, e => Assert.Fail(e), () => finished = true);
            Assert.IsTrue(finished);
        }

        // 7 ---------------------------------------------------------------------------------------------

        [Test]
        public void GameFlow_HasSubsystemRegistrationReset_ClearingStaticState()
        {
            const BindingFlags all = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
            var t = typeof(GameFlow);
            var reset = t.GetMethods(all).FirstOrDefault(m =>
                m.GetCustomAttribute<RuntimeInitializeOnLoadMethodAttribute>() is RuntimeInitializeOnLoadMethodAttribute a &&
                a.loadType == RuntimeInitializeLoadType.SubsystemRegistration);
            Assert.IsNotNull(reset, "GameFlow needs a SubsystemRegistration reset for domain-reload-off play mode");
            t.GetField("_inLevel", all).SetValue(null, true);
            t.GetField("_endHandled", all).SetValue(null, true);
            t.GetProperty("CurrentLevel", all).GetSetMethod(true).Invoke(null, new object[] { 3 });
            reset.Invoke(null, null);
            Assert.IsFalse((bool)t.GetField("_inLevel", all).GetValue(null));
            Assert.IsFalse((bool)t.GetField("_endHandled", all).GetValue(null));
            Assert.AreEqual(0, GameFlow.CurrentLevel);
        }

        // 1a --------------------------------------------------------------------------------------------

        [Test]
        public void Sandbox_PausePanel_IsFullScreenRaycastBlocker()
        {
            EditorSceneManager.OpenScene("Assets/Game/Scenes/Sandbox.unity", OpenSceneMode.Single);
            var pause = Resources.FindObjectsOfTypeAll<PauseMenu>().First(m => m.gameObject.scene.IsValid());
            Assert.IsNotNull(pause.Panel);
            var rt = (RectTransform)pause.Panel.transform;
            Assert.AreEqual(Vector2.zero, rt.anchorMin);
            Assert.AreEqual(Vector2.one, rt.anchorMax);
            Assert.AreEqual(Vector2.zero, rt.offsetMin);
            Assert.AreEqual(Vector2.zero, rt.offsetMax);
            Assert.IsTrue(pause.Panel.GetComponent<Image>().raycastTarget);
        }
    }
}
