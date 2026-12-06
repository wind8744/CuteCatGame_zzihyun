namespace CatGames.CatVillage.Core
{
    /// <summary>축제가 낸 안내의 종류. 화면의 글자는 UI 가 정한다.</summary>
    public enum FestivalNoticeKind
    {
        /// <summary>축제 날이 아닌 날 부스를 탭했다 (Season = 다음 축제의 계절, Value = 계절 안의 날).</summary>
        Next = 0,

        /// <summary>축제 날, 열기 전에 부스를 탭했다 (Value = 여는 분).</summary>
        OpensAt = 1,

        /// <summary>축제 날, 닫은 뒤다.</summary>
        Over = 2,

        /// <summary>축제 가게에서 샀다 (Value = 낸 표).</summary>
        Bought = 3,

        /// <summary>표가 모자란다 (Value = 값).</summary>
        NoTickets = 4,

        /// <summary>내일이 축제다 (Season = 내일의 계절, Value = 계절 안의 날).</summary>
        Eve = 5,
    }
}
