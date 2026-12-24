using System.Collections.Generic;
using CatGames.CatGolf.Data;

namespace CatGames.CatGolf.Progress
{
    /// <summary>
    /// 진행의 규칙 (허브 §6.5, §9). 홀 서른여섯의 HoleMark (0 번이 홀 1) 만 보고 셈하는 순수 함수다: 저장도 화면도 모른다.
    /// 열린 홀, 마친 코스, 도장의 수는 여기서 셈하고 어디에도 저장하지 않는다.
    /// </summary>
    public static class ProgressRules
    {
        /// <summary>이 타수부터 "이 홀은 나중에" 가 된다. 부칙 2 의 타수이기도 하다.</summary>
        public const int SkipStrokes = 8;

        /// <summary>한 홀의 도장 수.</summary>
        public const int StampsPerHole = 3;
        public const int HoleCount = HoleNumbers.Last - HoleNumbers.First + 1;
        public const int CourseCount = HoleCount / HoleNumbers.CourseLength;

        // 오늘의 홀은 거실을 마치면 열린다
        private const int DailyCourse = 0;

        public static bool IsValid(int number)
        {
            return number >= HoleNumbers.First && number <= HoleNumbers.Last;
        }

        /// <summary>그 홀을 할 수 있는가: 첫 홀이거나, 앞의 홀을 넣거나 넘어갔거나, 이미 해 본 홀이다.</summary>
        public static bool IsOpen(IReadOnlyList<HoleMark> marks, int number)
        {
            if (!IsValid(number)) return false;
            return number == HoleNumbers.First || Of(marks, number).IsPassed || Of(marks, number - 1).IsPassed;
        }

        /// <summary>코스(0 거실 … 3 골프장)의 홀을 모두 넣거나 넘어갔는가.</summary>
        public static bool IsCourseDone(IReadOnlyList<HoleMark> marks, int course)
        {
            int first = HoleNumbers.First + course * HoleNumbers.CourseLength;
            for (int number = first; number < first + HoleNumbers.CourseLength; number++)
            {
                if (!Of(marks, number).IsPassed) return false;
            }

            return true;
        }

        /// <summary>서른여섯을 모두 넣거나 넘어갔다: 엔딩이 열린다.</summary>
        public static bool IsEveryHolePassed(IReadOnlyList<HoleMark> marks)
        {
            for (int course = 0; course < CourseCount; course++)
            {
                if (!IsCourseDone(marks, course)) return false;
            }

            return true;
        }

        public static bool IsDailyOpen(IReadOnlyList<HoleMark> marks)
        {
            return IsCourseDone(marks, DailyCourse);
        }

        public static bool CanSkip(int strokes)
        {
            return strokes >= SkipStrokes;
        }

        /// <summary>코스의 마지막 홀인가.</summary>
        public static bool IsCourseEnd(int number)
        {
            return (number - HoleNumbers.First + 1) % HoleNumbers.CourseLength == 0;
        }

        /// <summary>모은 도장의 수. 셋을 모두 센다.</summary>
        public static int CountStamps(IReadOnlyList<HoleMark> marks)
        {
            int count = 0;
            for (int i = 0; i < marks.Count; i++) count += marks[i].StampCount;
            return count;
        }

        /// <summary>한 가지 도장의 수.</summary>
        public static int CountStamps(IReadOnlyList<HoleMark> marks, StampKind stamp)
        {
            int count = 0;
            for (int i = 0; i < marks.Count; i++)
            {
                if (marks[i].Has(stamp)) count++;
            }

            return count;
        }

        public static bool HasEveryStamp(IReadOnlyList<HoleMark> marks)
        {
            return CountStamps(marks) == HoleCount * StampsPerHole;
        }

        private static HoleMark Of(IReadOnlyList<HoleMark> marks, int number)
        {
            return marks[number - HoleNumbers.First];
        }
    }
}
