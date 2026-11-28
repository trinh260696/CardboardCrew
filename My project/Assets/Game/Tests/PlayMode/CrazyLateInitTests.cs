using System;
using System.Collections.Generic;
using System.Linq;
using CardboardCrew.Core;
using CardboardCrew.Game;
using NUnit.Framework;
using UnityEngine;

namespace CardboardCrew.Tests.PlayMode
{
    public class CrazyLateInitTests
    {
        sealed class Fake : ICrazyBackend
        {
            public bool IsInitialized { get; set; }
            Action _initDone;
            public readonly Dictionary<string, string> Data = new Dictionary<string, string>();
            public void Init(Action done) => _initDone = done;
            public void HasAdblock(Action<bool> cb) { }
            public void GameplayStart() { }
            public void GameplayStop() { }
            public void HappyTime() { }
            public void RequestAd(bool r, Action s, Action<string> e, Action f) { }
            void Need() { if (!IsInitialized) throw new InvalidOperationException("SDK not initialized"); }
            public bool HasKey(string k) { Need(); return Data.ContainsKey(k); }
            public string GetString(string k, string fb) { Need(); return Data.TryGetValue(k, out var v) ? v : fb; }
            public void SetString(string k, string v) { Need(); Data[k] = v; }
            public void DeleteKey(string k) { Need(); Data.Remove(k); }
            public void CompleteInit() { IsInitialized = true; _initDone?.Invoke(); }
        }

        GameObject _go;

        [TearDown]
        public void TearDown()
        {
            if (_go != null) UnityEngine.Object.Destroy(_go);
            BoosterController.ResetDefaults();
            Platform.ResetForTests();
            SaveService.ResetForTests();
        }

        static IGamePlatform NewPlatform(Fake f)
        {
            var t = AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
                .First(x => x.Name == "CrazyGamesPlatform");
            return (IGamePlatform)Activator.CreateInstance(t, f);
        }

        [Test]
        public void LiveBoosterController_ReloadsCloudCounts_ThenUseDoesNotWipeThem()
        {
            var f = new Fake();
            f.Data[SaveService.BoostersKey] = "TrapBat=3";
            var p = NewPlatform(f);
            Platform.Use(p);
            p.Init(null);

            _go = new GameObject("player");
            var c = _go.AddComponent<BoosterController>(); // loaded before the SDK answered: empty
            c.Inventory.Add(BoosterKind.TrapBat);           // +1 earned pre-init
            SaveService.SaveBoosters(c.Inventory.Serialize());
            int changed = 0; c.Inventory.Changed += () => changed++;

            f.CompleteInit();

            Assert.AreEqual(3, c.Inventory.Count(BoosterKind.TrapBat));
            Assert.Greater(changed, 0, "HUD is notified");
            Assert.IsTrue(c.Inventory.TryUse(BoosterKind.TrapBat));
            SaveService.SaveBoosters(c.Inventory.Serialize()); // what BoosterController.Save does
            Assert.AreEqual(2, BoosterInventory.Deserialize(f.Data[SaveService.BoostersKey]).Count(BoosterKind.TrapBat));
        }

        [Test]
        public void NoPendingWrites_StillReloadsProgressAndBoostersFromCloud()
        {
            var f = new Fake();
            f.Data[SaveService.ProgressKey] = new ProgressData { HighestUnlockedLevel = 5 }.ToJson();
            f.Data[SaveService.BoostersKey] = "TrapBat=3";
            var p = NewPlatform(f);
            Platform.Use(p);
            p.Init(null);

            _go = new GameObject("player");
            var c = _go.AddComponent<BoosterController>();
            Assert.AreEqual(0, SaveService.Progress.HighestUnlockedLevel);
            Assert.AreEqual(0, c.Inventory.Count(BoosterKind.TrapBat));

            f.CompleteInit();

            Assert.AreEqual(5, SaveService.Progress.HighestUnlockedLevel);
            Assert.AreEqual(3, c.Inventory.Count(BoosterKind.TrapBat));
        }
    }
}
