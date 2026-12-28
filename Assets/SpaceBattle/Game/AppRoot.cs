using UnityEngine;
using SpaceBattle.Game.Services;
using SpaceBattle.Game.UI;
using SpaceBattle.Meta;

namespace SpaceBattle.Game
{
    /// <summary>
    /// The playable app entry point: creates the services and the UI, then hands over
    /// to ScreenRouter. Auto-spawns on Play so no scene setup is required; it can also
    /// be placed on a GameObject manually.
    /// </summary>
    public sealed class AppRoot : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot()
        {
            if (FindFirstObjectByType<AppRoot>() != null) return;
            var go = new GameObject("Star Draft App");
            DontDestroyOnLoad(go);
            go.AddComponent<AppRoot>();
        }

        void Start()
        {
            var ui = UiRoot.Create(transform);
            Sfx.Init(gameObject);

            var content = GameContent.Load();
            if (content == null)
            {
                ErrorScreen.Build(ui.Host);
                return;
            }

            var profiles = new ProfileService(new PlayerPrefsSaveStore(), content.Db, content.Balance);
            new ScreenRouter(ui, content, profiles, new LogAnalyticsService()).ShowHangar();
        }
    }
}
