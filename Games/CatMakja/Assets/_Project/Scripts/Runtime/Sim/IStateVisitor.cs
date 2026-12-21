namespace CatGames.CatMakja.Sim
{
    /// <summary>
    /// 상태 한 벌 (M2 §3.1) 의 필드 하나를 지나는 것. 쓰기, 읽기, 해시가 같은 목록 (ISimState.Visit) 을 이 모양으로 지난다.
    /// 값을 받아 돌려준다: 쓰는 쪽과 해시는 받은 값을 그대로, 읽는 쪽은 읽은 값을 돌려준다. 그래서 목록은 <c>x = v.Int(x)</c> 꼴로 적는다.
    /// </summary>
    public interface IStateVisitor
    {
        int Int(int value);

        uint UInt(uint value);

        float Float(float value);

        bool Bool(bool value);

        /// <summary>
        /// 상태가 아니라 이미 같아야 하는 차림 (자리의 고양이, 변형 규칙, 배열의 길이). 쓰는 쪽은 적고, 읽는 쪽은 받는 쪽의 값과 견주어
        /// 다르면 멈추고, 해시는 섞는다. 다른 턴의 상태를 읽어 들이는 실수를 잡는다.
        /// </summary>
        void Check(uint value);
    }
}
