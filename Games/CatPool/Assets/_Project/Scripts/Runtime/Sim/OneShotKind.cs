namespace CatGames.CatPool.Sim
{
    /// <summary>한 수가 묻는 것 (허브 §9). 앞의 여섯이 묶음이고 차례도 묶음의 차례다.</summary>
    public enum OneShotKind
    {
        /// <summary>열린 구멍에 바로 넣기.</summary>
        Pot = 0,

        /// <summary>내 고양이 앞에 살살.</summary>
        Catch = 1,

        /// <summary>상대 앞발 안의 공을 치우거나 넣기.</summary>
        Steal = 2,

        /// <summary>그냥 넣으면 흰 공이 끌려간다.</summary>
        CueBall = 3,

        /// <summary>자는 고양이의 푹신한 몸에 기대기.</summary>
        Sleeper = 4,

        /// <summary>하나는 바로, 하나는 앞발이.</summary>
        Two = 5,

        /// <summary>쥐구멍 대에서 둘. 오늘의 한 수에만 있다 (일요일).</summary>
        MouseHole = 6,
    }
}
