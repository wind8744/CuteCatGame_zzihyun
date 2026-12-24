namespace CatGames.CatMakja.Net
{
    /// <summary>턴의 차림 (TurnSetup) 으로 시뮬을 만든다. 세션이 턴마다 두 번 부른다 (확정 세계, 예측 세계).</summary>
    public interface INetSimFactory
    {
        /// <summary>차린 시뮬 (프레임 0). 그 차림으로 만들 수 없으면 null 이다 (없는 코스나 성격).</summary>
        INetSim Create(TurnSetup setup);
    }
}
