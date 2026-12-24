using System;

namespace CatGames.CatGolf.Data
{
    /// <summary>
    /// 날짜로 오늘의 홀을 고른다 (허브 §9.2, §16.4). 시계를 읽지 않는 순수 함수다: 부르는 쪽이 기기의 시각과 시간대를 넣는다.
    /// 같은 날짜면 어느 나라의 어느 폰에서나 같은 홀이고, 목록을 다 돌면 처음으로 돌아간다. 무작위가 없다.
    /// </summary>
    public static class DailyCalendar
    {
        private const int FirstYear = 2000;

        /// <summary>그 시간대에서 본 날짜의 번호. 하루에 하나씩 늘고 2000-01-01 이 0 이다. 시작한 날의 번호를 들고 있으면 자정을 넘겨도 그날의 홀이다.</summary>
        public static int DayOf(DateTimeOffset now, TimeZoneInfo zone)
        {
            return DayOf(TimeZoneInfo.ConvertTime(now, zone).DateTime);
        }

        /// <summary>달력의 그 날짜의 번호. 시각은 보지 않는다.</summary>
        public static int DayOf(DateTime localDate)
        {
            return (localDate.Date - new DateTime(FirstYear, 1, 1)).Days;
        }

        /// <summary>그 번호의 날짜. DayOf 의 거꾸로다.</summary>
        public static DateTime DateOf(int day)
        {
            return new DateTime(FirstYear, 1, 1).AddDays(day);
        }

        /// <summary>그날의 홀이 목록의 몇 번째인가 (0 부터). 시계가 2000년 앞을 가리켜도 된다.</summary>
        public static int IndexOf(int day, int count)
        {
            if (count <= 0) throw new ArgumentOutOfRangeException(nameof(count), count, "목록이 비었다");
            return (day % count + count) % count;
        }
    }
}
