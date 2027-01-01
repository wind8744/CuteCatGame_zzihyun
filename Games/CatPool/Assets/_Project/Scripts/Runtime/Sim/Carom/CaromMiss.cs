namespace CatGames.CatPool.Sim
{
    /// <summary>왜 점수가 아니었나. 칠판이 샷마다 이것을 말한다 (M2 §5.9).</summary>
    public enum CaromMiss
    {
        /// <summary>점수다.</summary>
        None = 0,

        /// <summary>아무 공도 못 맞혔다 (사구에서는 빨간 공을).</summary>
        NoBall = 1,
        OneBall = 2,

        /// <summary>사구: 상대 공을 건드렸다.</summary>
        RivalBall = 3,

        /// <summary>사구: 기다리는 고양이가 잡은 공을 둘째로 맞혔다.</summary>
        HeldBall = 4,

        /// <summary>삼구: 둘 다 맞혔지만 쿠션이 모자랐다.</summary>
        FewCushions = 5,
    }
}
