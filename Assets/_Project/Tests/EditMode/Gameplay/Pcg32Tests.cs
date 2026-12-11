using System;
using NUnit.Framework;
using RogueLikeGame.Gameplay.Random;
using UnityEngine;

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
        public void SameSeedAndStreamMatchReferenceFingerprint()
        {
            const int drawCount = 10000;
            // FNV-1a 64 over the little-endian bytes of the reference PCG32 outputs.
            const ulong expected = 0x80a8c84f6e5a0061UL;
            const ulong fnvPrime = 1099511628211UL;
            ulong fingerprint = 14695981039346656037UL;
            var first = new Pcg32(42, 54);
            var second = new Pcg32(42, 54);

            for (int i = 0; i < drawCount; i++)
            {
                uint value = first.NextUInt();
                Assert.That(second.NextUInt(), Is.EqualTo(value), $"Streams diverged at draw {i + 1}.");
                for (int shift = 0; shift < 32; shift += 8)
                    fingerprint = unchecked((fingerprint ^ ((value >> shift) & 0xFFu)) * fnvPrime);
            }

            Assert.That(fingerprint, Is.EqualTo(expected), "The 10,000-draw PCG32 fingerprint changed.");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RestoreStateRecoversDrawPositionAndForkIdentity(bool roundTripThroughJson)
        {
            var rng = new Pcg32(0xfedcba9876543210UL, 0x76543210fedcba98UL);
            for (int i = 0; i < 128; i++)
                rng.NextUInt();

            RngState saved = rng.GetState();
            if (roundTripThroughJson)
            {
                RngState decoded = JsonUtility.FromJson<RngState>(JsonUtility.ToJson(saved));
                Assert.That(decoded.State, Is.EqualTo(saved.State), "JSON round trip changed the draw state.");
                Assert.That(decoded.Increment, Is.EqualTo(saved.Increment), "JSON round trip changed the increment.");
                Assert.That(decoded.Seed, Is.EqualTo(saved.Seed), "JSON round trip changed the seed.");
                saved = decoded;
            }

            var restored = new Pcg32(99, 1);
            restored.RestoreState(saved);
            var constructed = new Pcg32(saved);

            for (int i = 0; i < 256; i++)
            {
                uint expected = rng.NextUInt();
                Assert.That(restored.NextUInt(), Is.EqualTo(expected), $"Restored stream diverged at draw {i + 1}.");
                Assert.That(constructed.NextUInt(), Is.EqualTo(expected), $"Constructed stream diverged at draw {i + 1}.");
            }

            Assert.That(restored.Fork("événement").NextUInt(), Is.EqualTo(rng.Fork("événement").NextUInt()),
                "Restoration changed the child stream.");
        }

        [Test]
        public void RestoreRejectsEvenIncrement()
        {
            var invalid = new RngState { Increment = 2 };
            Assert.Throws<ArgumentOutOfRangeException>(() => new Pcg32(invalid),
                "Construction accepted an even increment.");
            Assert.Throws<ArgumentOutOfRangeException>(() => new Pcg32(42, 54).RestoreState(invalid),
                "Restoration accepted an even increment.");
        }

        [Test]
        public void ForksAreIndependentOfParentAndSiblingDraws()
        {
            var root = new Pcg32(42, 54);
            Pcg32 shop = root.Fork("boutique");
            Pcg32 combat = root.Fork("combat");
            Assert.That(shop.GetState().Seed, Is.Not.EqualTo(combat.GetState().Seed),
                "Different keys must derive different child seeds for boutique and combat.");
            Assert.That(shop.GetState().Increment, Is.Not.EqualTo(combat.GetState().Increment),
                "Boutique and combat share a stream increment.");
            Assert.That(root.Fork("boutique").NextUInt(), Is.Not.EqualTo(root.Fork("combat").NextUInt()),
                "Boutique and combat produced the same first draw for the reference parent.");

            for (int i = 0; i < 10; i++)
            {
                shop.NextUInt();
                root.NextUInt();
            }

            Pcg32 replay = root.Fork("combat");
            for (int i = 0; i < 256; i++)
            {
                shop.NextUInt();
                Assert.That(replay.NextUInt(), Is.EqualTo(combat.NextUInt()),
                    $"Combat diverged at draw {i + 1} after draws from the parent and boutique.");
            }
        }

        [Test]
        public void ShuffleMatchesReferencePermutation()
        {
            int[] items = { 0, 1, 2, 3, 4, 5, 6, 7 };
            int[] expected = { 6, 5, 1, 3, 0, 2, 4, 7 };

            new Pcg32(42, 54).Shuffle(items);

            Assert.That(items, Is.EqualTo(expected), "The reference Fisher–Yates permutation changed.");
        }

        [Test]
        public void NextIntSamplesSignedRangeApproximatelyUniformly()
        {
            const int min = -3;
            const int max = 4;
            const int drawsPerValue = 10000;
            const int tolerance = 500;
            var counts = new int[max - min];
            var rng = new Pcg32(42, 54);

            for (int i = 0; i < drawsPerValue * counts.Length; i++)
            {
                int value = rng.NextInt(min, max);
                if (value < min || value >= max)
                    Assert.Fail($"Draw {i + 1} returned {value} outside [{min}, {max}).");
                counts[value - min]++;
            }

            for (int i = 0; i < counts.Length; i++)
            {
                Assert.That(counts[i], Is.InRange(drawsPerValue - tolerance, drawsPerValue + tolerance),
                    $"The sample count for {i + min} exceeded the 5% tolerance.");
            }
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
