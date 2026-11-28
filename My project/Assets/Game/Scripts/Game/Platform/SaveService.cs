using CardboardCrew.Core;
using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>Reads / writes progress and the booster inventory through the platform key-value store.</summary>
    public static class SaveService
    {
        public const string ProgressKey = "cc.progress";
        public const string BoostersKey = "cc.boosters";

        static ProgressData _progress;

        static IKeyValueStore Store => Platform.Current.Store;

        /// <summary>Current progress; loaded from the store on first access.</summary>
        public static ProgressData Progress
        {
            get
            {
                if (_progress == null) Load();
                return _progress;
            }
        }

        /// <summary>Reads progress from the store (call once the platform is ready, before any write).</summary>
        public static void Load() => _progress = ReadStored();

        static ProgressData ReadStored() => ProgressData.FromJson(Store.GetString(ProgressKey, ""));

        /// <summary>Writes progress, first merging the stored unlock (highest wins) so a newer value is never overwritten.</summary>
        public static void SaveProgress()
        {
            var p = Progress;
            var stored = ReadStored();
            p.Unlock(stored.HighestUnlockedLevel);
            p.TutorialSeen |= stored.TutorialSeen;
            Store.SetString(ProgressKey, p.ToJson());
        }

        public static string LoadBoosters() => Store.GetString(BoostersKey, "");

        public static void SaveBoosters(string data) => Store.SetString(BoostersKey, data ?? "");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnLoad() => ResetForTests();

        /// <summary>Drops the cached progress so the next access reloads from the current platform store.</summary>
        public static void Invalidate() => _progress = null;

        public static void ResetForTests() => Invalidate();
    }
}
