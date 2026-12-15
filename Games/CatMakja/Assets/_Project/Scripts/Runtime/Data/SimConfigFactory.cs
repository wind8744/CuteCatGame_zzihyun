using System;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Ai;
using CatGames.CatMakja.Sim.Headless;

namespace CatGames.CatMakja.Data
{
    /// <summary>SO 에셋을 시뮬레이션이 쓰는 평범한 데이터 한 벌로 복사한다 (허브 §14.1).</summary>
    public static class SimConfigFactory
    {
        /// <summary>경기 하나에 드는 데이터. 게임도 헤드리스 보고도 이것으로 시작한다. 첫 코스가 지금 코스가 된다. 대회와 리그의 판은 승률 보고만 쓴다.</summary>
        public static SimConfig Build(SimTuningAsset tuning, ItemTuningAsset items, HazardTuningAsset hazards, AiTuningAsset ai, CourseAsset[] courses, MutatorAsset[] mutators, PersonaAsset[] personas, AiLevelAsset[] levels, CupRoundAsset[] rounds = null, CupRoundAsset[] league = null)
        {
            if (tuning == null) throw new ArgumentNullException(nameof(tuning));
            if (items == null) throw new ArgumentNullException(nameof(items));
            if (ai == null) throw new ArgumentNullException(nameof(ai));
            if (hazards == null) throw new ArgumentNullException(nameof(hazards));
            if (courses == null || courses.Length == 0) throw new ArgumentException("no course", nameof(courses));
            if (mutators == null) throw new ArgumentNullException(nameof(mutators));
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

            CourseData[] simCourses = Array.ConvertAll(courses, c => c.ToSim());
            return new SimConfig
            {
                Tuning = tuning.ToSim(),
                Items = items.ToSim(),
                Hazards = hazards.ToSim(),
                Ai = ai.ToSim(),
                Course = simCourses[0],
                Courses = simCourses,
                Mutators = Array.ConvertAll(mutators, m => m.ToSim()),
                Personas = simPersonas,
                Levels = simLevels,
                Rounds = rounds == null ? Array.Empty<CupRoundData>() : Array.ConvertAll(rounds, r => r.ToSim()),
                League = league == null ? Array.Empty<CupRoundData>() : Array.ConvertAll(league, r => r.ToSim()),
            };
        }
    }
}
