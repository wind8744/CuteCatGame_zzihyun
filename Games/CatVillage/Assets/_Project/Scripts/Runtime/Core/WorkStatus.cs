namespace CatGames.CatVillage.Core
{
    /// <summary>창의 줄에 적는 일의 상태. 주인이 정해 창에 넘긴다.</summary>
    public enum WorkStatus
    {
        /// <summary>맡은 주민이 없다.</summary>
        None = 0,

        /// <summary>맡았지만 오늘 일하지 않았다 (맡긴 날, 할 일이 없던 날).</summary>
        DayOff = 1,

        /// <summary>오늘 일했다.</summary>
        Worked = 2,

        /// <summary>오늘 재화가 모자라 쉬었다.</summary>
        Unpaid = 3,

        /// <summary>축사를 되살리기 전이라 맡길 수 없다.</summary>
        NoBarn = 4,

        /// <summary>받는 상자가 가득 차 오늘 쉬었다.</summary>
        BoxFull = 5,

        /// <summary>공방을 짓기 전이라 맡길 수 없다.</summary>
        NoAtelier = 6,

        /// <summary>공방 일꾼이 쉰다: 재료를 가져올 목장 일꾼이 없다.</summary>
        NoRancher = 7,

        /// <summary>공방 일꾼이 쉰다: 목장 일꾼은 있지만 빈 칸에 넣을 재료가 받는 상자에 없다.</summary>
        NoIngredients = 8,

        /// <summary>열려 있는 빈 자리인데 맡길 수 있는 쉬는 주민이 없다 (빈 자리 채우기가 꺼져 있는 까닭).</summary>
        NoOneFree = 9,
    }
}
