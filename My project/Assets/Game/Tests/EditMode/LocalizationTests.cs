using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CardboardCrew.Core;
using CardboardCrew.Game;
using NUnit.Framework;
using UnityEngine;

namespace CardboardCrew.Tests
{
    public class LocalizationTests
    {
        [TearDown]
        public void TearDown() => Loc.ResetForTests();

        // ---- file format -----------------------------------------------------------------------------------

        [Test]
        public void Parse_KeyValueLines_CommentsBlanksAndEscapes()
        {
            var t = LocalizationTable.Parse(
                "# comment\n\nmenu.play = Play\r\n  hud.items=Items {0}/{1}  \nmulti = One\\nTwo\neq = a = b\nmenu.play = Again\nno separator line\n");
            Assert.AreEqual("Again", t["menu.play"], "a later duplicate wins");
            Assert.AreEqual("Items {0}/{1}", t["hud.items"]);
            Assert.AreEqual("One\nTwo", t["multi"]);
            Assert.AreEqual("a = b", t["eq"], "only the first '=' separates key and text");
            Assert.AreEqual(4, t.Count);
        }

        [Test]
        public void Parse_NullOrEmpty_IsEmpty()
        {
            Assert.AreEqual(0, LocalizationTable.Parse(null).Count);
            Assert.AreEqual(0, LocalizationTable.Parse("").Count);
        }

        // ---- choosing the language -------------------------------------------------------------------------

        static readonly string[] Available = { "en", "vi" };

        [TestCase(null, "vi-VN", "vi")]
        [TestCase(null, "vi", "vi")]
        [TestCase(null, "VI_vn", "vi")]
        [TestCase(null, "en-US", "en")]
        [TestCase(null, "fr-FR", "en")]   // unsupported -> English
        [TestCase(null, null, "en")]      // missing locale -> English
        [TestCase(null, "", "en")]
        [TestCase("vi", "en-US", "vi")]   // the player's own choice wins
        [TestCase("en", "vi-VN", "en")]
        [TestCase("de", "vi-VN", "vi")]   // a saved choice that is no longer shipped is ignored
        public void Pick_SavedThenLocaleThenEnglish(string saved, string locale, string expected) =>
            Assert.AreEqual(expected, LocalizationTable.Pick(saved, locale, Available));

        // ---- shipped files ---------------------------------------------------------------------------------

        static Dictionary<string, string> Shipped(string code)
        {
            var asset = Resources.Load<TextAsset>(Loc.ResourceFolder + "/" + code);
            Assert.IsNotNull(asset, $"Resources/{Loc.ResourceFolder}/{code}.txt is missing");
            return LocalizationTable.Parse(asset.text);
        }

        static IEnumerable<string> CodeKeys() =>
            typeof(L).GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(f => f.IsLiteral && f.FieldType == typeof(string))
                .Select(f => (string)f.GetRawConstantValue())
                .Concat(BoosterNames());

        static IEnumerable<string> BoosterNames() =>
            System.Enum.GetValues(typeof(BoosterKind)).Cast<BoosterKind>().Select(L.Booster);

        [Test]
        public void ShippedLanguages_IncludeEnglishAndVietnamese()
        {
            CollectionAssert.IsSupersetOf(Loc.Languages.ToList(), new[] { "en", "vi" });
            Assert.AreEqual("en", Loc.Languages[0], "English is listed first");
        }

        [TestCase("en")]
        [TestCase("vi")]
        public void ShippedFile_HasEveryKeyTheCodeUses(string code)
        {
            var t = Shipped(code);
            var missing = CodeKeys().Where(k => !t.ContainsKey(k) || string.IsNullOrWhiteSpace(t[k])).ToList();
            Assert.IsEmpty(missing, $"{code}.txt lacks: " + string.Join(", ", missing));
        }

        [Test]
        public void Vietnamese_HasNoKeysEnglishLacks()
        {
            var en = Shipped("en");
            var extra = Shipped("vi").Keys.Where(k => !en.ContainsKey(k)).ToList();
            Assert.IsEmpty(extra, "vi.txt keys not in en.txt (typos?): " + string.Join(", ", extra));
        }

        [Test]
        public void ShippedFormats_KeepTheirPlaceholders()
        {
            var en = Shipped("en");
            var vi = Shipped("vi");
            foreach (var key in new[] { L.HudItems, L.HudNpcs })
            {
                StringAssert.Contains("{0}", en[key], key);
                StringAssert.Contains("{0}", vi[key], key);
            }
            StringAssert.Contains("{1}", en[L.HudItems]);
            StringAssert.Contains("{1}", vi[L.HudItems]);
        }

        // ---- runtime lookup --------------------------------------------------------------------------------

        static void UseTables()
        {
            Loc.UseTablesForTests(new Dictionary<string, Dictionary<string, string>>
            {
                ["en"] = new Dictionary<string, string> { ["menu.play"] = "Play", ["hud.items"] = "Items {0}/{1}", ["only.en"] = "English only" },
                ["vi"] = new Dictionary<string, string> { ["menu.play"] = "Chơi", ["hud.items"] = "Vật phẩm {0}/{1}", ["only.en"] = "" },
            });
        }

