namespace CatGames.CatMakja.Match
{
    /// <summary>경기의 구간 (허브 §4.2). 준비와 달리기는 전반과 후반에 한 번씩 온다.</summary>
    public enum MatchStage
    {
        Prep,
        Run,
        HalfEnd,
        Swap,
        Result,
    }
}
