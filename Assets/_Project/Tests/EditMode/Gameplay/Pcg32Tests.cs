using System;
using NUnit.Framework;
using RogueLikeGame.Gameplay.Random;

namespace RogueLikeGame.Tests.EditMode.Gameplay
{
    public sealed class Pcg32Tests
    {
        [Test]
        public void NextUIntMatchesReferenceSequence()
        {
            // The official pcg32-demo publishes the first six for seed 42, stream 54.
            // The last four were calculated separately from the reference C algorithm.
            uint[] expected =
            {
                0xa15c02b7u, 0x7b47f409u, 0xba1d3330u, 0x83d2f293u, 0xbfa4784bu,
                0xcbed606eu, 0xbfc6a3adu, 0x812fff6du, 0xe61f305au, 0xf9384b90u
            };
            var rng = new Pcg32(42, 54);

            foreach (uint value in expected)
                Assert.That(rng.NextUInt(), Is.EqualTo(value));
        }

        [Test]
        public void RestoreStateRecoversDrawPositionAndForkIdentity()
        {
            var rng = new Pcg32(42, 54);
            rng.NextUInt();
            RngState saved = rng.GetState();
            uint expected = rng.NextUInt();
            uint expectedChild = rng.Fork("événement").NextUInt();

            var restored = new Pcg32(99, 1);
            restored.RestoreState(saved);

            Assert.That(restored.NextUInt(), Is.EqualTo(expected));
            Assert.That(restored.Fork("événement").NextUInt(), Is.EqualTo(expectedChild));
            Assert.That(new Pcg32(saved).NextUInt(), Is.EqualTo(expected));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Pcg32(default(RngState)));
        }

        [Test]
        public void ForksAreIndependentOfParentAndSiblingDraws()
        {
            var root = new Pcg32(42, 54);
            Pcg32 shop = root.Fork("boutique");
            Pcg32 combat = root.Fork("combat");
            uint firstCombatDraw = combat.NextUInt();
            uint secondCombatDraw = combat.NextUInt();

            for (int i = 0; i < 10; i++)
            {
                shop.NextUInt();
                root.NextUInt();
            }

            Pcg32 replay = root.Fork("combat");
            Assert.That(shop.GetState().Increment, Is.Not.EqualTo(replay.GetState().Increment));
            Assert.That(replay.NextUInt(), Is.EqualTo(firstCombatDraw));
            Assert.That(replay.NextUInt(), Is.EqualTo(secondCombatDraw));
        }

        [Test]
        public void NextIntValidatesAndRespectsExclusiveBounds()
        {
            var rng = new Pcg32(42, 54);
            Assert.Throws<ArgumentOutOfRangeException>(() => rng.NextInt(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => rng.NextInt(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => rng.NextInt(2, 2));
            Assert.Throws<ArgumentOutOfRangeException>(() => rng.NextInt(3, 2));
            Assert.That(rng.NextInt(1), Is.Zero);
            Assert.That(rng.NextInt(int.MinValue, int.MinValue + 1), Is.EqualTo(int.MinValue));
            Assert.That(rng.NextInt(int.MaxValue - 1, int.MaxValue), Is.EqualTo(int.MaxValue - 1));

            for (int i = 0; i < 128; i++)
            {
                Assert.That(rng.NextInt(7), Is.InRange(0, 6));
                Assert.That(rng.NextInt(-5, 6), Is.InRange(-5, 5));
                Assert.That(rng.NextInt(int.MinValue, int.MaxValue),
                    Is.InRange(int.MinValue, int.MaxValue - 1));
            }
        }

        [Test]
        public void NextIntRejectsDrawsBelowThreshold()
        {
            var rng = new Pcg32(42, 54);

            // Width 2^31 + 1 rejects the second reference draw and accepts the third.
            Assert.That(rng.NextInt(int.MinValue, 1), Is.EqualTo(unchecked((int)0xa15c02b6u)));
            Assert.That(rng.NextInt(int.MinValue, 1), Is.EqualTo(unchecked((int)0xba1d332fu)));
            Assert.That(rng.NextUInt(), Is.EqualTo(0x83d2f293u));
        }
    }
}
