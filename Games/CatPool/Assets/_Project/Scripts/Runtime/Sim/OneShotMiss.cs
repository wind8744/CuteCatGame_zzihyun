namespace CatGames.CatPool.Sim
{
    /// <summary>색 공이 떨어졌는데도 한 수가 풀리지 않은 까닭.</summary>
    public enum OneShotMiss
    {
        /// <summary>내가 얻은 것도 상대가 얻은 것도 없다. 까닭이 눈에 보인다.</summary>
        None,

        /// <summary>내 것은 되었는데 흰 공이 남지 않았다.</summary>
        CueLost,

        /// <summary>상대의 앞발이 먹었다.</summary>
        RivalTook,

        /// <summary>둘 가운데 하나만 내 것이 되었다.</summary>
        OneLeft,
    }
}
