using NUnit.Framework;
using RogueLikeGame.Gameplay.Run;
using RogueLikeGame.UI;
using UnityEngine;

namespace RogueLikeGame.Tests.EditMode
{
    public class FusionUiTests
    {
        [TestCase(PrototypeGlyphs.Star)]
        [TestCase(PrototypeGlyphs.Lock)]
        [TestCase(PrototypeGlyphs.Check)]
        [TestCase(PrototypeGlyphs.Cross)]
        [TestCase(PrototypeGlyphs.Alert)]
        [TestCase(PrototypeGlyphs.Awakening)]
        public void GlyphsArePixelPerfectAndOutlined(string name)
        {
            var texture = PrototypeGlyphs.Get(name);
            var size = PrototypeGlyphs.Size(name);
            Assert.AreEqual(size.x, texture.width);
            Assert.AreEqual(size.y, texture.height);
            Assert.AreEqual(FilterMode.Point, texture.filterMode);
            Assert.AreSame(texture, PrototypeGlyphs.Get(name));
            // Contour : le bord de l'image n'a que du transparent ou la couleur de contour, jamais le motif.
            var pixels = texture.GetPixels32();
            var outline = new Color32(17, 12, 38, 255);
            for (int x = 0; x < texture.width; x++)
            {
                foreach (int y in new[] { 0, texture.height - 1 })
                {
                    var p = pixels[y * texture.width + x];
                    Assert.IsTrue(p.a == 0 || p.Equals(outline), $"{name} ({x},{y})");
                }
            }
        }

        [Test]
        public void AwakeningErrorsHaveFrenchMessages()
        {
            Assert.AreEqual(UiText.T("error.awakening_pending"), Preparation.Error(CommandError.PendingAwakening));
            Assert.AreEqual(UiText.T("error.awakening"), Preparation.Error(CommandError.Awakening));
            Assert.AreNotEqual(UiText.T("error.generic"), Preparation.Error(CommandError.PendingAwakening));
        }

        [Test]
        public void FusionAndPlacementTextsExist()
        {
            foreach (string key in new[] { "ui.fusion.onboarding", "ui.fusion.awakens", "ui.awakening.title",
                         "ui.awakening.later", "ui.lock.next", "ui.role.penalty", "ui.team.count", "ui.bench.count",
                         "ui.ready.reminder.one", "ui.ready.reminder.many", "ui.synergy.next_short" })
                Assert.AreNotEqual(key, UiText.T(key, 1, 2), key);
            StringAssert.Contains("3 fois", UiText.T("ui.fusion.onboarding"));
            StringAssert.Contains("−2", UiText.T("ui.role.penalty", "Arrière", 2));
            // Les étoiles sont des icônes dessinées : aucun glyphe ★ dans les textes de l'interface.
            foreach (string key in new[] { "ui.stars", "ui.fusion.awakens", "ui.awakening.next", "ui.awakening.title" })
                StringAssert.DoesNotContain("★", UiText.T(key, "X", 2));
        }
    }
}
