namespace CatGames.CatMakja.Sim.Ai
{
    /// <summary>
    /// 고양이 하나의 입력을 내는 것. 사람도 AI 도 이 모양이다 (허브 §10.1).
    /// 틱 사이에 남는 생각 (난수, 반응 지연, 실수, 기억) 은 상태 한 벌에 든다 (ISimState.Visit, M2 §3.1).
    /// </summary>
    public interface IBrain : ISimState
    {
        /// <summary>새 턴. catIndex 는 세계 안의 번호다.</summary>
        void Reset(World world, int catIndex, uint seed);

        /// <summary>이번 틱의 입력.</summary>
        SimInput Think(World world);
    }
}
