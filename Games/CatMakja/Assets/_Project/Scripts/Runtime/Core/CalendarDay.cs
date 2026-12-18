using System;
using System.Globalization;
using Unity.Scripting.LifecycleManagement;

namespace CatGames.CatMakja.Core
{
    /// <summary>달력의 하루. 시각도 시간대도 없다. 저장 파일에는 20261216 같은 수(Key)로 적힌다.</summary>
    public readonly struct CalendarDay : IEquatable<CalendarDay>
    {
        private const int YearUnit = 10000;
        private const int MonthUnit = 100;
        private const int MinYear = 2000;
        private const int MaxYear = 9998;

        [NoAutoStaticsCleanup] private static readonly DateTime s_first = new DateTime(MinYear, 1, 1);

        private CalendarDay(int key)
        {
            Key = key;
        }

        /// <summary>연월일을 이은 수. 0 은 "없음" 이다.</summary>
        public int Key { get; }

        /// <summary>며칟날인가 (1–31).</summary>
        public int DayOfMonth => Key % MonthUnit;
        public bool IsNone => Key == 0;

        /// <summary>하루에 1 씩 느는 번호 (2000-01-01 이 0).</summary>
        public int Number => (Date - s_first).Days;

        private DateTime Date => new DateTime(Key / YearUnit, Key / MonthUnit % MonthUnit, Key % MonthUnit);

        /// <summary>그 시각의 날짜. 시계가 터무니없는 해를 가리켜도 저장할 수 있는 날로 잘라 낸다.</summary>
        public static CalendarDay From(DateTime date)
        {
            int year = Math.Min(Math.Max(date.Year, MinYear), MaxYear);
            if (year != date.Year) date = new DateTime(year, 1, 1);
            return new CalendarDay(date.Year * YearUnit + date.Month * MonthUnit + date.Day);
        }

        /// <summary>저장 파일에서 읽은 수. 달력에 없는 날이면 거짓이다.</summary>
        public static bool TryParse(int key, out CalendarDay day)
        {
            day = default;
            int year = key / YearUnit;
            int month = key / MonthUnit % MonthUnit;
            int dayOfMonth = key % MonthUnit;
            if (year < MinYear || year > MaxYear || month < 1 || month > 12 || dayOfMonth < 1 || dayOfMonth > DateTime.DaysInMonth(year, month)) return false;
            day = new CalendarDay(key);
            return true;
        }

        public CalendarDay AddDays(int days)
        {
            return From(Date.AddDays(days));
        }

        public bool Equals(CalendarDay other)
        {
            return Key == other.Key;
        }

        public override bool Equals(object obj)
        {
            return obj is CalendarDay other && Equals(other);
        }

        public override int GetHashCode()
        {
            return Key;
        }

        public override string ToString()
        {
            return Key.ToString(CultureInfo.InvariantCulture);
        }
    }
}
