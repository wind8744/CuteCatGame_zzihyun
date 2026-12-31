namespace CatGames.CatPool.Sim
{
    /// <summary>씨앗 난수 (SplitMix64). 같은 씨앗이면 어느 기기에서나 같은 수열이다.</summary>
    public struct PoolRandom
    {
        private const ulong Step = 0x9E3779B97F4A7C15UL;
        private const double ToUnit = 1.0 / 9007199254740992.0;
        private const int UnitShift = 11;

        // 균등 난수 열둘을 더하면 분산이 꼭 1 이다
        private const int GaussTerms = 12;
        private const double GaussMean = 6.0;

        private ulong _state;

        public PoolRandom(ulong seed)
        {
            // 씨앗을 한 번 섞는다. 그냥 쓰면 이웃한 씨앗의 수열이 한 칸 밀린 같은 수열이 된다.
            _state = Mix(seed + Step);
        }

        /// <summary>한 씨앗에서 쓰임새마다 다른 수열을 뗀다.</summary>
        public static PoolRandom Of(ulong seed, ulong stream)
        {
            return new PoolRandom(Mix(seed ^ Mix(stream + Step)));
        }

        /// <summary>0 이상 1 미만.</summary>
        public double Next()
        {
            _state += Step;
            return (Mix(_state) >> UnitShift) * ToUnit;
        }

        /// <summary>0 이상 count 미만의 정수.</summary>
        public int Next(int count)
        {
            return (int)(Next() * count);
        }

        /// <summary>-1 이상 1 미만.</summary>
        public double NextSigned()
        {
            return Next() * 2.0 - 1.0;
        }

        /// <summary>평균 0, 표준편차 1 의 정규 난수. 로그와 사인은 기기마다 달라서 균등 난수의 합으로 만든다.</summary>
        public double NextGauss()
        {
            double sum = 0.0;
            for (int i = 0; i < GaussTerms; i++) sum += Next();
            return sum - GaussMean;
        }

        private static ulong Mix(ulong z)
        {
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
    }
}
