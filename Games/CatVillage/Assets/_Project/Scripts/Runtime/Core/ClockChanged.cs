namespace CatGames.CatVillage.Core
{
    /// <summary>시계의 날짜나 분이 바뀌었다. Game 씬이 시작할 때도 현재 값으로 한 번 발행된다.</summary>
    public readonly struct ClockChanged
    {
        public ClockChanged(int day, int minuteOfDay)
        {
            Day = day;
            MinuteOfDay = minuteOfDay;
        }

        /// <summary>1 부터 세는 날짜.</summary>
        public int Day { get; }

        /// <summary>자정부터 센 분. 06:00 은 360, 하루의 끝은 1440.</summary>
        public int MinuteOfDay { get; }
    }
}
