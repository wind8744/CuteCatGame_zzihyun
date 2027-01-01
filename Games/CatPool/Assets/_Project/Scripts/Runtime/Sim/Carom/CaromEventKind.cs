namespace CatGames.CatPool.Sim
{
    /// <summary>옆 당구대의 샷에서 일어나는 일.</summary>
    public enum CaromEventKind
    {
        None = 0,

        /// <summary>두 공이 부딪혔다 (Ball 이 작은 번호, Other 가 큰 번호).</summary>
        Ball = 1,
        Cushion = 2,
    }
}
