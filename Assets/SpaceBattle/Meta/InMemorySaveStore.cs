using System.Collections.Generic;

namespace SpaceBattle.Meta
{
    /// <summary>Save store that never touches the device. For tests and smoke runs.</summary>
    public sealed class InMemorySaveStore : ISaveStore
    {
        readonly Dictionary<string, string> values = new Dictionary<string, string>();

        public bool Has(string key) => values.ContainsKey(key);
        public string GetString(string key, string fallback = null) => values.TryGetValue(key, out var value) ? value : fallback;
        public void SetString(string key, string value) => values[key] = value;
        public void Delete(string key) => values.Remove(key);
        public void Flush() { }
    }
}
