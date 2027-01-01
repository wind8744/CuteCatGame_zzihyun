namespace CatGames.CatPool.Sim
{
    /// <summary>옆 당구대의 판이 기다리는 것.</summary>
    public enum CaromPhase
    {
        /// <summary>Shooter 의 샷. 삼구에서는 이때 Shooter 가 자리를 몇 번이든 옮긴다.</summary>
        Shot = 0,

        /// <summary>사구에서 놓친 Shooter 의 자리 고르기.</summary>
        Seat = 1,
        Over = 2,
    }
}
