using System.Text.RegularExpressions;

namespace SpaceBattle.Meta
{
    /// <summary>What a player may be called.</summary>
    public static class PlayerName
    {
        public const int MinLength = 3;
        public const int MaxLength = 16;

        /// <summary>Only what the shipped fonts can draw, and nothing that could pass for rich text markup.</summary>
        public static bool Allows(char c)
            => c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z' || c >= 'а' && c <= 'я' || c >= 'А' && c <= 'Я'
                || c == 'ё' || c == 'Ё' || c >= '0' && c <= '9' || c == ' ' || c == '_' || c == '-';

        /// <summary>Drops the spaces around the name and the repeated ones inside.</summary>
        public static string Clean(string text) => Regex.Replace(text ?? "", " +", " ").Trim();

        /// <param name="name">As Clean returns it.</param>
        public static bool IsValid(string name)
        {
            if (name == null || name.Length < MinLength || name.Length > MaxLength || name != Clean(name)) return false;
            foreach (char c in name)
                if (!Allows(c)) return false;
            return true;
        }

        /// <summary>A name for a newcomer in the current language, e.g. "Commander 4821".</summary>
        public static string Default() => Loc.Tr("name.default", UnityEngine.Random.Range(1000, 10000));
    }
}