        [Test]
        public void Get_EmptyTranslation_FallsBackToEnglish()
        {
            UseTables();
            Loc.Apply("vi");
            Assert.AreEqual("English only", Loc.Get("only.en"));
        }

        [Test]
        public void SaveReload_RepicksLanguage_FromALateCloudChoice()
        {
            UseTables();
            string saved = "";
            Loc.SavedChoiceSource = () => saved;
            Loc.LocaleSource = () => null;
            Loc.Refresh();
            Assert.AreEqual("en", Loc.Current);
            saved = "vi"; // the late cloud save brought the player's choice
            Platform.Use(new LocalPlatform { Store = new MemKv() }); // never read or write real PlayerPrefs
            bool paused = AudioListener.pause;
            try
            {
                SaveService.Reload();
                Assert.AreEqual("vi", Loc.Current);
            }
            finally
            {
                AudioListener.pause = paused;
                Platform.ResetForTests();
                SaveService.ResetForTests();
            }
        }

        sealed class MemKv : IKeyValueStore
        {
            readonly Dictionary<string, string> _d = new Dictionary<string, string>();
            public bool HasKey(string k) => _d.ContainsKey(k);
            public string GetString(string k, string fallback) => _d.TryGetValue(k, out var v) ? v : fallback;
            public void SetString(string k, string v) => _d[k] = v;
            public void DeleteKey(string k) => _d.Remove(k);
        }

        [Test]
        public void Get_UsesCurrentLanguage_FallsBackToEnglishThenKey()
        {
            UseTables();
            Loc.Apply("vi");
            Assert.AreEqual("Chơi", Loc.Get("menu.play"));
            Assert.AreEqual("English only", Loc.Get("only.en"));
            Assert.AreEqual("missing.key", Loc.Get("missing.key"));
            Assert.AreEqual("Vật phẩm 3/8", Loc.Format("hud.items", 3, 8));
        }

        [Test]
        public void Apply_UnknownLanguage_UsesEnglish_AndRaisesChangedOnlyOnChange()
        {
            UseTables();
            Loc.Apply("en");
            int changed = 0;
            Loc.Changed += () => changed++;
            Loc.Apply("xx");
            Assert.AreEqual("en", Loc.Current);
            Assert.AreEqual(0, changed);
            Loc.Apply("vi");
            Assert.AreEqual(1, changed);
        }

        [Test]
        public void Refresh_PicksFromSavedChoiceThenLocale()
        {
            UseTables();
            string saved = "";
            Loc.SavedChoiceSource = () => saved;
            Loc.LocaleSource = () => "vi-VN";
            Loc.Refresh();
            Assert.AreEqual("vi", Loc.Current);
            saved = "en";
            Loc.Refresh();
            Assert.AreEqual("en", Loc.Current);
            Loc.LocaleSource = () => null;
            saved = "";
            Loc.Refresh();
            Assert.AreEqual("en", Loc.Current);
        }

        [Test]
        public void Next_CyclesLanguages_AndSavesTheChoice()
        {
            UseTables();
            string saved = null;
            Loc.SaveChoice = c => saved = c;
            Loc.Apply("en");
            Loc.Next();
            Assert.AreEqual("vi", Loc.Current);
            Assert.AreEqual("vi", saved);
            Loc.Next();
            Assert.AreEqual("en", Loc.Current);
            Assert.AreEqual("en", saved);
        }

        [Test]
        public void Format_BadPattern_ReturnsTextInsteadOfThrowing()
        {
            Loc.UseTablesForTests(new Dictionary<string, Dictionary<string, string>>
            {
                ["en"] = new Dictionary<string, string> { ["bad"] = "Items {0/{1}" },
            });
            Assert.AreEqual("Items {0/{1}", Loc.Format("bad", 1, 2));
        }

        [Test]
        public void ProgressLanguage_RoundTrips_AndMergeKeepsAnExistingChoice()
        {
            var p = new ProgressData { Language = "vi" };
            Assert.AreEqual("vi", ProgressData.FromJson(p.ToJson()).Language);
            Assert.AreEqual("", ProgressData.FromJson("{\"Version\":1}").Language ?? "");

            string merged = SaveService.Merge(SaveService.ProgressKey, new ProgressData { Language = "vi" }.ToJson(), new ProgressData().ToJson());
            Assert.AreEqual("vi", ProgressData.FromJson(merged).Language, "local has no choice -> take the cloud one");
            merged = SaveService.Merge(SaveService.ProgressKey, new ProgressData { Language = "vi" }.ToJson(), new ProgressData { Language = "en" }.ToJson());
            Assert.AreEqual("en", ProgressData.FromJson(merged).Language, "a local choice wins");
        }
    }
}
