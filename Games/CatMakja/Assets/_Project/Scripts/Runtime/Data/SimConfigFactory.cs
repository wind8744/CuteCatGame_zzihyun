using System;
using CatGames.CatMakja.Sim.Ai;
using CatGames.CatMakja.Sim.Headless;

namespace CatGames.CatMakja.Data
{
    /// <summary>SO 에셋을 시뮬레이션이 쓰는 평범한 데이터 한 벌로 복사한다 (허브 §14.1).</summary>
    public static class SimConfigFactory
    {
        /// <summary>경기 하나에 드는 데이터. 게임도 헤드리스 보고도 이것으로 시작한다.</summary>
        public static SimConfig Build(SimTuningAsset tuning, ItemTuningAsset items, AiTuningAsset ai, CourseAsset course, PersonaAsset[] personas, AiLevelAsset[] levels)
        {
            if (tuning == null) throw new ArgumentNullException(nameof(tuning));
            if (items == null) throw new ArgumentNullException(nameof(items));
            if (ai == null) throw new ArgumentNullException(nameof(ai));
            if (course == null) throw new ArgumentNullException(nameof(course));
            if (personas == null) throw new ArgumentNullException(nameof(personas));
            if (levels == null) throw new ArgumentNullException(nameof(levels));

            var simPersonas = new AiPersona[personas.Length];
            for (int i = 0; i < simPersonas.Length; i++)
            {
                simPersonas[i] = personas[i].ToSim();
            }

            var simLevels = new AiLevel[levels.Length];
            for (int i = 0; i < simLevels.Length; i++)
            {
                simLevels[i] = levels[i].ToSim();
            }

            return new SimConfig
            {
                Tuning = tuning.ToSim(),
                Items = items.ToSim(),
                Ai = ai.ToSim(),
                Course = course.ToSim(),
                Personas = simPersonas,
                Levels = simLevels,
            };
        }
    }
}
