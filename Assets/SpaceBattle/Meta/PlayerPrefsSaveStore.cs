using UnityEngine;

namespace SpaceBattle.Meta
{
    /// <summary>PlayerPrefs-backed save store. Works on Android, iOS and WebGL.</summary>
    public sealed class PlayerPrefsSaveStore : ISaveStore
    {
        public bool Has(string key) => PlayerPrefs.HasKey(key);
        public string GetString(string key, string fallback = null) => PlayerPrefs.GetString(key, fallback);
        public void SetString(string key, string value) => PlayerPrefs.SetString(key, value);
        public void Delete(string key) => PlayerPrefs.DeleteKey(key);
        public void Flush() => PlayerPrefs.Save();
    }
}
