namespace SpaceBattle.Game.Services
{
    /// <summary>Where game events go. Swap the implementation in AppRoot to connect an analytics SDK.</summary>
    public interface IAnalyticsService
    {
        void Track(string name, params (string key, object value)[] details);
    }
}
