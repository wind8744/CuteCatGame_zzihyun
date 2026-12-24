using System;
using System.Collections.Generic;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Bots
{
    /// <summary>
    /// 오늘의 홀 여덟 주의 짜임 (허브 §9.2): 토요일은 긴 홀, 일요일은 거꾸로 치는 방, 평일은 월요일에서 금요일로 갈수록 어렵다.
    /// 목록의 0번이 2000-01-01, 토요일이라 길이가 7의 배수이면 자리를 7로 나눈 나머지가 요일이다.
    /// </summary>
    public static class DailyWeeks
    {
        public const int WeekLength = 7;
        public const int Weeks = 8;
        public const int Count = Weeks * WeekLength;
        public const int WeekdayCount = 5;

        /// <summary>그 자리(0부터)의 갈래.</summary>
        public static DailyKind KindAt(int index)
        {
            switch (index % WeekLength)
            {
                case 0: return DailyKind.Long;
                case 1: return DailyKind.Reversed;
                default: return DailyKind.Shifted;
            }
        }

        /// <summary>변형의 갈래. isLong 은 바탕 홀이 긴 홀인가이다.</summary>
        public static DailyKind KindOf(HoleVariant variant, HoleData room, bool isLong)
        {
            if (isLong) return DailyKind.Long;
            bool isTeeAtCup = Geometry.Distance(variant.TeeX, variant.TeeY, room.CupX, room.CupY) < Geometry.Distance(variant.TeeX, variant.TeeY, room.TeeX, room.TeeY);
            bool isCupAtTee = Geometry.Distance(variant.CupX, variant.CupY, room.TeeX, room.TeeY) < Geometry.Distance(variant.CupX, variant.CupY, room.CupX, room.CupY);
            return isTeeAtCup && isCupAtTee ? DailyKind.Reversed : DailyKind.Shifted;
        }

        /// <summary>같은 방이 일주일 안에 다시 나오지 않게 index 자리에 놓을 수 있나. 끝에서 처음으로 이어지는 곳도 본다. 빈 자리는 null 이다.</summary>
        public static bool CanPlace(IReadOnlyList<DailyHole> holes, int index, int number)
        {
            for (int apart = 1; apart < WeekLength; apart++)
            {
                DailyHole after = holes[(index + apart) % holes.Count];
                DailyHole before = holes[(index - apart + holes.Count) % holes.Count];
                if (after != null && after.Variant.Number == number || before != null && before.Variant.Number == number) return false;
            }

            return true;
        }

        /// <summary>짜임에서 어긋난 것. scoreOf 는 이름으로 도장의 잰 값을, roomOf 는 번호로 바탕 홀을 준다.</summary>
        public static List<string> FindFaults(IReadOnlyList<DailyHole> holes, Func<string, HoleScore> scoreOf, Func<int, HoleData> roomOf)
        {
            var faults = new List<string>();
            if (holes.Count != Count) faults.Add("오늘의 홀이 " + holes.Count + "개다 (" + Count + ")");
            if (holes.Count % WeekLength != 0) return faults;
            var seen = new HashSet<string>();
            for (int i = 0; i < holes.Count; i++)
            {
                DailyHole hole = holes[i];
                HoleScore score = scoreOf(hole.Name);
                if (score == null)
                {
                    faults.Add("잰 값이 없다: " + hole.Name);
                    continue;
                }

                DailyKind wanted = KindAt(i);
                DailyKind kind = KindOf(hole.Variant, roomOf(hole.Variant.Number), score.IsLong);
                if (kind != wanted) faults.Add(i + "째 자리는 " + wanted + " 인데 " + kind + " 이다: " + hole.Name);
                if (!CanPlace(holes, i, hole.Variant.Number)) faults.Add("같은 방이 일주일 안에 또 나온다: " + i + "째 " + hole.Name);

                // 거꾸로 치는 방은 드물어 되풀이해도 된다
                if (!seen.Add(hole.Name) && wanted != DailyKind.Reversed) faults.Add("두 번 나온다: " + hole.Name);
                bool followsWeekday = wanted == DailyKind.Shifted && KindAt(i - 1) == DailyKind.Shifted;
                if (followsWeekday && !(score.Human <= scoreOf(holes[i - 1].Name)?.Human)) faults.Add("전날보다 쉽다: " + i + "째 " + hole.Name);
            }

            return faults;
        }
    }
}
