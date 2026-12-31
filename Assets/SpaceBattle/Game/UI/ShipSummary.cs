using UnityEngine;
using UnityEngine.Events;
using SpaceBattle.Game.View;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>Shared header and animated preview for the ship screens.</summary>
    internal static class ShipSummary
    {
        const TextAnchor Center = TextAnchor.MiddleCenter;

        public static RectTransform Build(RectTransform host, ScreenLayout layout, GameContent content, ProfileService profiles,
            int ship, UnityAction back, string title, MenuSprite? currency = null, int balance = 0, float extraRoom = 0,
            ShipSkin? previewSkin = null, string subtitle = null)
        {
            bool wide = layout == ScreenLayout.Landscape;
            float width = host.rect.width;
            UiFactory.FullScreen("Shade", host, new Color(.01f, .03f, .08f, .32f));
            UiFactory.TextButton(host, 40, 40, 230, 82, MenuSprite.Panel, Loc.Tr("common.back"), 30, Color.white, back);
            float extra = layout.ExtraHeight(host);
            // On the replacement screen each column has its own heading.
            bool columnTitle = wide && !currency.HasValue;
            UiFactory.FitText(UiFactory.Label(host, 288, 34 + (columnTitle ? extra * .5f : 0), columnTitle ? 400 : width - 576,
                94, title, 54, Color.white, true, Center), 32);
            if (currency.HasValue)
            {
                UiFactory.Art(host, width - 116, 46, 70, 70, currency.Value);
                UiFactory.FitText(UiFactory.Label(host, width - 274, 40, 150, 82, AchievementText.Number(balance),
                    38, Theme.Sand, true, TextAnchor.MiddleRight), 21);
            }

            float top = (wide ? 136 : 150) + extra * (wide ? .5f : .28f);
            var hero = UiFactory.Node("ShipSummary", host, wide ? 8 : 60, top, 960, 592 + extraRoom);
            float centerY = 210 + extraRoom / 2;
            var def = content.Db.GetById(ship);
            var skin = previewSkin ?? ShipSkin.Of(profiles, ship);
            Color tint = skin.Trail != null ? (Color)skin.Trail.color : Theme.Ice;
            MenuSkin.Glow(hero, 480, centerY - 2, 950, 510 + extraRoom, new Color(tint.r * .4f, tint.g * .7f, tint.b, .58f));
            var lights = UiFactory.Graphic<ResultLights>("Sparks", hero, 0, 32, 960, 350 + extraRoom);
            lights.material = ShipMaterials.Glow;
            lights.color = tint;
            // Leave room for the wing tips of wide ships when rotating the exhaust away from the name.
            float size = 396 + extraRoom * .72f;
            var preview = ShipPreview.Create(hero, new Vector2(504, centerY), size, ship, content.Looks[ship], skin);
            preview.transform.localRotation = Quaternion.Euler(0, 0, -56);
            MenuSkin.Glow(hero, 480, 548 + extraRoom, 916, 326, new Color(.01f, .03f, .08f, .86f));

            UiFactory.FitText(UiFactory.Label(hero, 40, 425 + extraRoom, 880, 110, ShipText.ShipName(def), 88, Theme.Sand, true, Center), 48);
            UiFactory.FitText(UiFactory.Label(hero, 40, 538 + extraRoom, 880, 54, subtitle ?? ShipText.RoleName(def.Role),
                36, Theme.Ice, true, Center), 26);
            return hero;
        }
    }
}
