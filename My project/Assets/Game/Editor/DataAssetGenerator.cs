using System.IO;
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
