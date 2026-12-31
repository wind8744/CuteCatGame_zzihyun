namespace CatGames.CatPool.Play
{
    /// <summary>처음 한 번만 하는 말. 저장에 들어갈 번호라 바꾸지 않는다.</summary>
    public enum FirstTip
    {
        /// <summary>자리를 왜 고르나.</summary>
        WhySit = 0,

        /// <summary>자리를 누르고 있으면 상대의 다음 샷이 보인다.</summary>
        HoldToSee = 1,

        /// <summary>창으로 들어오는 첫 장면. 말이 아니라 그림이지만 한 번뿐인 것은 같다.</summary>
        CameIn = 2,

        /// <summary>몇 점을 먼저 얻으면 이기나.</summary>
        FillSlots = 3,
    }
}
