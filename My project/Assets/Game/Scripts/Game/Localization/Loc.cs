using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CardboardCrew.Core;
using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>
    /// Runtime text lookup. Languages are the TextAssets in Resources/Localization (file name = language code, e.g.
    /// en.txt, vi.txt): adding a language is adding a file. English is the default and the fallback for any missing
    /// text. The language is the player's saved choice, else the platform locale (CrazyGames SDK systemInfo.locale),
    /// else English.
    /// </summary>
    public static class Loc
    {
        public const string ResourceFolder = "Localization";
        public const string Fallback = "en";

        /// <summary>Locale of the player ("vi-VN"); the CrazyGames installer swaps in the SDK's systemInfo.locale.</summary>
        public static Func<string> LocaleSource = DeviceLocale;
        /// <summary>The language the player picked in the menu ("" = automatic).</summary>
        public static Func<string> SavedChoiceSource = () => SaveService.Progress.Language;
        public static Action<string> SaveChoice = SaveToProgress;

        public static event Action Changed;

        static Dictionary<string, Dictionary<string, string>> _tables;
        static List<string> _languages;
        static string _current;

        /// <summary>Shipped language codes, English first, then alphabetical.</summary>
        public static IReadOnlyList<string> Languages { get { EnsureTables(); return _languages; } }

        public static string Current { get { EnsureCurrent(); return _current; } }

        public static string Get(string key)
        {
            EnsureCurrent();
            // An empty translation counts as missing, so a half-finished file falls back to English instead of blanks.
            if (_tables.TryGetValue(_current, out var t) && t.TryGetValue(key, out var s) && s.Length > 0) return s;
            if (_tables.TryGetValue(Fallback, out var en) && en.TryGetValue(key, out s) && s.Length > 0) return s;
            return key;
        }

        public static string Format(string key, params object[] args)
        {
            var pattern = Get(key);
            try { return string.Format(CultureInfo.InvariantCulture, pattern, args); }
            catch (FormatException) { return pattern; } // a typo in a translation file must never break the game
        }

        /// <summary>Re-picks the language from the saved choice and the locale (call once the platform and save are ready).</summary>
        public static void Refresh()
        {
            EnsureTables();
            string saved = null, locale = null;
            try { saved = SavedChoiceSource?.Invoke(); } catch (Exception e) { Debug.LogException(e); }
            try { locale = LocaleSource?.Invoke(); } catch (Exception e) { Debug.LogException(e); }
            Apply(LocalizationTable.Pick(saved, locale, _languages, Fallback));
        }

        /// <summary>Switches language without saving; unknown codes mean English.</summary>
        public static void Apply(string code)
        {
            EnsureTables();
            var next = _languages.Contains(code) ? code : Fallback;
            if (next == _current) return;
            _current = next;
            Changed?.Invoke();
        }

        /// <summary>The player's choice: applied and saved.</summary>
        public static void SetLanguage(string code)
        {
            Apply(code);
            SaveChoice?.Invoke(_current);
        }

        /// <summary>Menu button: the next shipped language, wrapping around.</summary>
        public static void Next()
        {
            EnsureCurrent();
            int i = _languages.IndexOf(_current);
            SetLanguage(_languages[(i + 1) % _languages.Count]);
        }

        static void EnsureCurrent()
        {
            if (_current == null) Refresh();
        }

        static void EnsureTables()
        {
            if (_tables != null) return;
            var tables = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
            foreach (var asset in Resources.LoadAll<TextAsset>(ResourceFolder))
                tables[asset.name.ToLowerInvariant()] = LocalizationTable.Parse(asset.text);
            SetTables(tables);
        }

        static void SetTables(Dictionary<string, Dictionary<string, string>> tables)
        {
            if (!tables.ContainsKey(Fallback)) tables[Fallback] = new Dictionary<string, string>();
            _tables = tables;
            _languages = tables.Keys.OrderBy(k => k == Fallback ? 0 : 1).ThenBy(k => k, StringComparer.Ordinal).ToList();
        }

        static void SaveToProgress(string code)
        {
            SaveService.Progress.Language = code;
            SaveService.SaveProgress();
        }

        /// <summary>Best guess from the device when no platform locale is available (Editor, local builds).</summary>
        static string DeviceLocale()
        {
            switch (Application.systemLanguage)
            {
                case SystemLanguage.Vietnamese: return "vi";
                case SystemLanguage.French: return "fr";
                case SystemLanguage.German: return "de";
                case SystemLanguage.Spanish: return "es";
                case SystemLanguage.Portuguese: return "pt";
                case SystemLanguage.Italian: return "it";
                case SystemLanguage.Russian: return "ru";
                case SystemLanguage.Japanese: return "ja";
                case SystemLanguage.Korean: return "ko";
                case SystemLanguage.Chinese:
                case SystemLanguage.ChineseSimplified:
                case SystemLanguage.ChineseTraditional: return "zh";
                case SystemLanguage.Indonesian: return "id";
                case SystemLanguage.Thai: return "th";
                case SystemLanguage.Turkish: return "tr";
                case SystemLanguage.Polish: return "pl";
                case SystemLanguage.Dutch: return "nl";
                default: return "en";
            }
        }

        public static void UseTablesForTests(Dictionary<string, Dictionary<string, string>> tables)
        {
            SetTables(tables);
            _current = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetForTests()
        {
            _tables = null;
            _languages = null;
            _current = null;
            Changed = null;
            LocaleSource = DeviceLocale;
            SavedChoiceSource = () => SaveService.Progress.Language;
            SaveChoice = SaveToProgress;
        }
    }
}
