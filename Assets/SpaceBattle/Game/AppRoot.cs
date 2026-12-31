using System.Collections;
using UnityEngine;
using SpaceBattle.Data;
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

        Reminders reminders; // null where the device cannot remind

        IEnumerator Start()
        {
            var ui = UiRoot.Create(transform);
            Sfx.Init(gameObject);

            FleetLoading loading = null;
            GameContent content;
            if (Application.platform == RuntimePlatform.WebGLPlayer)
            {
                // The browser is still showing its own loader over the canvas.
                content = GameContent.Load();
            }
            else
            {
                Loc.SetLanguage(Application.systemLanguage == SystemLanguage.Russian ? "ru" : "en");
                loading = FleetLoading.Create(ui);
                var ships = Resources.LoadAsync<ShipDatabase>("ShipDatabase");
                while (!ships.isDone)
                {
                    loading.Target = .6f * ships.progress;
                    yield return null;
                }
                loading.Target = .6f;
                yield return null;
                content = GameContent.Load(ships.asset as ShipDatabase);
            }
            if (content == null)
            {
                if (loading != null) Destroy(loading.gameObject);
                ErrorScreen.Build(ui.Host);
                ui.BackPressed += AppExit.Minimize;
                yield break;
            }

            var profiles = new ProfileService(new PlayerPrefsSaveStore(), content.Db, content.Balance);
            Options.Apply(profiles);
            if (loading != null)
            {
                loading.Target = .8f;
                yield return null;
            }
            var device = Notifications();
            if (device != null) reminders = new Reminders(profiles, device);
            new ScreenRouter(ui, content, profiles, new LogAnalyticsService(), reminders, AppExit.Minimize).ShowHangar();
            reminders?.Update();
            if (loading == null) yield break;
            loading.Target = 1;
            while (!loading.Finished) yield return null;
            Destroy(loading.gameObject);
        }

        /// <summary>Phones may never say that the app is closing, so the plan is made each time it hides and again when it returns.</summary>
        void OnApplicationPause(bool paused) => reminders?.Update();

        INotificationService Notifications()
        {
#if UNITY_EDITOR
            return new LogNotificationService();
#elif UNITY_ANDROID || UNITY_IOS
            return new MobileNotificationService(this);
#else
            return null;
#endif
        }
    }
}
