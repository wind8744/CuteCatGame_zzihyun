using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Proto;
using CatGames.CatMakja.Sim.Headless;
using CatGames.CatMakja.View;

namespace CatGames.CatMakja.Editor
{
    /// <summary>
    /// 임시 판의 씬(`ProtoMatch`)을 만든다 (M1 S1). 같은 판을 `Game` 씬에도 진짜 그림으로 놓는다 (AddMatch).
    /// 도형과 HUD 는 실행할 때 코드가 그리므로 씬에는 뼈대와 SO 참조만 있다.
    /// </summary>
    public static class ProtoSceneBuilder
    {
        private const string MatchName = "ProtoMatch";
        private const string ViewName = "World";
        private const string HudName = "UI_ProtoHud";
        private const int NormalLevel = 1;

        // 우리 팀은 히어로와 까미, 상대는 나비(깃발)와 모찌다. 헤드리스 보고의 첫 짝과 같다.
        private const string PlayerPersona = BalanceReport.Hero;

        [MenuItem("CatGames/Makja/Build Proto Scene (overwrites)")]
        public static void Build()
        {
            Scene scene = SceneKit.OpenEmptied(MakjaPaths.ProtoScene, Color.black, out Camera camera);
            MatchRunner match = AddMatch<ProtoWorldView>(camera, out _);
            var serialized = new SerializedObject(match);
            SceneKit.SetObject(serialized, "_protoHud", SceneKit.CreateCanvas(HudName, 0, false).gameObject.AddComponent<ProtoHud>());
            serialized.ApplyModifiedPropertiesWithoutUndo();
            SceneKit.Save(scene);

            // PlayMode 테스트가 이름으로 불러오므로 빌드 목록에 남긴다
            ProjectSetup.RegisterBuildScenes();
        }

        /// <summary>열린 씬에 판 하나(경기, 세계의 그림, EventSystem)를 놓고 카메라에 잇는다. 그림의 참조와 HUD 는 부른 쪽이 채운다.</summary>
        internal static MatchRunner AddMatch<TView>(Camera camera, out TView view) where TView : MatchView
        {
            MatchCamera matchCamera = camera.GetComponent<MatchCamera>();
            if (matchCamera == null) matchCamera = camera.gameObject.AddComponent<MatchCamera>();

            var matchObject = new GameObject(MatchName);
            var viewObject = new GameObject(ViewName);
            viewObject.transform.SetParent(matchObject.transform, false);
            view = viewObject.AddComponent<TView>();
            SceneKit.CreateEventSystem();

            MatchRunner match = matchObject.AddComponent<MatchRunner>();
            var serialized = new SerializedObject(match);
            SceneKit.SetObject(serialized, "_tuning", MakjaDataBuilder.LoadRequired<SimTuningAsset>(MakjaPaths.SimTuning));
            SceneKit.SetObject(serialized, "_items", MakjaDataBuilder.LoadRequired<ItemTuningAsset>(MakjaPaths.ItemTuning));
            SceneKit.SetObject(serialized, "_ai", MakjaDataBuilder.LoadRequired<AiTuningAsset>(MakjaPaths.AiTuning));
            SceneKit.SetObject(serialized, "_hazards", MakjaDataBuilder.LoadRequired<HazardTuningAsset>(MakjaPaths.HazardTuning));
            SceneKit.SetObject(serialized, "_protoCourse", MakjaDataBuilder.LoadRequired<CourseAsset>(MakjaPaths.Course(MakjaPaths.Courses[0])));
            SerializedProperty rivals = SceneKit.Find(serialized, "_protoRivals");
            rivals.FindPropertyRelative("_partner").objectReferenceValue = Persona(BalanceReport.Kkami);
            rivals.FindPropertyRelative("_enemyRunner").objectReferenceValue = Persona(BalanceReport.Nabi);
            rivals.FindPropertyRelative("_enemyMate").objectReferenceValue = Persona(BalanceReport.Mochi);
            SceneKit.SetObject(serialized, "_feel", MakjaDataBuilder.LoadRequired<FeelSettingsAsset>(MakjaPaths.FeelSettings));
            SceneKit.SetObject(serialized, "_player", Persona(PlayerPersona));
            SceneKit.SetObject(serialized, "_camera", matchCamera);
            SceneKit.SetObject(serialized, "_view", view);

            string[] levels = { BalanceReport.Easy, BalanceReport.Normal, BalanceReport.Hard };
            SceneKit.SetObjects(
                serialized, "_levels",
                System.Array.ConvertAll(levels, level => (Object)MakjaDataBuilder.LoadRequired<AiLevelAsset>(MakjaPaths.AiLevel(level))));
            SceneKit.Find(serialized, "_startLevel").intValue = NormalLevel;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return match;
        }

        private static PersonaAsset Persona(string name)
        {
            return MakjaDataBuilder.LoadRequired<PersonaAsset>(MakjaPaths.Persona(name));
        }
    }
}
