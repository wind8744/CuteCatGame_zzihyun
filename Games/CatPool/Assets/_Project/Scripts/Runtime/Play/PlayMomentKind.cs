namespace CatGames.CatPool.Play
{
    /// <summary>판에서 화면과 소리가 알아야 할 일.</summary>
    public enum PlayMomentKind
    {
        Opened = 0,

        /// <summary>내가 겨눌 차례가 됐다.</summary>
        AimAsked = 1,
        Struck = 2,
        BallHit = 3,
        CushionHit = 4,

        /// <summary>앉은 고양이나 자는 고양이의 배에 닿았다.</summary>
        SoftHit = 5,

        /// <summary>열린 구멍에 바로 빠졌다.</summary>
        Pocketed = 6,
        Hushed = 7,

        /// <summary>앞발이 공을 건드렸다.</summary>
        Tapped = 8,
        CueReturned = 9,

        /// <summary>내가 자리를 고를 때가 됐다.</summary>
        SeatAsked = 10,

        /// <summary>자리를 정했다 (지금 자리일 수도 있다).</summary>
        Seated = 11,
        Won = 12,

        /// <summary>앞발이 모자라 허공을 저었다. Ball 은 바로 앞에 멎은 공이다.</summary>
        Missed = 13,

        /// <summary>바로 넣어서 같은 쪽이 한 번 더 친다. 자리는 그 공이 빠진 구멍이다.</summary>
        Again = 14,

        /// <summary>바로 넣었지만 흰 공을 잃어 한 번 더가 없어졌다.</summary>
        AgainLost = 15,

        /// <summary>다 멎었고 흰 공이 떨어졌거나 곧 떨어진다. 잃은 것은 없다: 어차피 끝날 차례였다.</summary>
        CueSpared = 16,

        /// <summary>바로 넣었지만 한 차례의 샷을 다 써서 차례가 끝났다.</summary>
        TurnSpent = 17,

        /// <summary>한 수를 풀었다.</summary>
        Solved = 18,

        /// <summary>한 수를 못 풀었다. 곧 그대로 다시 놓인다.</summary>
        Unsolved = 19,

        /// <summary>둘이서: 폰을 그 편에게 넘길 때가 됐다.</summary>
        PassAsked = 20,
    }
}
