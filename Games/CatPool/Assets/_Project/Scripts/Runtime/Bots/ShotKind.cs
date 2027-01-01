namespace CatGames.CatPool.Bots
{
    /// <summary>봇이 고른 샷의 뜻.</summary>
    public enum ShotKind
    {
        /// <summary>길이 안 보여 가까운 공을 그냥 친다.</summary>
        Blind = 0,

        /// <summary>열린 구멍에 바로 넣는다.</summary>
        Direct = 1,

        /// <summary>고양이 앞에 살살 세운다.</summary>
        Catch = 2,

        /// <summary>내다보는 봇이 무작위 후보에서 고른 샷.</summary>
        Loose = 3,
    }
}
