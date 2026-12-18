using System;

namespace CatGames.CatMakja.Sim
{
    /// <summary>씨앗 난수 (xorshift32). 같은 씨앗이면 같은 수열이다.</summary>
    public struct SimRandom
    {
        private const float TwoPi = 6.2831853f;
        private uint _state;

        public SimRandom(uint seed)
        {
            _state = Scramble(seed);
        }

        /// <summary>두 수를 섞어 서로 다른 흐름의 씨앗을 만든다.</summary>
        public static uint Mix(uint seed, uint stream)
        {
            return Scramble(seed ^ (stream * 0x9E3779B9u + 0x85EBCA6Bu));
        }

        /// <summary>0 이상 1 미만.</summary>
        public float Next()
        {
            _state ^= _state << 13;
            _state ^= _state >> 17;
            _state ^= _state << 5;
            return (_state >> 8) * (1f / 16777216f);
        }

        public float Range(float min, float max)
        {
            return min + (max - min) * Next();
        }

        /// <summary>평균 0, 표준편차 sigma 의 정규 난수.</summary>
        public float Gauss(float sigma)
        {
            float u = 1f - Next();
            float v = Next();
            return sigma * MathF.Sqrt(-2f * MathF.Log(u)) * MathF.Cos(TwoPi * v);
        }

        private static uint Scramble(uint x)
        {
            x ^= x >> 16;
            x *= 0x7FEB352Du;
            x ^= x >> 15;
            x *= 0x846CA68Bu;
            x ^= x >> 16;
            return x == 0u ? 0x1234567u : x;
        }
    }
}
