using System.Collections;
using NUnit.Framework;
using SpaceBattle.Game.UI;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace SpaceBattle.PlayTests
{
    public class UiRootTests
    {
        GameObject parent;

        [TearDown]
        public void TearDown() => Object.Destroy(parent);

        [Test]
        public void MenuSpritesLoadWithTheirLayoutSettings()
        {
            parent = new GameObject("Menu art", typeof(RectTransform));
            foreach (MenuSprite item in System.Enum.GetValues(typeof(MenuSprite)))
            {
                var image = UiFactory.Art(parent.transform, 0, 0, 300, 120, item);
                Assert.IsNotNull(image.sprite, item.ToString());
                Assert.IsFalse(image.raycastTarget, item.ToString());
                if (item == MenuSprite.Launch || item == MenuSprite.Confirm ||
                    item == MenuSprite.Active || item == MenuSprite.Panel)
                {
                    Assert.AreEqual(Image.Type.Sliced, image.type, item.ToString());
                    Assert.IsTrue(image.hasBorder, item.ToString());
                }
                else Assert.IsTrue(image.preserveAspect, item.ToString());
            }
        }

        [UnityTest]
        public IEnumerator TextIsRasterizedAtItsOnScreenSizeAfterAResize()
        {
            parent = new GameObject("UiRootTest");
            var ui = UiRoot.Create(parent.transform);
            ui.enabled = false; // the test plays the role of the screen
            var text = UiFactory.Label(ui.Host, 0, 0, 1000, 100, "Star Draft", 40, Color.white);

            foreach (float scale in new[] { 0.5f, 1f, 0.75f })
            {
                float w = 1080f * scale, h = 1920f * scale;
                ui.ApplySafeArea(new Rect(0f, 0f, w, h), w, h);
                yield return null;
                Canvas.ForceUpdateCanvases();
                Assert.AreEqual(1000f * scale, text.cachedTextGenerator.rectExtents.width, 1f, $"scale {scale}");
            }
        }
    }
}
