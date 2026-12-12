using NUnit.Framework;
using RogueLikeGame.UI;

namespace RogueLikeGame.Tests.EditMode
{
    public class PresentationMathTests
    {
        [TestCase(64, 64, 184, 128, true, 2)]
        [TestCase(93, 91, 184, 128, true, 1)]
        [TestCase(64, 64, 184, 127, true, 1)]
        [TestCase(32, 22, 78, 64, false, 1)]
        [TestCase(32, 22, 184, 128, true, 2)]
        public void PortraitFitsItsSlot(int w, int h, int boxW, int boxH, bool large, int expected)
        {
            int scale = PresentationMath.PortraitScale(w, h, boxW, boxH, large);
            Assert.AreEqual(expected, scale);
            Assert.LessOrEqual(w * scale, boxW);
            Assert.LessOrEqual(h * scale, boxH);
        }

        [TestCase(32, 32, 80, 72, 2)]
        [TestCase(48, 64, 144, 192, 3)]
        [TestCase(80, 120, 120, 108, 1)]
        [TestCase(95, 48, 140, 180, 1)]
        public void FitsWholePixels(int w, int h, int boxW, int boxH, int expected) =>
            Assert.AreEqual(expected, PresentationMath.Scale(w, h, boxW, boxH));

        [Test]
        public void FeetUseLowestVisibleRow()
        {
            Assert.AreEqual(2, PresentationMath.Feet(5, 6, i => i == 14 || i == 20));
            Assert.AreEqual(0, PresentationMath.Feet(5, 6, i => false));
            Assert.AreEqual(0, PresentationMath.Feet(5, 6, i => i == 0));
        }

        [TestCase(true, false)]
        [TestCase(false, true)]
        public void ReducedEffectsSuppressHeavyHitsAndUltimates(bool reduced, bool enabled)
        {
            Assert.AreEqual(enabled, PresentationMath.Shake(reduced, true, false));
            Assert.AreEqual(enabled, PresentationMath.Shake(reduced, false, true));
            Assert.AreEqual(enabled, PresentationMath.Flash(reduced, true));
            Assert.IsFalse(PresentationMath.Flash(reduced, false));
            Assert.IsFalse(PresentationMath.Shake(reduced, false, false));
        }
    }
}
