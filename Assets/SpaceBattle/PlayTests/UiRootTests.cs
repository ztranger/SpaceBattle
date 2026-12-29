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

        [Test]
        public void SafeHeightChangesWithoutTurningAndScalesOnlyOnce()
        {
            parent = new GameObject("Safe height");
            var ui = UiRoot.Create(parent.transform);
            ui.enabled = false;
            ui.ApplySafeArea(new Rect(0, 0, 1080, 1920), 1080, 1920);
            int redraws = 0;
            ui.LayoutChanged += () => redraws++;

            ui.ApplySafeArea(new Rect(0, 0, 1080, 2204), 1080, 2340);
            Assert.AreEqual(new Vector2(1080, 2204), ui.Host.rect.size);
            Assert.AreEqual(1, redraws);

            // Same usable aspect at another density, with a bottom gesture area and side insets.
            var safe = new Rect(10, 18, 540, 1102);
            ui.ApplySafeArea(safe, 570, 1170);
            var inset = (RectTransform)ui.Host.parent;
            Assert.AreEqual(new Vector2(10f / 570, 18f / 1170), inset.anchorMin);
            Assert.AreEqual(new Vector2(550f / 570, 1120f / 1170), inset.anchorMax);
            Assert.AreEqual(0.5f, ui.GetComponent<CanvasScaler>().scaleFactor);
            Assert.AreEqual(new Vector2(1080, 2204), ui.Host.rect.size);
            Assert.AreEqual(1, redraws, "A scale or offset change alone should keep the existing screen");

            ui.ApplySafeArea(new Rect(0, 36, 1080, 2168), 1080, 2340);
            ui.ApplySafeArea(new Rect(0, 36, 1080, 2168), 1080, 2340);
            ui.ApplySafeArea(Rect.zero, 0, 0);
            Assert.AreEqual(new Vector2(1080, 2168), ui.Host.rect.size);
            Assert.AreEqual(2, redraws);
        }

        [TestCase(768, 1024)]
        [TestCase(2400, 1080)]
        [TestCase(1536, 1152)]
        [TestCase(720, 1559)]
        public void FullSafeHeightFitsWithoutCroppingTheDesign(int width, int height)
        {
            parent = new GameObject("Safe bounds");
            var ui = UiRoot.Create(parent.transform);
            ui.ApplySafeArea(new Rect(0, 0, width, height), width, height);
            var size = ui.Host.rect.size;
            float scale = ui.GetComponent<CanvasScaler>().scaleFactor;
            Assert.AreEqual(ui.Layout.DesignSize().x, size.x);
            Assert.GreaterOrEqual(size.y, ui.Layout.DesignSize().y);
            Assert.LessOrEqual(size.x * scale, width + 0.01f);
            Assert.AreEqual(height, size.y * scale, 0.01f);
        }
    }
}
