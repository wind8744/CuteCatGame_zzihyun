using System;
using UnityEngine;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Headless;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 온라인 경기의 데이터 한 벌을 씬 밖에서 읽는 자리 (M2 S6b). 방을 열기 전에 타이틀이 이것으로 이 빌드의 지문을 잰다 (RoomIdentity.Measure):
    /// Game 씬을 미리 열지 않는다. 경기 (MatchRunner) 가 씬에서 쥔 것과 같은 에셋이어야 하고, 시험이 그것을 지킨다 (OnlineKitTests).
    /// 에셋 `SO_OnlineKit_Main` 은 빌더가 만든다.
    /// </summary>
    public sealed class OnlineKitAsset : ScriptableObject
    {
        [SerializeField] private SimTuningAsset _tuning;
        [SerializeField] private ItemTuningAsset _items;
        [SerializeField] private HazardTuningAsset _hazards;
        [SerializeField] private AiTuningAsset _ai;
        [SerializeField] private FeelSettingsAsset _feel;
        [SerializeField] private PersonaAsset _player;
        [SerializeField] private MatchMenuAsset _menu;
        [SerializeField] private HeroFursAsset _furs;

        public SimTuningAsset Tuning => _tuning;
        public ItemTuningAsset Items => _items;
        public HazardTuningAsset Hazards => _hazards;
        public AiTuningAsset Ai => _ai;
        public FeelSettingsAsset Feel => _feel;
        public PersonaAsset Player => _player;

        /// <summary>고를 수 있는 코스, 고양이, 수준. 방의 번호가 이 차례다.</summary>
        public MatchMenuAsset Menu => _menu;

        /// <summary>고를 수 있는 털. 방의 털 번호가 이 차례다.</summary>
        public HeroFursAsset Furs => _furs;

        /// <summary>온라인 경기의 데이터 한 벌을 새로 만든다 (경기가 만드는 것과 같은 길이다).</summary>
        public SimConfig BuildConfig()
        {
            return BuildConfig(_tuning, _items, _hazards, _ai, _player, _menu);
        }

        /// <summary>
        /// 온라인 경기의 데이터 한 벌: 고를 수 있는 코스, 고양이, 수준이 menu 의 차례로 다 들어간다 (OnlinePlan 의 번호가 가리키는 것).
        /// 경기와 타이틀이 이 한 줄로 만든다: 재료가 같으면 지문도 같다.
        /// </summary>
        public static SimConfig BuildConfig(
            SimTuningAsset tuning, ItemTuningAsset items, HazardTuningAsset hazards, AiTuningAsset ai, PersonaAsset player, MatchMenuAsset menu)
        {
            var courses = new CourseAsset[menu.CourseCount];
            for (int i = 0; i < courses.Length; i++) courses[i] = menu.GetCourse(i);
            var personas = new PersonaAsset[OnlinePlan.FirstMatePersona + menu.CatCount];
            personas[OnlinePlan.HeroPersona] = player;
            for (int i = 0; i < menu.CatCount; i++) personas[OnlinePlan.FirstMatePersona + i] = menu.GetCat(i);
            var levels = new AiLevelAsset[menu.LevelCount];
            for (int i = 0; i < levels.Length; i++) levels[i] = menu.GetLevel(i);
            return SimConfigFactory.Build(tuning, items, hazards, ai, courses, Array.Empty<MutatorAsset>(), personas, levels);
        }
    }
}
