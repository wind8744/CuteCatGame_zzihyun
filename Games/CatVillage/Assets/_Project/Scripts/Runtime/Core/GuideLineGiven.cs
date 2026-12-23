namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 첫 만남의 한 줄을 안내 판에 맡기거나 거둔다 (M10f S6). 맡긴 줄은 다른 안내가 모두 지나간 뒤에 뜨고, 뜬 뒤의 일은 GuideLineShown 으로 돌아온다.
    /// 거두면 (Id 가 null) 기다리던 것은 빠지고 떠 있던 것은 바로 내려간다: 창이 덮었거나, 물고기가 물었다.
    /// </summary>
    public readonly struct GuideLineGiven
    {
        public GuideLineGiven(string id)
        {
            Id = id;
        }

        /// <summary>거두는 사건.</summary>
        public static GuideLineGiven Withdrawn => default;

        /// <summary>그 줄의 id (글자 키는 TextKeys.GuideLine). 거두면 null.</summary>
        public string Id { get; }
    }
}
