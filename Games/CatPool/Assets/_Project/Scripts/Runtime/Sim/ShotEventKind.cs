namespace CatGames.CatPool.Sim
{
    /// <summary>샷에서 일어나는 일.</summary>
    public enum ShotEventKind
    {
        None = 0,

        /// <summary>두 공이 부딪혔다 (Ball 이 작은 번호, Other 가 큰 번호).</summary>
        Ball = 1,
        Cushion = 2,

        /// <summary>앉은 고양이의 배에 닿았다 (Other 가 구멍).</summary>
        Cat = 3,

        /// <summary>자는 고양이에 닿았다 (Other 가 자는 고양이의 번호).</summary>
        Sleeper = 4,

        /// <summary>열린 구멍에 바로 빠졌다 (Other 가 구멍).</summary>
        Pocketed = 5,

        /// <summary>다 멎은 뒤 앞발이 떨어뜨렸다 (Other 가 구멍).</summary>
        Tapped = 6,

        /// <summary>떨어진 흰 공이 시작 점으로 돌아왔다.</summary>
        CueReturned = 7,
    }
}
