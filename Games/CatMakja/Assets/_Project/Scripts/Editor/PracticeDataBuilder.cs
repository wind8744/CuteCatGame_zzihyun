using System;
using UnityEditor;
using UnityEngine;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Headless;

namespace CatGames.CatMakja.Editor
{
    /// <summary>
    /// 연습의 골목과 다섯 장면 (허브 §11.1). 경기의 코스보다 성기다: 장면마다 할 일이 하나만 보이게 길목도 하나, 길도 하나다.
    /// 배치는 사람이 화면을 보며 고치는 값이라 시작값 글이 아니라 여기에 있다. 길목의 줄은 경기와 같다 (그림과 진행 막대가 그 높이를 안다).
    /// </summary>
    internal static class PracticeDataBuilder
    {
        private const float Width = 7f;
        private const float Length = 72f;
        private const float Thickness = 0.8f;
        private const float BlockWait = 2.2f;

        private static readonly GapData[] s_none = Array.Empty<GapData>();

        public static void Build()
        {
            MakjaDataBuilder.WriteCourse(Course(), MakjaDataBuilder.LoadOrCreate<CourseAsset>(MakjaPaths.Course(MakjaPaths.PracticeCourse)));

            var practice = new SerializedObject(MakjaDataBuilder.LoadOrCreate<PracticeAsset>(MakjaPaths.Practice));
            SceneKit.SetObject(practice, "_course", MakjaDataBuilder.LoadRequired<CourseAsset>(MakjaPaths.Course(MakjaPaths.PracticeCourse)));
            SceneKit.SetObject(practice, "_level", MakjaDataBuilder.LoadRequired<AiLevelAsset>(MakjaPaths.AiLevel(BalanceReport.Easy)));
            SceneKit.SetObject(practice, "_partner", Persona(BalanceReport.Kkami));
            SceneKit.SetObject(practice, "_runner", Persona(BalanceReport.Nabi));
            SceneKit.SetObject(practice, "_mate", Persona(BalanceReport.Mochi));

            SerializedProperty scenes = SceneKit.Find(practice, "_scenes");
            scenes.ClearArray();
            practice.ApplyModifiedPropertiesWithoutUndo();
            scenes.arraySize = 5;
            Scene(scenes, 0, PracticeGoal.Move, new Vector2(0f, 2f), null, default, false, 8f);

            // 상자 더미는 모아 치기로만 무너진다 (§9). 그래서 모아 치기를 배운 다음에 나온다.
            Scene(scenes, 1, PracticeGoal.Pass, new Vector2(0f, 7.5f), BalanceReport.Mochi, new Vector2(0f, 11.6f), true, 14.5f);
            Scene(scenes, 2, PracticeGoal.Charge, new Vector2(0f, 15f), BalanceReport.Kkami, new Vector2(0f, 19.5f), false, 22.3f);
            Scene(scenes, 3, PracticeGoal.Break, new Vector2(0f, 20.5f), null, default, false, 26.5f);

            // 막기는 때를 맞추는 일이다. 글을 읽고 나비를 본 다음에 달려온다. 더 멀리서 오게 하면 카메라가 내려가 내 고양이가 안내 글 뒤로 숨는다.
            Scene(scenes, 4, PracticeGoal.Block, new Vector2(0f, 35.6f), BalanceReport.Nabi, new Vector2(0f, 28.5f), false, 39f, BlockWait);
            practice.ApplyModifiedPropertiesWithoutUndo();
        }

        private static CourseData Course()
        {
            var middle = new[] { new GapData(0f, 2.4f) };
            return new CourseData
            {
                Name = MakjaPaths.PracticeCourse,
                Map = MapKind.Alley,
                Width = Width,
                Length = Length,
                ChokeThickness = Thickness,
                Chokes = new[]
                {
                    new ChokeData { Y = 12f, Gaps = middle, Boxes = s_none },
                    new ChokeData { Y = 24f, Gaps = s_none, Boxes = middle },
                    new ChokeData { Y = 36f, Gaps = new[] { new GapData(0f, 2.2f) }, Boxes = s_none },
                    new ChokeData { Y = 48f, Gaps = middle, Boxes = s_none },
                    new ChokeData { Y = 60f, Gaps = middle, Boxes = s_none },
                },
            };
        }

        private static void Scene(SerializedProperty scenes, int index, PracticeGoal goal, Vector2 player, string other, Vector2 otherAt, bool isAsleep, float goalY, float otherWaits = 0f)
        {
            SerializedProperty scene = scenes.GetArrayElementAtIndex(index);
            scene.FindPropertyRelative("_goal").intValue = (int)goal;
            scene.FindPropertyRelative("_player").vector2Value = player;
            scene.FindPropertyRelative("_other").objectReferenceValue = other == null ? null : Persona(other);
            scene.FindPropertyRelative("_otherAt").vector2Value = otherAt;
            scene.FindPropertyRelative("_isOtherAsleep").boolValue = isAsleep;
            scene.FindPropertyRelative("_goalY").floatValue = goalY;
            scene.FindPropertyRelative("_otherWaits").floatValue = otherWaits;
        }

        private static PersonaAsset Persona(string name)
        {
            return MakjaDataBuilder.LoadRequired<PersonaAsset>(MakjaPaths.Persona(name));
        }
    }
}
