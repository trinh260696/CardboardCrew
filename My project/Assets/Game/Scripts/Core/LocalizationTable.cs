using System;
using System.Collections.Generic;

namespace CardboardCrew.Core
{
    /// <summary>
    /// Translation file format and language choice. A language file is plain UTF-8 text, one "key = text" per line;
    /// lines starting with '#' and blank lines are ignored, "\n" in a text is a line break, and only the first '='
    /// separates key from text.
    /// </summary>
    public static class LocalizationTable
    {
        public static Dictionary<string, string> Parse(string text)
        {
            var table = new Dictionary<string, string>(StringComparer.Ordinal);
            if (string.IsNullOrEmpty(text)) return table;
            foreach (var raw in text.Split('\n'))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                var key = line.Substring(0, eq).Trim();
                if (key.Length == 0) continue;
                table[key] = line.Substring(eq + 1).Trim().Replace("\\n", "\n");
            }
            return table;
        }

        /// <summary>"vi-VN" / "vi_VN" / "VI" → "vi"; null or empty → "".</summary>
        public static string PrimaryTag(string locale)
        {
            if (string.IsNullOrWhiteSpace(locale)) return "";
            var s = locale.Trim();
            int cut = s.IndexOfAny(new[] { '-', '_' });
            return (cut > 0 ? s.Substring(0, cut) : s).ToLowerInvariant();
        }

        /// <summary>
        /// The player's saved choice when it is still shipped, otherwise the locale's language when shipped,
        /// otherwise <paramref name="fallback"/> (English): CrazyGames requires English and asks games to follow the locale.
        /// </summary>
        public static string Pick(string saved, string locale, ICollection<string> available, string fallback = "en")
        {
            if (!string.IsNullOrEmpty(saved) && available.Contains(saved)) return saved;
            var tag = PrimaryTag(locale);
            if (tag.Length > 0 && available.Contains(tag)) return tag;
            return fallback;
        }
    }
}
