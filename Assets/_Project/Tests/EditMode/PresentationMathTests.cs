using NUnit.Framework;
using RogueLikeGame.UI;

namespace RogueLikeGame.Tests.EditMode
{
    public class PresentationMathTests
    {
        [Test]
        public void GroundMaskKeepsCenterAndFadesToTransparent()
        {
            Assert.AreEqual(1f, PresentationMath.GroundFade(.5f));
            Assert.AreEqual(.5f, PresentationMath.GroundFade(.79f), .001f);
            Assert.AreEqual(0f, PresentationMath.GroundFade(1f));
            Assert.AreEqual(0f, PresentationMath.GroundFade(1.42f));
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(4)]
        public void WalkRampsOnlyAtTheEnds(int speed)
        {
            const float length = 460, duration = 2.1f;
            float previous = 0;
            for (int i = 1; i * speed <= 126; i++)
            {
                float t = i * speed / 60f;
                float position = length * PresentationMath.WalkProgress(t, duration);
                Assert.That(position, Is.GreaterThan(previous));
                Assert.That((position - previous) * 1.5f / speed, Is.LessThan(6f));
                if (t >= .18f && t <= 2)
                    Assert.AreEqual(230 * speed / 60f, position - previous, .001f);
                previous = position;
            }
            Assert.AreEqual(1, PresentationMath.WalkProgress(duration, duration));
        }

        [TestCase(50, 100, 25, 50, 25, 25)]
        [TestCase(75, 100, 50, 60, 40, 25)]
        [TestCase(250, 250, 0, 100, 0, 25)]
        [TestCase(250, 250, 250, 50, 50, 50)]
        [TestCase(0, 520, 0, 0, 0, 50)]
        public void HealthAndShieldShareOneScale(int health, int maximum, int shield, int lifePixels, int shieldPixels, int tick)
        {
            var bar = PresentationMath.HealthTrack(health, maximum, shield, 100);
            Assert.AreEqual(lifePixels, bar.life, .001f);
            Assert.AreEqual(shieldPixels, bar.shield, .001f);
            Assert.AreEqual(tick, bar.step);
        }

        [TestCase(64, 32)]
        [TestCase(22, 22)]
        [TestCase(58, 80)]
        public void IdleScalePreservesVisibleHeight(int target, int idle)
        {
            Assert.AreEqual(target, idle * PresentationMath.IdleScale(target, idle), .001f);
        }

        [TestCase(46, 68f * 46 / 47)]
        [TestCase(51, 68)]
        [TestCase(40, 65)]
        public void PawnBreathesWithinBoardLimits(int pose, float expected)
        {
            Assert.AreEqual(expected, pose * PresentationMath.IdleScale(68, 47, pose, 65), .001f);
        }

        [Test]
        public void ContactSamplesReleaseThenRecovery()
        {
            Assert.AreEqual(.11f, PresentationMath.StrikeTime(.3f, .6f, .22f, .62f), .0001f);
            Assert.AreEqual(.22f, PresentationMath.StrikeTime(.6f, .6f, .22f, .62f), .0001f);
            Assert.AreEqual(.56f, PresentationMath.StrikeTime(.85f, .75f, .46f, .9f), .0001f);
            Assert.AreEqual(.6f, PresentationMath.StrikeTime(.6f, .6f, 0, .62f));
        }

        [Test]
        public void ImpactScalesWithHealthAndCapsOverkill()
        {
            Assert.AreEqual(0, PresentationMath.ImpactForce(24, 100, false, false));
            Assert.AreEqual(2.5f, PresentationMath.ImpactForce(25, 100, false, false));
            Assert.AreEqual(4, PresentationMath.ImpactForce(1, 100, true, false));
            Assert.AreEqual(5, PresentationMath.ImpactForce(0, 100, false, true));
            Assert.AreEqual(7, PresentationMath.ImpactForce(500, 100, false, true));
        }

        [Test]
        public void HitStopUsesOnlyTheLongestAccent()
        {
            Assert.AreEqual(0, PresentationMath.HitStop(true, true, true, true, 1));
            Assert.AreEqual(0, PresentationMath.HitStop(false, false, false, false, 1));
            Assert.AreEqual(.075f, PresentationMath.HitStop(false, true, true, true, 1));
            Assert.AreEqual(.065f / 4, PresentationMath.HitStop(false, false, true, true, 4));
            Assert.AreEqual(.025f, PresentationMath.HitStop(false, false, true, false, 2));
        }

        [Test]
        public void RewardsFollowBeatsAndReachTotal()
        {
            Assert.AreEqual(0, PresentationMath.CountReward(21, 8, -.1f));
            Assert.AreEqual(2, PresentationMath.CountReward(21, 8, 0));
            Assert.AreEqual(5, PresentationMath.CountReward(21, 8, .1f));
            Assert.AreEqual(21, PresentationMath.CountReward(21, 8, .64f));
            Assert.AreEqual(1, PresentationMath.CountReward(1, 1, 0));
        }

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
