using System;
using CatGames.CatMakja.Sim.Ai;

namespace CatGames.CatMakja.Sim.Headless
{
    /// <summary>한 경기를 돌리는 데 드는 데이터 한 벌. SO 에서 복사해 만든다 (Sim 은 SO 를 모른다).</summary>
    public sealed class SimConfig
    {
        public SimTuning Tuning { get; set; }
        public ItemTuning Items { get; set; }
        public CourseData Course { get; set; }
        public AiTuning Ai { get; set; }
        public AiPersona[] Personas { get; set; }
        public AiLevel[] Levels { get; set; }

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
