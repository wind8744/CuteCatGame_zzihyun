namespace CatGames.CatPool.Sim
{
    /// <summary>판이 기다리는 것.</summary>
    public enum MatchPhase
    {
        /// <summary>Shooter 의 샷. 이때는 아무도 자리를 못 옮긴다.</summary>
        Shot = 0,

        /// <summary>차례가 끝난 Shooter 의 자리 고르기.</summary>
        Seat = 1,
        Over = 2,
    }
}
