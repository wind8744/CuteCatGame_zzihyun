using System;

namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 날짜(1 부터)에서 계절, 계절 안의 날, 해, 날씨를 구하는 순수 함수. 상태가 없고 엔진을 모른다.
    /// 저장되는 것은 날짜 하나뿐이고 나머지는 전부 여기서 나온다. 1 보다 작은 날짜는 첫날로 본다.
    /// </summary>
    public static class GameCalendar
    {
        public const int FirstDay = 1;
        public const int SeasonCount = 4;

        /// <summary>날씨의 주사위와 확률의 눈금. 주사위는 0 이상 이 값 미만이다.</summary>
        public const int PercentScale = 100;

        // 날씨의 주사위를 섞는 수 (32비트 정수 섞기). 값과 연산의 순서가 모든 날의 날씨를 정한다. 바꾸지 않는다.
        private const uint DayMultiplier = 2654435761u;
        private const uint SeedMultiplier = 2246822519u;
        private const uint FirstMixMultiplier = 2246822507u;
        private const uint SecondMixMultiplier = 3266489909u;
        private const int OuterMixShift = 16;
        private const int InnerMixShift = 13;

        /// <summary>첫날부터 센 계절의 일련번호 (0 부터. 해가 바뀌어도 이어진다). daysPerSeason 이 1 보다 작으면 ArgumentOutOfRangeException.</summary>
        public static int GetSeasonIndex(int day, int daysPerSeason)
        {
            if (daysPerSeason < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(daysPerSeason));
            }

            return (Math.Max(FirstDay, day) - FirstDay) / daysPerSeason;
        }

        /// <summary>그날의 계절.</summary>
        public static Season GetSeason(int day, int daysPerSeason)
        {
            return (Season)(GetSeasonIndex(day, daysPerSeason) % SeasonCount);
        }

        /// <summary>계절 안의 날 (1 부터 daysPerSeason 까지).</summary>
        public static int GetDayOfSeason(int day, int daysPerSeason)
        {
            if (daysPerSeason < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(daysPerSeason));
            }

            return (Math.Max(FirstDay, day) - FirstDay) % daysPerSeason + 1;
        }

        /// <summary>해 (1 부터).</summary>
        public static int GetYear(int day, int daysPerSeason)
        {
            return GetSeasonIndex(day, daysPerSeason) / SeasonCount + 1;
        }

        /// <summary>날짜와 씨앗에서 0 이상 PercentScale 미만의 주사위를 낸다. 같은 입력은 어느 기기에서나 같은 값이다.</summary>
        public static int RollWeather(int day, int seed)
        {
            // 부호 없는 정수만 쓴다. 넘치면 잘린다. 실수와 난수 생성기, 문자열 해시를 쓰지 않는다.
            unchecked
            {
                uint hash = (uint)day * DayMultiplier + (uint)seed * SeedMultiplier;
                hash ^= hash >> OuterMixShift;
                hash *= FirstMixMultiplier;
                hash ^= hash >> InnerMixShift;
                hash *= SecondMixMultiplier;
                hash ^= hash >> OuterMixShift;
                return (int)(hash % (uint)PercentScale);
            }
        }

        /// <summary>
        /// 그날의 날씨. 첫날(day 가 FirstDay 이하)은 언제나 맑다. roll 이 rainPercent 보다 작으면 비,
        /// 그 다음 snowPercent 만큼이 눈, 나머지는 맑음이다. 확률은 0..PercentScale 로, 둘의 합은 PercentScale 로 잘라 본다.
        /// </summary>
        public static Weather PickWeather(int day, int roll, int rainPercent, int snowPercent)
        {
            if (day <= FirstDay)
            {
                return Weather.Clear;
            }

            int rain = Math.Max(0, Math.Min(PercentScale, rainPercent));
            int snow = Math.Max(0, Math.Min(PercentScale - rain, snowPercent));
            if (roll < rain)
            {
                return Weather.Rain;
            }

            return roll < rain + snow ? Weather.Snow : Weather.Clear;
        }
    }
}
