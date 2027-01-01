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

        // 아래는 모두 A 의 것이다 (M1 §7.8)

        /// <summary>자리를 고른 수와, 그 가운데 그대로 앉은 수.</summary>
        SeatPicksOfA,
        StaysOfA,

        /// <summary>자리를 한 번 넘게 골라 보지 못하고 끝난 판.</summary>
        GamesOfFewSeats,

        /// <summary>열린 구멍에 바로 넣기를 노린 샷과 그래서 넣은 샷.</summary>
        PotsAimed,
        PotsMade,

        /// <summary>제 앞발에 받기를 노린 샷과 그래서 받은 샷.</summary>
        CatchesAimed,
        CatchesMade,

        /// <summary>앞서 노린 받기와 같은 자리에서 또 노린 받기.</summary>
        CatchesAgain,

        /// <summary>긴 난간 한가운데의 구멍을 고른 자리.</summary>
        MiddlePicksOfA,

        /// <summary>자리를 고를 때, 그대로 앉으면 B 가 노릴 것: 열린 구멍 (거기 앉아 막을 수 있다), 제 앞발 (못 막는다).</summary>
        LooksSeen,
        LooksAtOpenHole,
        LooksAtOwnPaw,

        /// <summary>어느 자리를 누르면 B 의 눈길이 바뀌는 때.</summary>
        LooksThatTurn,

        /// <summary>한 차례에 세 점 이상 얻은 일이 있던 판.</summary>
        GamesOfBigTurn,

        /// <summary>뒤진 채 시작한 차례를 앞서거나 이기고 끝낸 일이 있던 판.</summary>
        GamesOfTurnaround,

        /// <summary>그 가운데 두 점 이상 뒤져 있던 것.</summary>
        GamesOfBigTurnaround,

        /// <summary>두 점 이상 모자라던 B 가 한 차례에 이어 쳐서 끝낸 판. A 는 다시 칠 때가 없었다.</summary>
        GamesRunOut,
        Count,
    }
}
