using System;

namespace CatGames.CatPool.Sim
{
    /// <summary>
    /// 오늘의 한 수의 달력 (허브 §9): 쉰두 주치를 월요일부터 돌려 쓴다. 7의 배수라 몇 해가 지나도 요일이 어긋나지 않는다.
    /// 날은 2000-01-01 이 0 인 번호다 (저장 `oneshot` 과 같다). 시계는 부르는 쪽이 본다.
    /// </summary>
    public static class OneShotDays
    {
        public const int Count = 364;
        public const int DaysPerWeek = 7;

        // 2000-01-03 이 월요일이다
        private const int FirstMonday = 2;

        // 서른여섯 문제의 번호와 겹치지 않는다
        private const int FirstNumber = 1001;

        /// <summary>그날의 문제가 몇째인가 (0부터 363). 2000년 앞의 날도 된다.</summary>
        public static int IndexOf(int day)
        {
            int index = (int)(((long)day - FirstMonday) % Count);
            return index < 0 ? index + Count : index;
        }

        /// <summary>그 차례의 문제가 묻는 것. 요일마다 정해져 있다.</summary>
        public static OneShotKind KindOf(int index)
        {
            if (index < 0 || index >= Count) throw new ArgumentOutOfRangeException(nameof(index), index, "없는 날이다");
            switch (index % DaysPerWeek)
            {
                case 0: return OneShotKind.Pot;
                case 1: return OneShotKind.Catch;
                case 2: return OneShotKind.CueBall;
                case 3: return OneShotKind.Sleeper;
                case 4: return OneShotKind.Steal;
                case 5: return OneShotKind.Two;
                default: return OneShotKind.MouseHole;
            }
        }

        public static int NumberOf(int index) => FirstNumber + index;
    }
}
