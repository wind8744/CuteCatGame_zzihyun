using System.Collections.Generic;
using CatGames.CatGolf.Data;

namespace CatGames.CatGolf.Progress
{
    /// <summary>
    /// 공 열둘을 얻는 조건 (허브 §9.2 의 표). 방울공은 처음부터, 골프공은 엔딩, 달은 "고양이의 한 수" 서른여섯이다.
    /// 나머지 아홉은 고비를 하나 넘을 때마다 다음 것 하나다. 고비는 코스의 끝 셋과 도장의 수 여섯이고, 어느 것을 먼저 넘든 공은 정해진 차례로 나온다.
    /// </summary>
    public static class BallRewards
    {
        // 골목까지다. 골프장의 끝은 엔딩이고 골프공이 따로 있다.
        private const int RewardedCourses = 3;

        // 도장의 고비. 홀마다 도장을 둘쯤 모으는 첫 판에서 코스의 끝 사이에 고르게 떨어지는 수다 (ProgressRulesTests 가 잰다).
        private static int[] StampSteps => new[] { 5, 12, 22, 30, 42, 52 };

        /// <summary>그 공을 얻었는가.</summary>
        public static bool Owns(BallKind ball, IReadOnlyList<HoleMark> marks, bool isEndingSeen)
        {
            switch (ball)
            {
                case BallKind.Golf: return isEndingSeen;
                case BallKind.Moon: return ProgressRules.CountStamps(marks, StampKind.Trick) == ProgressRules.HoleCount;
                default: return ball >= BallKind.Bell && ball <= BallKind.Snowball && (int)ball <= CountSteps(marks);
            }
        }

        /// <summary>다음 공이 나오는 도장의 수. 도장의 고비를 다 넘었으면 0 이다.</summary>
        public static int NextStampStep(IReadOnlyList<HoleMark> marks)
        {
            int stamps = ProgressRules.CountStamps(marks);
            foreach (int step in StampSteps)
            {
                if (stamps < step) return step;
            }

            return 0;
        }

        private static int CountSteps(IReadOnlyList<HoleMark> marks)
        {
            int count = 0;
            for (int course = 0; course < RewardedCourses; course++)
            {
                if (ProgressRules.IsCourseDone(marks, course)) count++;
            }

            int stamps = ProgressRules.CountStamps(marks);
            foreach (int step in StampSteps)
            {
                if (stamps >= step) count++;
            }

            return count;
        }
    }
}
