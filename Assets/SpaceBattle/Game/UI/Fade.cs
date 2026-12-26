using UnityEngine;
using UnityEngine.UI;

namespace SpaceBattle.Game.UI
{
    /// <summary>A quick fade-in overlay played on screen transitions, then self-destructs.</summary>
    public sealed class Fade : MonoBehaviour
    {
        Image img;
        float t;

        public static void Play(RectTransform host)
        {
            var rt = UiFactory.Node("Fade", host, 0, 0, 1080, 1920);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var image = rt.gameObject.AddComponent<Image>();
            image.color = Theme.Ink;
            image.raycastTarget = false; // never block input during the fade
            rt.gameObject.AddComponent<Fade>().img = image;
        }

        void Update()
        {
            t += Time.deltaTime * 5.5f; // ~0.18s
            var c = img.color;
            c.a = Mathf.Clamp01(1f - t);
            img.color = c;
            if (t >= 1f) Destroy(gameObject);
        }
    }
}
