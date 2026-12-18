namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 같은 종류 (ActionKind) 의 일 안에서 버튼 그림을 더 가르는 것 (M11b S18). 애완동물의 하트가 무엇을 하는지: 먹이를 주는가, 집에 두는가, 데려가는가.
    /// </summary>
    public enum ActionDetail
    {
        /// <summary>더 가를 것이 없다 (그 종류의 그림 그대로).</summary>
        None = 0,

        /// <summary>고른 수확물을 먹인다 (하나가 준다). 버튼에 그 아이템의 그림이 붙는다.</summary>
        Feed = 1,

        /// <summary>함께 다니는 것을 집에 둔다.</summary>
        KeepHome = 2,

        /// <summary>집의 친구를 데리고 나간다.</summary>
        TakeAlong = 3,
    }
}
