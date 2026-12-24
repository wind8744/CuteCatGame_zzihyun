namespace CatGames.CatGolf.Data
{
    /// <summary>홀의 번호는 1 부터 이어진다. 넷째 코스의 끝이 마지막이다.</summary>
    public static class HoleNumbers
    {
        public const int First = 1;
        public const int Last = 36;

        /// <summary>한 코스의 홀 수.</summary>
        public const int CourseLength = 9;

        // "놓아주기": 덮쳐서 당기지 않고 떼어 세우는 것(잡기)이 한 수인 홀
        private const int CatchHole = 29;

        // 바닥이 어두운 홀. 그림의 대비를 재는 golf_check.py 의 NIGHT 와 같다: 골목 전부와 골프장의 앞 셋이다.
        private const int FirstNight = 19;
        private const int LastNight = 30;

        // 바퀴 달린 상자를 쓰는 코스 (새벽 골프장)
        private const int WheeledCourse = 3;

        // 긴 홀 셋은 두 타가 가장 좋은 수다 (허브 §6.5)
        private const int BestOfLong = 2;

        /// <summary>"고양이의 한 수" 도장을 받는 타수: 짧은 홀은 한 번, 긴 홀은 두 번이다.</summary>
        public static int BestStrokesOf(int number)
        {
            switch (number)
            {
                case 9:
                case 18:
                case 27:
                    return BestOfLong;
                default:
                    return 1;
            }
        }

        /// <summary>그 타수로 넣은 것이 "고양이의 한 수" 인가. 0 은 아직 못 넣은 것이다.</summary>
        public static bool IsBest(int number, int strokes)
        {
            return strokes > 0 && strokes <= BestStrokesOf(number);
        }

        /// <summary>당기지 않고 떼는 덮치기(잡기)를 묻는 홀인가.</summary>
        public static bool AsksForCatch(int number)
        {
            return number == CatchHole;
        }

        /// <summary>그 홀이 있는 코스 (0 거실, 1 마당, 2 골목, 3 골프장).</summary>
        public static int CourseOf(int number)
        {
            return (number - First) / CourseLength;
        }

        /// <summary>코스의 마지막 홀인가.</summary>
        public static bool IsCourseEnd(int number)
        {
            return number % CourseLength == 0;
        }

        /// <summary>바닥이 어두워 고양이 뒤에 옅은 자리를 까는 홀인가.</summary>
        public static bool IsNight(int number)
        {
            return number >= FirstNight && number <= LastNight;
        }

        /// <summary>상자에 바퀴가 달린 홀인가.</summary>
        public static bool HasWheeledBoxes(int number)
        {
            return CourseOf(number) == WheeledCourse;
        }

        /// <summary>그 번호에서 shift 만큼 간 홀. 끝에서 넘으면 처음으로 돈다.</summary>
        public static int Step(int number, int shift)
        {
            const int Count = Last - First + 1;
            return First + ((number - First + shift) % Count + Count) % Count;
        }
    }
}
