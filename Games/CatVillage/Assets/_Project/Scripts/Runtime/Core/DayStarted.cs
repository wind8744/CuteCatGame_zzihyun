namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 새 날이 시작됐다. 날짜가 넘어간 직후, 저장하기 전에 발행된다 (잠, 강제 취침, 앱을 꺼 둔 사이의 날마다 한 번).
    /// 새 게임의 첫날과 저장에서 이어 하는 날에는 발행되지 않는다. 구독자는 Summary 에 줄을 더할 수 있다.
    /// </summary>
    public readonly struct DayStarted
    {
        public DayStarted(int day, DaySummary summary)
        {
            Day = day;
            Summary = summary;
        }

        /// <summary>방금 시작된 날짜 (1 부터).</summary>
        public int Day { get; }

        public DaySummary Summary { get; }
    }
}
