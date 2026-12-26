using NUnit.Framework;
using SpaceBattle.Game.UI;

namespace SpaceBattle.Tests
{
    public class ScreenLayoutTests
    {
        [TestCase(1080, 1920, ScreenLayout.Portrait)]
        [TestCase(1920, 1080, ScreenLayout.Landscape)]
        [TestCase(1024, 768, ScreenLayout.Landscape)]
        [TestCase(768, 1024, ScreenLayout.Portrait)]
        [TestCase(2400, 1080, ScreenLayout.Landscape)]
        public void TheShapeOfTheWindowDecides(int width, int height, ScreenLayout expected)
        {
            Assert.AreEqual(expected, ScreenLayouts.Choose(ScreenLayout.Portrait, width, height));
            Assert.AreEqual(expected, ScreenLayouts.Choose(ScreenLayout.Landscape, width, height));
        }

        [Test]
        public void AroundASquareTheLayoutStays()
        {
            foreach (var current in new[] { ScreenLayout.Portrait, ScreenLayout.Landscape })
                for (int width = 950; width <= 1050; width += 10)
                    Assert.AreEqual(current, ScreenLayouts.Choose(current, width, 1000));
        }
    }
}
