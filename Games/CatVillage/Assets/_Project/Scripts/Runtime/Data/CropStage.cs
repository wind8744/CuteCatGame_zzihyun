namespace CatGames.CatVillage.Data
{
    /// <summary>작물의 그림 단계. 값이 작물 타일 배열의 인덱스다.</summary>
    public enum CropStage
    {
        /// <summary>심은 직후. 아직 자라지 않았다.</summary>
        Seed = 0,

        /// <summary>물을 준 첫 밤이 지났다.</summary>
        Sprout = 1,

        /// <summary>새싹과 다 자람 사이.</summary>
        Growing = 2,

        /// <summary>다 자랐다. 수확할 수 있다.</summary>
        Mature = 3,
    }
}
