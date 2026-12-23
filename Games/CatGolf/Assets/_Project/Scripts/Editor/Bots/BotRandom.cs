using System;

namespace CatGames.CatGolf.Bots
{
    /// <summary>봇의 씨앗 난수 (SplitMix64). 같은 씨앗이면 같은 수열이다. 게임에는 무작위가 없다.</summary>
    public sealed class BotRandom
    {
        private const ulong Step = 0x9E3779B97F4A7C15UL;
        private const double ToUnit = 1.0 / 9007199254740992.0;

        private ulong _state;

        public BotRandom(int seed)
        {
            // 씨앗을 한 번 섞는다. 그냥 쓰면 이웃한 씨앗의 수열이 한 칸 밀린 같은 수열이 된다.
            _state = Mix((ulong)(uint)seed + Step);
        }

        /// <summary>0 이상 1 미만.</summary>
        public double Next()
        {
            _state += Step;
            return (Mix(_state) >> 11) * ToUnit;
        }

        /// <summary>평균 0, 표준편차 1 의 정규 난수.</summary>
        public double Gauss()
        {
            double u = 1.0 - Next();
            double v = Next();
            return Math.Sqrt(-2.0 * Math.Log(u)) * Math.Cos(2.0 * Math.PI * v);
        }

        private static ulong Mix(ulong z)
        {
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
    }
}
