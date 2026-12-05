namespace CatGames.CatVillage.Core
{
    /// <summary>도감의 한 분류에서 기념 가구를 받을 수 있는가. 창이 이 값으로 그림과 버튼을 고른다.</summary>
    public enum AlmanacClaimState
    {
        /// <summary>그 분류에 기념 가구가 없다.</summary>
        Hidden = 0,

        /// <summary>분류가 아직 다 차지 않았다.</summary>
        Locked = 1,

        /// <summary>다 찼고 지금 갖고 있지 않다. 받을 수 있다.</summary>
        Ready = 2,

        /// <summary>이미 갖고 있다 (가방, 집, 출하 상자의 어디든).</summary>
        Owned = 3,
    }
}
