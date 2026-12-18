namespace CatGames.CatMakja.Core
{
    /// <summary>오늘이 며칠인가. 오늘의 골목만 쓴다. 시험은 가짜 달력을 넣는다.</summary>
    public interface ITodaySource
    {
        CalendarDay Today { get; }
    }
}
