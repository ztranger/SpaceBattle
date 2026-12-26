using System.Collections.Generic;

namespace SpaceBattle.Meta
{
    /// <summary>
    /// Minimal runtime localization: a current language and a key -> string table.
    /// Tr returns the key itself if missing (so gaps are visible, never crash).
    /// Strings are kept in LocData; data-authored content (ship names) is routed
    /// through "ship.{id}.name" keys so the whole UI switches language at once.
    /// </summary>
    public static class Loc
    {
        public static string Language { get; private set; } = "en";
        static Dictionary<string, string> table = LocData.En;

        public static void SetLanguage(string lang)
        {
            Language = lang == "ru" ? "ru" : "en";
            table = Language == "ru" ? LocData.Ru : LocData.En;
        }

        public static string Tr(string key)
            => table.TryGetValue(key, out var value) ? value : key;

        public static string Tr(string key, params object[] args)
            => string.Format(Tr(key), args);
    }
}
