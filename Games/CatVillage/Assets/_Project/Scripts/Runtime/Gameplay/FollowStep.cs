namespace CatGames.CatVillage.Gameplay
{
    /// <summary>이끄는 쪽의 칸을 본 결과.</summary>
    public enum FollowStep
    {
        /// <summary>이끄는 쪽이 같은 칸에 있다.</summary>
        Stayed = 0,

        /// <summary>이웃 칸으로 걸었다. 쉴 칸이 방금 떠난 칸이 됐다.</summary>
        Moved = 1,

        /// <summary>이웃이 아닌 칸으로 옮겨졌다 (순간 이동이거나 아주 긴 프레임). 쉴 칸을 다시 정해야 한다.</summary>
        Jumped = 2,
    }
}
