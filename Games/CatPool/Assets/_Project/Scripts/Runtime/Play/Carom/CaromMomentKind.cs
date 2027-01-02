namespace CatGames.CatPool.Play
{
    /// <summary>옆 당구대의 판에서 화면과 소리가 알아야 할 일.</summary>
    public enum CaromMomentKind
    {
        Opened = 0,

        /// <summary>내가 겨눌 차례가 됐다.</summary>
        AimAsked = 1,
        Struck = 2,
        BallHit = 3,
        CushionHit = 4,

        /// <summary>친 공이 첫 빨간 공에 닿았다. 차례가 맞다.</summary>
        First = 5,

        /// <summary>찜한 공을 두고 다른 공에 먼저 닿았다. 이 샷은 점수가 될 수 없다.</summary>
        WrongFirst = 6,

        /// <summary>둘째 공에 닿아 점수가 났다.</summary>
        Scored = 7,

        /// <summary>친 공이 상대 공을 건드렸다. Ball 이 그 공이다.</summary>
        RivalTouched = 8,
        Hushed = 9,

        /// <summary>내가 자리를 고를 때가 됐다.</summary>
        SeatAsked = 10,

        /// <summary>자리를 정했다 (지금 자리일 수도 있다). Other 가 떠난 자리다.</summary>
        Seated = 11,

        /// <summary>앞발이 공에 닿았다. 자리는 끌기 전의 공이다.</summary>
        Pawed = 12,
        Won = 13,

        /// <summary>친 공이 셀 쿠션에 닿았다 (삼구). Worth 가 몇으로 셌나, Cushions 가 지금까지다.</summary>
        CushionCounted = 14,

        /// <summary>둘째 공에 닿았지만 쿠션이 모자랐다.</summary>
        CameShort = 15,

        /// <summary>연습 하나를 됐다.</summary>
        Solved = 16,

        /// <summary>못 맞힌 연습을 같은 배치로 다시 놓았다.</summary>
        LaidAgain = 17,

        /// <summary>상대가 겨누기 시작했다.</summary>
        RivalAimed = 18,

        /// <summary>둘이서: 차례가 이 편으로 넘어갔다. 폰을 건네줄 때다.</summary>
        PassAsked = 19,
    }
}
