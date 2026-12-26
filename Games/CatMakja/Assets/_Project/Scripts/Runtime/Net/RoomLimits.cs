using System;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Net
{
    /// <summary>
    /// 방에서 고를 수 있는 것의 목록 (이 빌드의 데이터에서 온다. 게임 쪽 RoomPlans 가 만든다). 번호는 온라인 경기의 차림 (OnlinePlan) 이 쓰는 것과 같다.
    /// 방장은 손님의 청을, 손님은 방장의 상태를 이 범위로 검사한다. 지문 (Print) 이 다른 빌드끼리는 방에서 만나지 않는다.
    /// </summary>
    public sealed class RoomLimits
    {
        private const uint FnvStart = 2166136261u;
        private const uint FnvPrime = 16777619u;

        private readonly int[] _courses;

        /// <summary>
        /// courses 는 방에서 고를 수 있는 코스의 번호들 (차례대로), mates 는 고를 수 있는 고양이의 수, furs 는 털의 수, levels 는 AI 수준의 수,
        /// level 은 온라인 경기의 AI 수준, startItem 과 mateItem 은 사람과 AI 짝꿍이 방에서 들고 가는 소품이다.
        /// gentleLevel 은 협동 (사람들이 AI 팀과 겨루는 경기) 에서 방장이 대신 고를 수 있는 순한 수준이다. 주지 않으면 (음수) level 과 같다: 고를 것이 없다.
        /// </summary>
        public RoomLimits(int[] courses, int mates, int furs, int levels, int level, ItemKind startItem, ItemKind mateItem, int gentleLevel = -1)
        {
            if (courses == null) throw new ArgumentNullException(nameof(courses));
            if (courses.Length == 0 || courses.Length > byte.MaxValue) throw new ArgumentException("고를 코스가 하나는 있어야 한다", nameof(courses));
            foreach (int course in courses)
            {
                if (course < 0 || course >= RoomState.AnyCourse) throw new ArgumentOutOfRangeException(nameof(courses));
            }

            // AI 가 앉을 수 있는 자리 (넷에서 방장을 뺀 셋) 가 서로 다른 고양이를 받아야 한다
            if (mates < RoomState.SeatCount - 1 || mates >= RoomWire.Nobody) throw new ArgumentOutOfRangeException(nameof(mates));
            if (furs < 1 || furs > byte.MaxValue) throw new ArgumentOutOfRangeException(nameof(furs));
            if (levels < 1 || levels > byte.MaxValue || level < 0 || level >= levels) throw new ArgumentOutOfRangeException(nameof(level));
            _courses = (int[])courses.Clone();
            MateCount = mates;
            FurCount = furs;
            LevelCount = levels;
            Level = level;
            GentleLevel = gentleLevel < 0 ? level : gentleLevel;
            if (GentleLevel >= levels) throw new ArgumentOutOfRangeException(nameof(gentleLevel));
            StartItem = startItem;
            MateItem = mateItem;
        }

        public int CourseCount => _courses.Length;
        public int MateCount { get; }
        public int FurCount { get; }
        public int LevelCount { get; }
        public int Level { get; }

        /// <summary>협동에서 방장이 고를 수 있는 순한 수준 (RoomState.IsGentle). 없으면 Level 과 같다.</summary>
        public int GentleLevel { get; }
        public ItemKind StartItem { get; }
        public ItemKind MateItem { get; }

        /// <summary>소품의 종류 수 (None 포함). 선에 실린 소품을 이 범위로 검사한다.</summary>
        public int ItemCount => (int)ItemKind.Vacuum + 1;

        /// <summary>고를 수 있는 코스의 index 번째 (코스 번호).</summary>
        public int CourseAt(int index)
        {
            return _courses[index];
        }

        /// <summary>그 코스 번호를 방에서 고를 수 있는가.</summary>
        public bool HasCourse(int course)
        {
            for (int i = 0; i < _courses.Length; i++)
            {
                if (_courses[i] == course) return true;
            }

            return false;
        }

        /// <summary>목록의 지문. 방장과 다르면 서로의 번호가 다른 것을 가리킨다.</summary>
        public uint Print()
        {
            uint h = FnvStart;
            h = Fold(h, _courses.Length);
            for (int i = 0; i < _courses.Length; i++)
            {
                h = Fold(h, _courses[i]);
            }

            h = Fold(h, MateCount);
            h = Fold(h, FurCount);
            h = Fold(h, LevelCount);
            h = Fold(h, Level);
            h = Fold(h, GentleLevel);
            h = Fold(h, (int)StartItem);
            h = Fold(h, (int)MateItem);
            return Fold(h, ItemCount);
        }

        private static uint Fold(uint hash, int value)
        {
            return (hash ^ (uint)value) * FnvPrime;
        }
    }
}
