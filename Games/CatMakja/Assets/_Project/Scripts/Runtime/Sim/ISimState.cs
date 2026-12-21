namespace CatGames.CatMakja.Sim
{
    /// <summary>틱 사이에 남는 상태를 가진 것. Visit 하나가 쓰기·읽기·해시의 필드 목록이다 (M2 §3.1, SimState).</summary>
    public interface ISimState
    {
        /// <summary>
        /// 틱 사이에 남는 모든 필드를 늘 같은 차례로 지난다. 생성자가 정한 설정은 지나지 않는다.
        /// 필드를 더하면 여기에도 더한다 (SimStateFieldTests 가 빠진 것을 잡는다).
        /// </summary>
        void Visit<TV>(ref TV v) where TV : struct, IStateVisitor;
    }
}
