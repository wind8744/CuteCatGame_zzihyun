namespace CatGames.CatMakja.Sim.Ai
{
    /// <summary>막는 둘의 대형 (허브 §10.1).</summary>
    public enum Formation : byte
    {
        /// <summary>둘 다 가까운 길목에서 틈을 나눈다.</summary>
        Together = 0,

        /// <summary>하나가 그다음 길목에 먼저 가 있는다.</summary>
        RearGuard = 1,
    }
}
