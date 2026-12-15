namespace CatGames.CatMakja.Data
{
    /// <summary>맵에 놓는 그림의 깊이.</summary>
    public enum PlacementLayer
    {
        /// <summary>바닥에 깔린 것. 늘 고양이의 뒤다.</summary>
        Ground = 0,

        /// <summary>서 있는 것. 피벗(밑동)의 y 로 고양이와 앞뒤를 가른다.</summary>
        Standing = 1,

        /// <summary>벽 앞면에 붙은 것. 같은 y 의 벽보다 바로 앞이다.</summary>
        OnWall = 2,
    }
}
