namespace CatGames.CatVillage.Gameplay
{
    /// <summary>탭 한 번이 밭 칸에 하는 일. None 이 아니면 그 일은 밭을 바꾼다.</summary>
    public enum FarmAction
    {
        /// <summary>할 일이 없다. 탭은 그 칸으로 걷는 것이 된다.</summary>
        None = 0,

        /// <summary>맨흙을 간다.</summary>
        Till = 1,

        /// <summary>갈린 빈 흙에 심는다.</summary>
        Plant = 2,

        /// <summary>오늘 물을 주지 않은 칸에 물을 준다.</summary>
        Water = 3,

        /// <summary>다 자란 작물을 거둔다.</summary>
        Harvest = 4,
    }
}
