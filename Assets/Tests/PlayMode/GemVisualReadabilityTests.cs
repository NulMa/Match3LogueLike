using System.Collections.Generic;
using Match3.Board;
using Match3.Data;
using NUnit.Framework;
using UnityEngine;

namespace Match3.Tests
{
    public class GemVisualReadabilityTests
    {
        private readonly List<Object> _createdObjects = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var createdObject in _createdObjects)
            {
                if (createdObject != null)
                    Object.DestroyImmediate(createdObject);
            }

            _createdObjects.Clear();
        }

        [Test]
        public void IconlessGemShowsColorGlyphAndRim()
        {
            var gem = CreateGem(GemColor.Blue);
            var baseRenderer = gem.GetComponent<SpriteRenderer>();

            var rim = ChildRenderer(gem.transform, "Rim");
            Assert.NotNull(rim);
            Assert.IsTrue(rim.gameObject.activeSelf);
            Assert.Less(rim.sortingOrder, baseRenderer.sortingOrder);
            Assert.Greater(rim.color.a, 0.6f);

            var glyph = ChildRenderer(gem.transform, "ColorGlyph");
            Assert.NotNull(glyph);
            Assert.IsTrue(glyph.gameObject.activeSelf);
            Assert.NotNull(glyph.sprite);
            Assert.Greater(glyph.sortingOrder, baseRenderer.sortingOrder);
            Assert.Greater(glyph.color.a, 0.85f);
        }

        [Test]
        public void SelectionHighlightUsesCyanRingDistinctFromYellowGems()
        {
            var gem = CreateGem(GemColor.Yellow);

            gem.SetHighlight(true);

            var highlight = ChildRenderer(gem.transform, "Highlight");
            Assert.NotNull(highlight);
            Assert.IsTrue(highlight.gameObject.activeSelf);
            Assert.Greater(highlight.transform.localScale.x, 1.2f);
            Assert.Greater(highlight.color.b, 0.9f);
            Assert.Greater(highlight.color.g, 0.8f);
            Assert.Less(highlight.color.r, 0.4f);
        }

        [Test]
        public void SpecialMarkersExposeDifferentSilhouettes()
        {
            var horizontal = CreateGem(GemColor.Red);
            horizontal.SetSpecialType(GemType.CrossH);
            var horizontalMarker = ChildRenderer(horizontal.transform, "SpecialMarker");
            Assert.IsTrue(horizontalMarker.gameObject.activeSelf);
            Assert.Greater(horizontalMarker.transform.localScale.x, horizontalMarker.transform.localScale.y);
            Assert.That(Mathf.Abs(horizontalMarker.transform.localEulerAngles.z), Is.LessThan(1f));

            var vertical = CreateGem(GemColor.Blue);
            vertical.SetSpecialType(GemType.CrossV);
            var verticalMarker = ChildRenderer(vertical.transform, "SpecialMarker");
            Assert.IsTrue(verticalMarker.gameObject.activeSelf);
            Assert.That(Mathf.Abs(verticalMarker.transform.localEulerAngles.z - 90f), Is.LessThan(1f));

            var rainbow = CreateGem(GemColor.Green);
            rainbow.SetSpecialType(GemType.Rainbow);
            var rainbowMarker = ChildRenderer(rainbow.transform, "SpecialMarker");
            Assert.IsTrue(rainbowMarker.gameObject.activeSelf);
            Assert.AreNotSame(horizontalMarker.sprite, rainbowMarker.sprite);
            Assert.Greater(rainbowMarker.transform.localScale.x, 0.8f);
        }

        private Gem CreateGem(GemColor color)
        {
            var data = ScriptableObject.CreateInstance<GemColorData>();
            data.Color = color;
            data.SpawnWeight = 1f;
            _createdObjects.Add(data);

            var go = new GameObject("GemVisualReadabilityGem");
            go.AddComponent<SpriteRenderer>();
            go.AddComponent<BoxCollider2D>();
            var gem = go.AddComponent<Gem>();
            gem.Initialize(data);
            _createdObjects.Add(go);
            return gem;
        }

        private static SpriteRenderer ChildRenderer(Transform root, string name)
        {
            foreach (var renderer in root.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (renderer.gameObject.name == name)
                    return renderer;
            }

            return null;
        }
    }
}
