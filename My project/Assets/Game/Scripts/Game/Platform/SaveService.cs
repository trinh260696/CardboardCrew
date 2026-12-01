using System;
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

        /// <summary>Raised after a late-ready platform store was reconciled; live holders of saved data should re-read it.</summary>
        public static event Action Reloaded;

        /// <summary>Drops cached progress and tells live holders (e.g. the booster controller) to re-read the store.</summary>
        public static void Reload()
        {
            Invalidate();
            var handlers = Reloaded;
            if (handlers != null)
                foreach (var h in handlers.GetInvocationList())
                {
                    try { ((Action)h)(); }
                    catch (Exception e) { Debug.LogException(e); }
                }
            // The reconciled mute must reach the listener; during an ad AdService owns it and restores the new value afterwards.
            bool muted = Progress.SoundMuted;
            AdService.OnMuteChanged(muted);
            if (!AdService.Busy) AudioListener.pause = muted;
            // A late cloud save can carry the player's language, and the SDK locale is only known now.
            try { Loc.Refresh(); }
            catch (Exception e) { Debug.LogException(e); }
        }

        static bool _musicChanged;
        static bool _soundChanged;

        /// <summary>Marks that the player chose a music mute value this session (it then wins over a cloud value on reconcile).</summary>
        public static void NoteMusicMutedChanged() => _musicChanged = true;

        /// <summary>Marks that the player chose a sound mute value this session (it then wins over a cloud value on reconcile).</summary>
        public static void NoteSoundMutedChanged() => _soundChanged = true;

        /// <summary>
        /// Merges a locally held value with the one found in a late-ready store: progress takes the max unlock, ORs the tutorial flag
        /// and keeps each local mute flag only if the player changed it this session; boosters take the per-kind max (never lose one).
        /// Returns the local value for unknown keys.
        /// </summary>
        public static string Merge(string key, string cloud, string local)
        {
            if (key == ProgressKey)
            {
                var p = ProgressData.FromJson(local);
                var c = ProgressData.FromJson(cloud);
                p.Unlock(c.HighestUnlockedLevel);
                p.TutorialSeen |= c.TutorialSeen;
                if (!_musicChanged) p.MusicMuted = c.MusicMuted;
                if (!_soundChanged) p.SoundMuted = c.SoundMuted;
                if (string.IsNullOrEmpty(p.Language)) p.Language = c.Language ?? "";
                return p.ToJson();
            }
            if (key == BoostersKey)
            {
                var l = BoosterInventory.Deserialize(local);
                var c = BoosterInventory.Deserialize(cloud);
                foreach (var k in BoosterCatalog.RewardedKinds)
                    if (c.Count(k) > l.Count(k)) l.Add(k, c.Count(k) - l.Count(k));
                return l.Serialize();
            }
            return local;
        }

        public static void ResetForTests() { Invalidate(); _musicChanged = false; _soundChanged = false; }
    }
}
