using System.IO;
using System.Linq;
using CardboardCrew.Core;
using CardboardCrew.Game;
using UnityEditor;
using UnityEngine;

namespace CardboardCrew.EditorTools
{
    /// <summary>Creates the game's data assets from code defaults. Never overwrites an asset that already exists.</summary>
    public static class DataAssetGenerator
    {
        public const string DataRoot = "Assets/Game/Data";

        [MenuItem("CardboardCrew/Generate Data Assets")]
        public static void GenerateAll()
        {
            GenerateTiers();
            GenerateNpcSkills();
            GenerateAnimationProfiles();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        public static void GenerateTiers()
        {
            for (int level = MonsterTierDefaults.MinLevel; level <= MonsterTierDefaults.MaxLevel; level++)
            {
                var path = $"{DataRoot}/Tiers/Tier{level}.asset";
                CreateIfMissing<MonsterTierProfile>(path, p => p.Data = MonsterTierDefaults.For(level));
            }
        }

        public static void GenerateNpcSkills()
        {
            CreateIfMissing<NpcSkillProfile>($"{DataRoot}/Npc/NpcSkill_Low.asset", p => p.Data = NpcSkillData.Low());
            CreateIfMissing<NpcSkillProfile>($"{DataRoot}/Npc/NpcSkill_Mid.asset", p => p.Data = NpcSkillData.Mid());
            CreateIfMissing<NpcSkillProfile>($"{DataRoot}/Npc/NpcSkill_High.asset", p => p.Data = NpcSkillData.High());
        }

        /// <summary>Character folders under Assets/MyAsset that get an animation profile (design section 8).</summary>
        public static readonly string[] AnimatedCharacters =
        {
            "char_1", "Char_2", "Char_3", "Char_4", "Char_5",
            "Enemy_2", "Enemy_3", "Enemy_4", "Enemy_5", "Shark", "Snake", "Ca_sau", "Dracula", "Bach_tuoc", "Mad_King",
            "Rua",
        };

        /// <summary>Spine art the user drew facing the other way from the player/NPC art: every enemy except Dracula.</summary>
        public static readonly string[] ArtFacesOppositeFolders =
        {
            "Enemy_2", "Enemy_3", "Enemy_4", "Enemy_5", "Shark", "Snake", "Ca_sau", "Bach_tuoc", "Mad_King",
        };

        /// <summary>Per-folder candidates that replace the defaults for one state.</summary>
        static string[] CandidatesFor(string folder, AnimKey key, string[] defaults)
        {
            if (folder == "char_1" && key == AnimKey.Die) return new[] { "attacked" }.Concat(defaults).ToArray();
            if (folder == "char_1" && key == AnimKey.Ride) return new[] { "chi_tay" };
            return defaults;
        }

        public static void GenerateAnimationProfiles()
        {
            foreach (var folder in AnimatedCharacters)
            {
                var profile = CreateIfMissing<AnimationProfile>($"{DataRoot}/Animation/Anim_{folder}.asset", p =>
                {
                    foreach (var pair in AnimationResolver.DefaultCandidates)
                        p.Entries.Add(new AnimationProfile.Entry { Key = pair.Key, Candidates = CandidatesFor(folder, pair.Key, pair.Value) });
                });
                // States added after a profile was created (e.g. Ride) are appended; existing entries keep their edits.
                foreach (var pair in AnimationResolver.DefaultCandidates)
                {
                    if (profile.Entries.Any(e => e.Key == pair.Key)) continue;
                    profile.Entries.Add(new AnimationProfile.Entry { Key = pair.Key, Candidates = CandidatesFor(folder, pair.Key, pair.Value) });
                    EditorUtility.SetDirty(profile);
                }
                // Also applied to profiles that already exist (they predate the flag); the Inspector checkbox can override it later.
                bool opposite = ArtFacesOppositeFolders.Contains(folder);
                if (profile.ArtFacesOpposite != opposite)
                {
                    profile.ArtFacesOpposite = opposite;
                    EditorUtility.SetDirty(profile);
                }
            }
            AssetDatabase.SaveAssets();
        }

        internal static T CreateIfMissing<T>(string path, System.Action<T> init) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var asset = ScriptableObject.CreateInstance<T>();
            init(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
