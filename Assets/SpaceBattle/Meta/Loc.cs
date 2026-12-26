using System.Collections.Generic;

namespace SpaceBattle.Meta
{
    /// <summary>
    /// Minimal runtime localization: a current language and a key -> string table.
    /// Tr returns the key itself if missing (so gaps are visible, never crash).
    /// Strings are kept in LocData; data-authored content (ship names and
    /// descriptions) is routed through "ship.{id}.*" keys so the whole UI switches language at once.
    /// </summary>
    public static class Loc
    {
        public static string Language { get; private set; } = "en";
        static Dictionary<string, string> table = Table("en");

        public static void SetLanguage(string lang)
        {
            Language = lang == "ru" ? "ru" : "en";
            table = Table(Language);
        }

        static Dictionary<string, string> Table(string lang) => lang == "ru" ? LocData.Ru : LocData.En;

        /// <summary>Every key the given language has a string for.</summary>
        public static IReadOnlyCollection<string> Keys(string lang) => Table(lang).Keys;

        /// <summary>Tr for optional keys: false when the current language has no such string.</summary>
        public static bool TryTr(string key, out string value) => table.TryGetValue(key, out value);

        public static string Tr(string key)
            => TryTr(key, out var value) ? value : key;

        public static string Tr(string key, params object[] args)
            => string.Format(Tr(key), args);
    }
}
