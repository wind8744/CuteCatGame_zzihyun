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

        private const int StampStepCount = 6;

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
            for (int i = 0; i < StampStepCount; i++)
            {
                if (stamps < StampStep(i)) return StampStep(i);
            }

            return 0;
        }

        /// <summary>끝내면 공이 나오는 코스가 남았는가.</summary>
        public static bool HasCourseLeft(IReadOnlyList<HoleMark> marks)
        {
            return CountCourses(marks) < RewardedCourses;
        }

        // 도장의 고비. 앞의 넷은 홀마다 도장을 둘쯤 모으는 첫 판에서 코스의 끝 사이에 고르게 떨어지고, 뒤의 둘은 첫 판의 끝과 엔딩 뒤에 온다 (ProgressRulesTests 가 잰다).
        // 배열로 두지 않는다: 쓸 공을 물을 때마다 할당이 난다.
        private static int StampStep(int index)
        {
            switch (index)
            {
                case 0: return 5;
                case 1: return 12;
                case 2: return 22;
                case 3: return 30;
                case 4: return 68;
                default: return 88;
            }
        }

        private static int CountSteps(IReadOnlyList<HoleMark> marks)
        {
            int count = CountCourses(marks);
            int stamps = ProgressRules.CountStamps(marks);
            for (int i = 0; i < StampStepCount; i++)
            {
                if (stamps >= StampStep(i)) count++;
            }

            return count;
        }

        private static int CountCourses(IReadOnlyList<HoleMark> marks)
        {
            int count = 0;
            for (int course = 0; course < RewardedCourses; course++)
            {
                if (ProgressRules.IsCourseDone(marks, course)) count++;
            }

            return count;
        }
    }
}
