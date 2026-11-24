namespace CatGames.CatVillage.Core
{
    /// <summary>하루가 끝났다. 날짜가 넘어가기 직전, 저장하기 전에 발행된다. 구독자는 Summary 에 줄을 더할 수 있다.</summary>
    public readonly struct DayEnded
    {
        public DayEnded(DaySummary summary)
        {
            Summary = summary;
        }

        public DaySummary Summary { get; }
    }
}
