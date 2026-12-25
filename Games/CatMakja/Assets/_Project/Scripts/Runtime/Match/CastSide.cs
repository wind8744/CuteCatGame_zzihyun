namespace CatGames.CatMakja.Match
{
    /// <summary>배역 하나를 누가 모는가. 이름을 고르는 데 쓴다 (CastNames).</summary>
    public enum CastSide
    {
        /// <summary>AI 가 모는 고양이. 제 이름으로 부른다.</summary>
        Ai,

        /// <summary>이 기기의 사람.</summary>
        Me,

        /// <summary>상대 편의 사람.</summary>
        Rival,

        /// <summary>우리 편의 다른 사람.</summary>
        Ally,
    }
}
