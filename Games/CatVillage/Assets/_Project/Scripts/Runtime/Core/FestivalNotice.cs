namespace CatGames.CatVillage.Core
{
    /// <summary>축제가 낸 안내 하나. 부스의 탭이나 창의 버튼 한 번에 많아야 하나, 전날에는 하루에 하나다.</summary>
    public readonly struct FestivalNotice
    {
        public FestivalNotice(FestivalNoticeKind kind, Season season, int value)
        {
            Kind = kind;
            Season = season;
            Value = value;
        }

        public FestivalNoticeKind Kind { get; }

        /// <summary>그 안내가 말하는 축제의 계절. 전날 안내에서는 내일의 계절이다.</summary>
        public Season Season { get; }

        /// <summary>종류에 따라 계절 안의 날, 여는 분, 표의 수. 쓰지 않는 종류에서는 0.</summary>
        public int Value { get; }
    }
}
