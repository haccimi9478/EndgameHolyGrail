using System;

namespace HGW.Core
{
    public sealed class SeededRandomSource : IRandomSource
    {
        public ulong State { get; private set; }

        public SeededRandomSource(ulong seed)
        {
            State = seed == 0 ? 0x9E3779B97F4A7C15UL : seed;
        }

        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive)
            {
                throw new ArgumentOutOfRangeException(nameof(maxExclusive));
            }

            State ^= State << 13;
            State ^= State >> 7;
            State ^= State << 17;
            var range = (uint)(maxExclusive - minInclusive);
            return minInclusive + (int)(State % range);
        }
    }
}
