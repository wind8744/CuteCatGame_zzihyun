namespace CatGames.Net.TestSupport
{
    /// <summary>가짜 채널과 가짜 기기 시계의 씨앗 난수 (xorshift32). 같은 씨앗이면 어느 런타임에서나 같은 수열이다.</summary>
    public struct FakeRandom
    {
        private uint _state;

        public FakeRandom(uint seed)
        {
            uint x = seed * 0x9E3779B9u + 0x7F4A7C15u;
            x ^= x >> 16;
            x *= 0x7FEB352Du;
            x ^= x >> 15;
            _state = x == 0u ? 0x1234567u : x;
        }

        public uint NextUInt()
        {
            _state ^= _state << 13;
            _state ^= _state >> 17;
            _state ^= _state << 5;
            return _state;
        }

        /// <summary>0 이상 1 미만.</summary>
        public double Next()
        {
            return (NextUInt() >> 8) * (1.0 / 16777216.0);
        }

        public double Range(double min, double max)
        {
            return min + (max - min) * Next();
        }

        /// <summary>0 이상 count 미만의 정수.</summary>
        public int Below(int count)
        {
            return count <= 1 ? 0 : (int)(NextUInt() % (uint)count);
        }

        public bool Chance(double probability)
        {
            return probability > 0.0 && Next() < probability;
        }
    }
}
