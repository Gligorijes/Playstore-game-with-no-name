using System;

namespace BoomChain.Logic
{
    /// <summary>
    /// Small deterministic RNG (SplitMix64). Pure C#, so level generation is identical on every
    /// platform and can be replayed from a seed in tests.
    /// </summary>
    public sealed class Rng
    {
        private ulong _state;

        public Rng(ulong seed)
        {
            _state = seed;
        }

        public ulong Next()
        {
            _state += 0x9E3779B97F4A7C15UL;
            ulong z = _state;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        /// <summary>Uniform integer in [minInclusive, maxExclusive).</summary>
        public int Range(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive) return minInclusive;
            ulong span = (ulong)(maxExclusive - minInclusive);
            return minInclusive + (int)(Next() % span);
        }

        public bool Chance(int percent)
        {
            return Range(0, 100) < percent;
        }

        /// <summary>Uniform float in [0, 1).</summary>
        public float Unit()
        {
            return (Next() >> 40) * (1f / 16777216f);
        }

        /// <summary>Fisher-Yates shuffle in place.</summary>
        public void Shuffle<T>(T[] items)
        {
            for (int i = items.Length - 1; i > 0; i--)
            {
                int j = Range(0, i + 1);
                T tmp = items[i];
                items[i] = items[j];
                items[j] = tmp;
            }
        }
    }
}
