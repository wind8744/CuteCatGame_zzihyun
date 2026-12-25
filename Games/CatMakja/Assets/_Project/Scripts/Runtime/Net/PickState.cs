namespace CatGames.CatMakja.Net
{
    /// <summary>소품 고르기에서 한 사람의 상태 (PickLine). 차례가 뒤로만 간다: 잠근 것은 풀리지 않고, 나간 사람은 돌아오지 않는다.</summary>
    public enum PickState : byte
    {
        /// <summary>아직 그 사람의 말을 듣지 못했다.</summary>
        None = 0,

        /// <summary>고르는 중이다. 고른 것은 바뀔 수 있다.</summary>
        Choosing = 1,

        /// <summary>다 골랐다.</summary>
        Locked = 2,

        /// <summary>고르다가 경기에서 나갔다.</summary>
        Gone = 3,
    }
}
