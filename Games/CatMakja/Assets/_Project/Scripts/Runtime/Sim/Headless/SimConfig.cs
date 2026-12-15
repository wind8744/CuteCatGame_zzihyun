using System;
using CatGames.CatMakja.Sim.Ai;

namespace CatGames.CatMakja.Sim.Headless
{
    /// <summary>한 경기를 돌리는 데 드는 데이터 한 벌. SO 에서 복사해 만든다 (Sim 은 SO 를 모른다).</summary>
    public sealed class SimConfig
    {
        public SimTuning Tuning { get; set; }
        public ItemTuning Items { get; set; }
        public HazardTuning Hazards { get; set; }

        /// <summary>지금 돌릴 코스. Courses 가운데 하나다.</summary>
        public CourseData Course { get; set; }
        public CourseData[] Courses { get; set; }
        public MutatorData[] Mutators { get; set; }

        /// <summary>지금 걸린 변형 규칙 (없으면 null).</summary>
        public MutatorData Mutator { get; set; }
        public AiTuning Ai { get; set; }
        public AiPersona[] Personas { get; set; }
        public AiLevel[] Levels { get; set; }

        /// <summary>대회의 판들. 차례가 곧 대진표의 순서다.</summary>
        public CupRoundData[] Rounds { get; set; } = Array.Empty<CupRoundData>();

        /// <summary>매운맛 리그의 판들.</summary>
        public CupRoundData[] League { get; set; } = Array.Empty<CupRoundData>();

        /// <summary>코스와 변형 규칙만 바꾼 한 벌. 나머지 데이터는 함께 쓴다.</summary>
        public SimConfig With(string course, string mutator = null)
        {
            var copy = (SimConfig)MemberwiseClone();
            copy.Course = FindCourse(course);
            copy.Mutator = string.IsNullOrEmpty(mutator) ? null : FindMutator(mutator);
            return copy;
        }

        public CourseData FindCourse(string name)
        {
            foreach (CourseData c in Courses)
            {
                if (c.Name == name) return c;
            }

            throw new ArgumentException("course not found: " + name);
        }

        public MutatorData FindMutator(string name)
        {
            foreach (MutatorData m in Mutators)
            {
                if (m.Name == name) return m;
            }

            throw new ArgumentException("mutator not found: " + name);
        }

        public AiPersona Persona(string name)
        {
            foreach (AiPersona p in Personas)
            {
                if (p.Name == name) return p;
            }

            throw new ArgumentException("persona not found: " + name);
        }

        public AiLevel Level(string name)
        {
            foreach (AiLevel l in Levels)
            {
                if (l.Name == name) return l;
            }

            throw new ArgumentException("level not found: " + name);
        }
    }
}
