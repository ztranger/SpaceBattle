using SpaceBattle.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace SpaceBattle.Game.UI
{
    // Native startup. WebGL displays the same composition in HTML while Unity downloads.
    internal sealed class FleetLoading : MonoBehaviour
    {
        readonly Image[] cells = new Image[12];
        RectTransform logo, fleet, status, swift, bastion, spark;
        CanvasGroup beam, fade;
        Text caption;
        float elapsed, progress;
        int lastPercent = -1;

        public float Target { get; set; }
        public bool Finished => fade.alpha <= 0;

        public static FleetLoading Create(UiRoot ui)
        {
            var overlay = UiFactory.FullScreen("FleetLoading", ui.transform, Theme.Ink);
            overlay.GetComponent<Image>().raycastTarget = true;
            var loading = overlay.gameObject.AddComponent<FleetLoading>();
            loading.Build();
            return loading;
        }

        void Build()
        {
            fade = gameObject.AddComponent<CanvasGroup>();
            var sky = UiFactory.Art(transform, 0, 0, 0, 0, MenuSprite.Orbit);
            var cover = sky.gameObject.AddComponent<AspectRatioFitter>();
            cover.aspectRatio = sky.sprite.rect.width / sky.sprite.rect.height;
            cover.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            UiFactory.FullScreen("Shade", transform, new Color(0, .02f, .12f, .28f));

            logo = UiFactory.Centered("Logo", transform, 860, 290);
            UiFactory.Art(logo, 0, 0, 860, 290, MenuSprite.Wordmark);
            fleet = UiFactory.Centered("Fleet", transform, 1000, 1000);
            Art("Projector", 580, 194).anchoredPosition = new Vector2(0, -377);
            var light = UiFactory.Centered("Beam", fleet, 1000, 1000);
            beam = light.gameObject.AddComponent<CanvasGroup>();
            MenuSkin.Glow(light, 500, 735, 890, 650, new Color(0, .72f, 1, .95f));
            MenuSkin.Glow(light, 500, 848, 420, 105, Color.cyan);
            for (int i = -3; i <= 3; i++)
            {
                var ray = UiFactory.Centered("Ray", light, 150, 540);
                ray.anchoredPosition = new Vector2(i * 42, -224);
                ray.localRotation = Quaternion.Euler(0, 0, -i * 13);
                MenuSkin.Glow(ray, 75, 270, 150, 540, new Color(.22f, .95f, 1, .45f));
            }
            swift = Art("Swift", 350, 509);
            bastion = Art("Bastion", 350, 509);
            spark = Art("Spark", 440, 640);

            status = UiFactory.Centered("Progress", transform, 720, 140);
            for (int i = 0; i < cells.Length; i++)
            {
                var slot = UiFactory.Panel(status, i * 60, 0, 54, 44, new Color32(23, 62, 114, 255));
                cells[i] = UiFactory.Panel(slot.transform, 0, 0, 54, 44, new Color32(255, 195, 12, 255));
                UiFactory.Panel(slot.transform, 0, 0, 54, 5, new Color(1, 1, 1, .35f));
            }
            caption = UiFactory.Label(status, -80, 60, 880, 76, "", 51, Color.white, true, TextAnchor.MiddleCenter);
            caption.gameObject.AddComponent<Shadow>();
            Draw();
        }

        RectTransform Art(string name, float width, float height)
        {
            var rect = UiFactory.Centered(name, fleet, width, height);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = Resources.Load<Sprite>("Loading/" + name);
            image.preserveAspect = true;
            image.raycastTarget = false;
            return rect;
        }

        void Update()
        {
            elapsed += Time.unscaledDeltaTime;
            // Keep the deal visible on fast devices. Never advance past completed startup work.
            progress = Mathf.MoveTowards(progress, Target, Time.unscaledDeltaTime / .88f);
            Draw();
            if (progress >= 1) fade.alpha = Mathf.MoveTowards(fade.alpha, 0, Time.unscaledDeltaTime / .22f);
        }

        void Draw()
        {
            var area = Screen.safeArea;
            bool wide = area.width >= area.height * 1.1f;
            float unit = wide ? Mathf.Min(area.width / 1960, area.height / 1090)
                              : Mathf.Min(area.width / 1000, area.height / 1750);
            float scale = GetComponentInParent<Canvas>().scaleFactor;
            Vector2 origin = (area.center - new Vector2(Screen.width, Screen.height) * .5f) / scale;
            float offset = wide ? area.width * .24f / scale : 0;
            logo.anchoredPosition = origin + new Vector2(-offset, (wide ? 120 : 590) * unit / scale);
            status.anchoredPosition = origin + new Vector2(-offset, (wide ? -140 : -680) * unit / scale);
            fleet.anchoredPosition = origin + new Vector2(offset, 0);
            logo.localScale = status.localScale = Vector3.one * (unit / scale);
            fleet.localScale = logo.localScale * (wide ? .96f : .92f);

            beam.alpha = .8f + .2f * Mathf.Sin(elapsed * 2);
            Deal(swift, .04f, -265, 26, 13);
            Deal(bastion, .17f, 265, 26, -13);
            Deal(spark, .32f, 0, 80, -3);

            int percent = Mathf.FloorToInt(progress * 100);
            if (percent == lastPercent) return;
            lastPercent = percent;
            caption.text = Loc.Tr("loading.fleet") + " " + percent + "%";
            for (int i = 0; i < cells.Length; i++)
                cells[i].rectTransform.sizeDelta = new Vector2(54 * Mathf.Clamp01(progress * cells.Length - i), 44);
        }

        void Deal(RectTransform card, float delay, float x, float y, float tilt)
        {
            float t = Mathf.Clamp01((elapsed - delay) / .52f);
            float rise = 1 - Mathf.Pow(1 - t, 3);
            float hover = 12 * Mathf.Sin(elapsed * 2.4f - delay * 6);
            card.anchoredPosition = Vector2.Lerp(new Vector2(0, -340), new Vector2(x, y + hover), rise);
            card.localRotation = Quaternion.Euler(0, 0, tilt * rise);
            card.localScale = Vector3.one * (rise + .07f * Mathf.Sin(t * Mathf.PI));
        }
    }
}
