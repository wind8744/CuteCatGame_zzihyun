namespace CatGames.CatPool.Bots
{
    /// <summary>샷을 얼마나 샅샅이 찾나 (M2 §8 S1).</summary>
    internal readonly struct CaromDepth
    {
        private CaromDepth(int cuts, int around, int tests, int draws)
        {
            Cuts = cuts;
            Around = around;
            Tests = tests;
            Draws = draws;
        }

        /// <summary>정말 칠 샷.</summary>
        public static CaromDepth Full => new CaromDepth(14, 24, 20, 8);

        /// <summary>삼구의 자리마다 한 번.</summary>
        public static CaromDepth Seat => new CaromDepth(14, 16, 12, 6);

        /// <summary>내다보는 봇의 머릿속.</summary>
        public static CaromDepth Quick => new CaromDepth(9, 8, 8, 5);

        /// <summary>맞힐 공마다의 비낌의 수.</summary>
        public int Cuts { get; }

        /// <summary>둘레로 나눈 방향의 수. 삼구는 쿠션부터 가는 길이 많아 2.5배로 본다.</summary>
        public int Around { get; }

        /// <summary>손을 떨어 가며 쳐 볼 샷의 수와 샷마다의 횟수.</summary>
        public int Tests { get; }
        public int Draws { get; }
    }
}
