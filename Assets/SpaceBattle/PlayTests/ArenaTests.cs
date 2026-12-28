using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using SpaceBattle.Game.UI;
using SpaceBattle.Game.View;

namespace SpaceBattle.PlayTests
{
    public class ArenaTests
    {
        GameObject root;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Arena test", typeof(Canvas));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        }

        [TearDown]
        public void TearDown() => Object.Destroy(root);

        [Test]
        public void EachLeagueHasADistinctSkyAndLandmark()
        {
            var skies = new HashSet<Texture>();
            var cells = new HashSet<Rect>();
            foreach (var arena in Arenas.ByTier)
            {
                var sky = UiFactory.Sky(root.transform, 0, 0, 1008, 1480, arena);
                Assert.IsNotNull(sky.texture, arena.Sky);
                Assert.IsTrue(skies.Add(sky.texture));
                var body = sky.transform.Find("Landmark").GetComponent<RawImage>();
                Assert.IsTrue(cells.Add(body.uvRect));
                Assert.AreEqual(body.rectTransform.rect.width, body.rectTransform.rect.height);
                foreach (var image in sky.GetComponentsInChildren<RawImage>())
                {
                    Assert.IsNotNull(image.texture, image.name);
                    Assert.IsFalse(image.raycastTarget);
                    Assert.GreaterOrEqual(image.uvRect.xMin, 0f);
                    Assert.GreaterOrEqual(image.uvRect.yMin, 0f);
                    Assert.LessOrEqual(image.uvRect.xMax, 1f);
                    Assert.LessOrEqual(image.uvRect.yMax, 1f);
                }
            }
        }

        [UnityTest]
        public IEnumerator ParallaxMovesNearerLayersFurtherWithoutMovingTheField()
        {
            var sky = UiFactory.Sky(root.transform, 36, 84, 1848, 960, Arenas.ForTier(1));
            var planet = (RectTransform)sky.transform.Find("Landmark");
            var rock = (RectTransform)sky.transform.Find("Asteroid");
            var start = sky.rectTransform.anchoredPosition;
            var far = planet.anchoredPosition;
            var near = rock.anchoredPosition;
            yield return null;
            yield return null;
            float drift = Vector2.Distance(far, planet.anchoredPosition);
            Assert.Greater(drift, 0f);
            Assert.Greater(Vector2.Distance(near, rock.anchoredPosition), drift);
            Assert.AreEqual(start, sky.rectTransform.anchoredPosition);
        }
    }
}
