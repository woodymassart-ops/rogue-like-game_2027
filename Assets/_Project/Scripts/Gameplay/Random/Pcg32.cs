using System;
using System.Collections.Generic;
using System.Text;

namespace RogueLikeGame.Gameplay.Random
{
    /// <summary>PCG32 XSH-RR with 64-bit state and 63-bit stream identifiers.</summary>
    public sealed class Pcg32
    {
        // Algorithm and seeding reference: https://www.pcg-random.org/using-pcg-c-basic.html
        private const ulong Multiplier = 6364136223846793005UL;
        private const ulong FnvOffset = 14695981039346656037UL;
        private const ulong FnvPrime = 1099511628211UL;
        private static readonly UTF8Encoding KeyEncoding = new UTF8Encoding(false, true);

        private ulong _state;
        private ulong _increment;
        private ulong _seed;

        /// <summary>Uses the low 63 bits of streamId, as in the PCG reference.</summary>
        public Pcg32(ulong seed, ulong streamId)
        {
            _seed = seed;
            _increment = (streamId << 1) | 1UL;
            // Equivalent to advancing from zero, adding the seed, then advancing again.
            _state = unchecked((_increment + seed) * Multiplier + _increment);
        }

        public Pcg32(RngState state)
        {
            RestoreState(state);
        }

        public RngState GetState()
        {
            return new RngState { State = _state, Increment = _increment, Seed = _seed };
        }

        public void RestoreState(RngState state)
        {
            if ((state.Increment & 1UL) == 0)
                throw new ArgumentOutOfRangeException(nameof(state), "The PCG increment must be odd.");

            _state = state.State;
            _increment = state.Increment;
            _seed = state.Seed;
        }

        public uint NextUInt()
        {
            unchecked
            {
                ulong previous = _state;
                _state = previous * Multiplier + _increment;
                uint xorshifted = (uint)(((previous >> 18) ^ previous) >> 27);
                int rotation = (int)(previous >> 59);
                return (xorshifted >> rotation) | (xorshifted << (int)((32u - (uint)rotation) & 31u));
            }
        }

        public int NextInt(int maxExclusive)
        {
            if (maxExclusive <= 0)
                throw new ArgumentOutOfRangeException(nameof(maxExclusive));

            return (int)NextBelow((uint)maxExclusive);
        }

        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive)
                throw new ArgumentOutOfRangeException(nameof(maxExclusive));

            // Unsigned wraparound covers widths up to uint.MaxValue across zero.
            unchecked
            {
                uint width = (uint)maxExclusive - (uint)minInclusive;
                return (int)((uint)minInclusive + NextBelow(width));
            }
        }

        public bool NextBool()
        {
            return (NextUInt() & 1u) != 0;
        }

        public bool Chance(int numerator, int denominator)
        {
            if (denominator <= 0)
                throw new ArgumentOutOfRangeException(nameof(denominator));
            if (numerator < 0 || numerator > denominator)
                throw new ArgumentOutOfRangeException(nameof(numerator));

            return NextBelow((uint)denominator) < (uint)numerator;
        }

        public void Shuffle<T>(IList<T> items)
        {
            if (items == null)
                throw new ArgumentNullException(nameof(items));

            // Fisher–Yates, with indices sampled uniformly from the remaining prefix.
            for (int i = items.Count - 1; i > 0; i--)
            {
                int j = NextInt(i + 1);
                T item = items[i];
                items[i] = items[j];
                items[j] = item;
            }
        }

        public T Pick<T>(IReadOnlyList<T> items)
        {
            if (items == null)
                throw new ArgumentNullException(nameof(items));
            if (items.Count == 0)
                throw new ArgumentException("Cannot pick from an empty list.", nameof(items));

            return items[NextInt(items.Count)];
        }

        /// <summary>
        /// Starts a child stream from the parent seed, stream identity, and key,
        /// independently of the parent's draw position. Include the round or combat
        /// number in the key when a distinct stream is needed for each round or combat.
        /// </summary>
        public Pcg32 Fork(string key)
        {
            if (key == null)
                throw new ArgumentNullException(nameof(key));

            // FNV-1a over the little-endian increment followed by strict UTF-8 bytes.
            // The current draw position is deliberately excluded.
            ulong hash = FnvOffset;
            unchecked
            {
                for (ulong prefix = _increment, i = 0; i < 8; i++, prefix >>= 8)
                    hash = (hash ^ (prefix & 0xFFUL)) * FnvPrime;

                foreach (byte value in KeyEncoding.GetBytes(key))
                    hash = (hash ^ value) * FnvPrime;
            }

            return new Pcg32(_seed ^ hash, hash);
        }

        private uint NextBelow(uint bound)
        {
            // Drop 2^32 % bound values so each remainder has the same number of preimages.
            uint threshold = unchecked(0u - bound) % bound;
            // Acceptance probability is at least 1/2. Never substitute a biased draw.
            for (int attempt = 0; attempt < 256; attempt++)
            {
                uint value = NextUInt();
                if (value >= threshold) return value % bound;
            }
            throw new InvalidOperationException("PCG32: 256 consecutive rejected draws.");
        }
    }
}
