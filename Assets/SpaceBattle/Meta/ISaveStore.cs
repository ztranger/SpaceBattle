namespace SpaceBattle.Meta
{
    /// <summary>
    /// Abstraction over persistence so the profile layer does not care whether it
    /// is backed by PlayerPrefs, a file, or cloud save. Start: PlayerPrefs.
    /// </summary>
    public interface ISaveStore
    {
        bool Has(string key);
        string GetString(string key, string fallback = null);
        void SetString(string key, string value);
        void Delete(string key);
        void Flush();
    }
}
