namespace CatGames.CatPool.Editor
{
    /// <summary>판을 많이 치며 세는 것들 (M1 §7.4).</summary>
    internal enum Tally
    {
        Games,
        WinsOfA,
        WinsOfFirst,
        AtShotLimit,
        Shots,
        ShotsOfA,

        /// <summary>길이 안 보이는 샷 (보이는 봇에서만 뜻이 있다).</summary>
        BlindShots,
        Direct,
        OwnPaw,

        /// <summary>찜: 상대가 친 뒤 내 앞발이 얻은 것.</summary>
        RivalPaw,
        CuePotted,
        CueTapped,

        /// <summary>두 점 넘게 뒤졌다가 이긴 판.</summary>
        Comebacks,
        Sweeps,

        /// <summary>여덟 샷 넘게 아무도 못 넣은 때가 있던 판.</summary>
        DryGames,

        /// <summary>한 차례에 세 번 이상 이어 친 B 의 차례.</summary>
        LongTurnsOfB,
        TurnsOfA,
        TurnsOfB,
        Moves,
        SeatPicks,
        RollTicks,

        /// <summary>앞발이 공을 하나 떨어뜨린 수 (흰 공까지).</summary>
        Taps,
        GameMillis,
        WaitMillis,

        /// <summary>판마다 가장 긴 상대의 차례의 합. 판을 끝낸 차례는 뺀다 (M1 §7.4 의 셈).</summary>
        LongestWaitMillis,

        /// <summary>판을 끝낸 차례까지 넣은 것.</summary>
        LongestWaitToEndMillis,
        Count,
    }
}
