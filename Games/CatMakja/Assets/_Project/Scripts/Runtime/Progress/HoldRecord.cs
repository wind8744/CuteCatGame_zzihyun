namespace CatGames.CatMakja.Progress
{
    /// <summary>
    /// 막은 기록 하나: 상대 깃발 고양이를 얼마나 오래 결승선에 못 닿게 했는가.
    /// 완주당했으면 그 시각, 시간이 다 됐거나 승패가 먼저 갈렸으면 그때까지다 (그만큼은 틀림없이 막았다).
    /// </summary>
    public readonly struct HoldRecord
    {
        /// <summary>골목 끝까지 간 것 (천분율).</summary>
        public const int FullReach = 1000;

        /// <summary>1% 는 몇 눈금인가.</summary>
        public const int ReachPerPercent = FullReach / 100;

        public HoldRecord(int ticks, int reach)
        {
            Ticks = ticks;
            Reach = reach;
        }

        /// <summary>막은 시간 (1/60 s). 0 이면 기록이 없다.</summary>
        public int Ticks { get; }

        /// <summary>그동안 상대가 간 거리 (천분율).</summary>
        public int Reach { get; }
        public bool Exists => Ticks > 0;

        /// <summary>오래 막은 쪽이 낫고, 같으면 덜 가게 한 쪽이 낫다.</summary>
        public bool IsBetterThan(HoldRecord other)
        {
            return Ticks != other.Ticks ? Ticks > other.Ticks : Reach < other.Reach;
        }
    }
}
