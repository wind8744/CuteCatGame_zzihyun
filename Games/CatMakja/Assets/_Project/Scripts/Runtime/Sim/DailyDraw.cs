using System;

namespace CatGames.CatMakja.Sim
{
    /// <summary>
    /// 날짜에서 오늘의 골목을 뽑는다 (허브 §11.2). 날짜의 번호만 보고 정수 셈만 하므로 기기와 .NET 버전이 달라도 같다.
    /// 코스와 변형 규칙은 주머니에서 하나씩 꺼낸다: 다 나올 때까지 되풀이하지 않고, 이틀 내리 같은 것이 나오지 않는다.
    /// </summary>
    public readonly struct DailyDraw
    {
        // 주머니마다 다른 흐름. 바꾸면 모든 날의 골목이 바뀐다.
        private const uint CourseStream = 101u;
        private const uint MutatorStream = 202u;
        private const uint PartnerStream = 303u;
        private const uint RunnerStream = 404u;
        private const uint OrderStream = 505u;
        private const uint SeedStream = 606u;

        // 이보다 적으면 섞을 것이 없어 차례로 꺼낸다
        private const int MinToShuffle = 3;

        private DailyDraw(int course, int mutator, int partner, bool swapsEnemies, bool playerRunsFirst, uint seed)
        {
            Course = course;
            Mutator = mutator;
            Partner = partner;
            SwapsEnemies = swapsEnemies;
            PlayerRunsFirst = playerRunsFirst;
            Seed = seed;
        }

        /// <summary>코스 목록의 번호.</summary>
        public int Course { get; }

        /// <summary>변형 규칙 목록의 번호. 0 은 "없음" 이고 1 부터 첫 규칙이다.</summary>
        public int Mutator { get; }

        /// <summary>짝꿍의 번호. 나머지 둘이 상대다.</summary>
        public int Partner { get; }

        /// <summary>상대의 달리는 쪽이 둘 가운데 뒤의 고양이인가.</summary>
        public bool SwapsEnemies { get; }
        public bool PlayerRunsFirst { get; }

        /// <summary>경기의 씨앗.</summary>
        public uint Seed { get; }

        /// <summary>day 는 날마다 1 씩 느는 번호다.</summary>
        public static DailyDraw For(int day, int courses, int mutators, int partners)
        {
            if (courses < 1 || mutators < 0 || partners < 1) throw new ArgumentOutOfRangeException(nameof(courses), "뽑을 것이 없다");
            uint key = unchecked((uint)day);
            return new DailyDraw(
                FromBag(day, courses, CourseStream),
                FromBag(day, mutators + 1, MutatorStream),
                FromBag(day, partners, PartnerStream),
                SimRandom.Mix(key, RunnerStream) % 2u == 1u,
                SimRandom.Mix(key, OrderStream) % 2u == 1u,
                SimRandom.Mix(key, SeedStream));
        }

        private static int FromBag(int day, int size, uint stream)
        {
            int place = day % size;
            if (place < 0) place += size;
            if (size < MinToShuffle) return place;

            // 앞 주머니의 마지막과 이 주머니의 처음이 같으면 둘째와 바꾼다 (마지막 자리는 바뀌지 않으므로 사슬이 되지 않는다)
            int bag = (day - place) / size;
            int[] order = Shuffle(bag, size, stream);
            if (order[0] == Shuffle(bag - 1, size, stream)[size - 1]) (order[0], order[1]) = (order[1], order[0]);
            return order[place];
        }

        private static int[] Shuffle(int bag, int size, uint stream)
        {
            uint seed = SimRandom.Mix(unchecked((uint)bag), stream);
            var order = new int[size];
            for (int i = 0; i < size; i++)
            {
                int j = (int)(SimRandom.Mix(seed, (uint)i) % (uint)(i + 1));
                order[i] = order[j];
                order[j] = i;
            }

            return order;
        }
    }
}
