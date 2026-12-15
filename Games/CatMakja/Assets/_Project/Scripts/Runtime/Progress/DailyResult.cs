namespace CatGames.CatMakja.Progress
{
    /// <summary>오늘의 골목 한 번의 결과: 이겼는지와 우리가 달린 기록.</summary>
    public readonly struct DailyResult
    {
        public DailyResult(string course, bool isWon, int ticks, int reach)
        {
            Course = course;
            IsWon = isWon;
            Ticks = ticks;
            Reach = reach;
        }

        /// <summary>그날의 코스. 나중에 코스가 늘어 그날의 뽑기가 달라져도 무엇을 했는지 남는다.</summary>
        public string Course { get; }
        public bool IsWon { get; }

        /// <summary>완주한 시간 (1/60 s). 완주하지 못했으면 0.</summary>
        public int Ticks { get; }

        /// <summary>간 거리 (천분율).</summary>
        public int Reach { get; }

        /// <summary>이긴 쪽이 낫고, 같으면 완주한 쪽, 빠른 쪽, 멀리 간 쪽이다.</summary>
        public bool IsBetterThan(DailyResult other)
        {
            if (IsWon != other.IsWon) return IsWon;
            bool isHome = Ticks > 0;
            if (isHome != other.Ticks > 0) return isHome;
            return isHome ? Ticks < other.Ticks : Reach > other.Reach;
        }
    }
}
