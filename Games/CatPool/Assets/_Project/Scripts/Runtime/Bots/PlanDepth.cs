namespace CatGames.CatPool.Bots
{
    /// <summary>내다보는 봇이 후보를 얼마나 굴려 보나. 고른 샷마다 떨린 손으로 여러 번 굴려 평균을 낸다.</summary>
    internal readonly struct PlanDepth
    {
        private PlanDepth(int randoms, int widerKept, int widerTimes, int finalKept, int finalTimes)
        {
            Randoms = randoms;
            WiderKept = widerKept;
            WiderTimes = widerTimes;
            FinalKept = finalKept;
            FinalTimes = finalTimes;
        }

        /// <summary>제 샷을 고를 때.</summary>
        public static PlanDepth Full => new PlanDepth(24, 14, 8, 5, 24);

        /// <summary>자리마다 상대의 답을 작게 셈할 때.</summary>
        public static PlanDepth Reply => new PlanDepth(14, 8, 6, 3, 12);

        /// <summary>구멍을 노리지 않는 무작위 후보의 수.</summary>
        public int Randoms { get; }
        public int WiderKept { get; }
        public int WiderTimes { get; }
        public int FinalKept { get; }
        public int FinalTimes { get; }
    }
}
