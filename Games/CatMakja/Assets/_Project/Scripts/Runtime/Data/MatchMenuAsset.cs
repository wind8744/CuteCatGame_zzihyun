using System;
using UnityEngine;

namespace CatGames.CatMakja.Data
{
    /// <summary>
    /// 경기를 고를 때 내놓는 것들: 코스, 고양이, 난이도, 변형 규칙 (허브 §11.2). 자유 대전이 보여 주고 오늘의 골목이 여기서 뽑는다.
    /// 에셋 `SO_MatchMenu_Main` 은 빌더가 만든다. 목록의 차례가 날마다의 뽑기를 정하므로 새 것은 뒤에 붙인다.
    /// </summary>
    public sealed class MatchMenuAsset : ScriptableObject
    {
        // 맵마다 코스가 나란히 온다
        [SerializeField] private CourseAsset[] _courses = Array.Empty<CourseAsset>();
        [SerializeField] private PersonaAsset[] _cats = Array.Empty<PersonaAsset>();
        [SerializeField] private AiLevelAsset[] _levels = Array.Empty<AiLevelAsset>();
        [SerializeField] private MutatorAsset[] _mutators = Array.Empty<MutatorAsset>();

        // 처음 골라져 있는 난이도이자 오늘의 골목의 난이도
        [SerializeField] private int _normalLevel;

        // 순한 맛: 기록에 남지 않는다
        [SerializeField] private int _gentleLevel;

        public int CourseCount => _courses.Length;
        public int CatCount => _cats.Length;
        public int LevelCount => _levels.Length;
        public int MutatorCount => _mutators.Length;
        public int NormalLevel => _normalLevel;
        public int GentleLevel => _gentleLevel;

        public CourseAsset GetCourse(int index)
        {
            return _courses[index];
        }

        public PersonaAsset GetCat(int index)
        {
            return _cats[index];
        }

        public AiLevelAsset GetLevel(int index)
        {
            return _levels[index];
        }

        /// <summary>0 은 "없음"(null) 이고 1 부터 첫 규칙이다.</summary>
        public MutatorAsset GetMutator(int choice)
        {
            return choice == 0 ? null : _mutators[choice - 1];
        }

        public bool IsGentle(int level)
        {
            return level == _gentleLevel;
        }

        /// <summary>그 코스를 빼고 같은 맵인 다음 코스. 하나뿐이면 그대로다.</summary>
        public int NextCourseInMap(int course)
        {
            int next = course;
            do
            {
                next = (next + 1) % _courses.Length;
            }
            while (_courses[next].Map != _courses[course].Map);
            return next;
        }

        /// <summary>다음 맵의 첫 코스.</summary>
        public int NextMap(int course)
        {
            int next = course;
            while (_courses[next].Map == _courses[course].Map)
            {
                next = (next + 1) % _courses.Length;
                if (next == course) break;
            }

            return next;
        }

        /// <summary>그 맵의 몇째 코스인가 (1 부터).</summary>
        public int NumberInMap(CourseAsset course)
        {
            int number = 1;
            foreach (CourseAsset other in _courses)
            {
                if (other == course) break;
                if (other.Map == course.Map) number++;
            }

            return number;
        }

        /// <summary>짝꿍이 아닌 나머지 둘 가운데 하나 (0 이 달리는 쪽).</summary>
        public PersonaAsset GetEnemy(int partner, bool swaps, int seat)
        {
            int wanted = swaps ? 1 - seat : seat;
            for (int i = 0; i < _cats.Length; i++)
            {
                if (i == partner) continue;
                if (wanted == 0) return _cats[i];
                wanted--;
            }

            throw new ArgumentOutOfRangeException(nameof(seat));
        }
    }
}
