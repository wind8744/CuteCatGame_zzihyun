namespace CatGames.CatVillage.Core
{
    /// <summary>일꾼에 대해 한 번 일러 주는 말의 종류 (WorkHint).</summary>
    public enum WorkHintKind
    {
        /// <summary>공방의 것을 처음 손으로 꺼냈고 공방 일을 맡긴 적이 없다: 일꾼은 집의 게시판에서 맡긴다.</summary>
        HireAtBoard = 0,

        /// <summary>공방 일을 처음 맡겼다: 공방 일꾼은 받는 상자의 재료를 전부 쓴다.</summary>
        AtelierUsesCrate = 1,
    }
}
