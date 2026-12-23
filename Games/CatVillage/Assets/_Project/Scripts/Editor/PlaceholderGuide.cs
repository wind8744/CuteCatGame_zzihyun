using System;
using System.Collections.Generic;
using UnityEditor;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using static CatGames.CatVillage.Editor.EditorAssetUtil;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 안내의 목표 표와 수치 (M10f S3). 아래의 표가 SO_GuideSettings_Main 의 값의 원본이다. 반복 실행해도 같은 결과다.
    /// 이끄는 범위를 줄이려면 CreateGoals 의 줄만 빼고 빌더를 다시 돌린다. 코드와 저장 형식은 그대로다 (저장에 남은 뺀 줄의 id 는 아무 일도 하지 않는다).
    /// </summary>
    internal static class PlaceholderGuide
    {
        internal const string SettingsAssetPath = PlaceholderWorldBuilder.DataFolder + "/SO_GuideSettings_Main.asset";

        // 첫날 심을 칸. 가방의 시작 씨앗보다 적어 첫날 안에 끝난다 (모자라면 심을 수 있는 만큼으로 줄어든다).
        internal const int PlantCount = 4;

        private const float PointerStep = 0.25f;
        private const float PointerSwitchCells = 1f;

        /// <summary>목표 표. 위에서부터 보일 차례다. id 는 저장에 남으므로 내보낸 뒤에는 바꾸지 않는다. 호출마다 새 배열이다.</summary>
        internal static GuideGoal[] CreateGoals()
        {
            return new[]
            {
                Opening("harvest", GuideGoalKind.Harvest, 0, ActionKind.Harvest),
                Opening("plant", GuideGoalKind.Plant, PlantCount, ActionKind.Plant),
                Opening("water", GuideGoalKind.Water, 0, ActionKind.Water),
                Opening("ship", GuideGoalKind.Ship, 0, ActionKind.Ship),
                Opening("sleep", GuideGoalKind.Sleep, 0, ActionKind.Sleep),
                Opening("waterAgain", GuideGoalKind.WaterAgain, 0, ActionKind.Water),
                Opening("buySeeds", GuideGoalKind.BuySeeds, 0, ActionKind.Open),
                Once("greet", GuideGoalKind.Greet, ActionKind.Talk),
                Once("seeBoard", GuideGoalKind.SeeBoard, ActionKind.Open),
                Always("deliver", GuideGoalKind.Deliver, ActionKind.Open),
                Always("gatherItem", GuideGoalKind.GatherItem, ActionKind.None),
                Always("gatherCoins", GuideGoalKind.GatherCoins, ActionKind.Ship),
                Once("visitRanch", GuideGoalKind.VisitRanch, ActionKind.Animal),
                Once("tendAnimal", GuideGoalKind.TendAnimal, ActionKind.Animal),
            };
        }

        /// <summary>표가 맞는지 본다. 어긋나면 InvalidOperationException 이다. 에셋을 건드리지 않는다.</summary>
        internal static void Validate()
        {
            Validate(CreateGoals());
        }

        /// <summary>받은 표로 같은 것을 본다. 테스트가 틀린 표를 넣어 본다.</summary>
        internal static void Validate(GuideGoal[] goals)
        {
            var ids = new HashSet<string>();
            var kinds = new HashSet<GuideGoalKind>();
            for (int i = 0; i < goals.Length; i++)
            {
                GuideGoal goal = goals[i];
                if (string.IsNullOrEmpty(goal.Id) || goal.Id == GuideGoal.FarewellId || !ids.Add(goal.Id))
                {
                    throw Invalid("목표의 id 가 비었거나 겹치거나 끝의 인사의 id 다: 줄 " + i + " = " + goal.Id);
                }

                if (!IsRow(goal.Kind) || !kinds.Add(goal.Kind))
                {
                    throw Invalid("목표 표에 쓸 수 없거나 겹치는 목표다: " + goal.Id + " = " + goal.Kind);
                }

                // 의뢰의 진행은 의뢰가 저장한다. 안내도 적으면 두 저장이 어긋날 수 있다.
                if (goal.IsOneTime == IsQuestRow(goal.Kind))
                {
                    throw Invalid("의뢰의 줄만 늘 다시 판정한다: " + goal.Id);
                }

                if (goal.IsOpening && !goal.IsOneTime)
                {
                    throw Invalid("처음 며칠의 줄은 한 번짜리여야 건너뛸 수 있다: " + goal.Id);
                }

                if ((goal.Kind == GuideGoalKind.Plant) != (goal.Count > 0))
                {
                    throw Invalid("채울 수는 심기에만 있다: " + goal.Id + " = " + goal.Count);
                }
            }
        }

        /// <summary>SO_GuideSettings_Main 을 만든다. 다른 에셋을 가리키지 않는다.</summary>
        internal static void BuildDataAssets()
        {
            GuideSettings settings = LoadOrCreateAsset<GuideSettings>(SettingsAssetPath);
            GuideGoal[] goals = CreateGoals();
            var serialized = new SerializedObject(settings);
            SerializedProperty rows = serialized.FindProperty("_goals");

            // 앞부분의 값이 같은 채로 길이만 줄이면 Unity 6.6 이 적용하지 않는다 (실측). 먼저 비우고 한 번 적용한다.
            rows.ClearArray();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            rows.arraySize = goals.Length;
            for (int i = 0; i < goals.Length; i++)
            {
                SerializedProperty row = rows.GetArrayElementAtIndex(i);
                row.FindPropertyRelative("_id").stringValue = goals[i].Id;
                row.FindPropertyRelative("_kind").intValue = (int)goals[i].Kind;
                row.FindPropertyRelative("_count").intValue = goals[i].Count;
                row.FindPropertyRelative("_isOneTime").boolValue = goals[i].IsOneTime;
                row.FindPropertyRelative("_isOpening").boolValue = goals[i].IsOpening;

                // 번호에 빈 곳이 있을 수 있어 순번이 아니라 값으로 쓴다.
                row.FindPropertyRelative("_picture").intValue = (int)goals[i].Picture;
            }

            serialized.FindProperty("_makeRoomPicture").intValue = (int)ActionKind.Ship;
            serialized.FindProperty("_findGoodsPicture").intValue = (int)ActionKind.Forage;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            SetFloat(settings, "_pointerStep", PointerStep);
            SetFloat(settings, "_pointerSwitchCells", PointerSwitchCells);
        }

        private static GuideGoal Opening(string id, GuideGoalKind kind, int count, ActionKind picture)
        {
            return new GuideGoal(id, kind, count, true, true, picture);
        }

        private static GuideGoal Once(string id, GuideGoalKind kind, ActionKind picture)
        {
            return new GuideGoal(id, kind, 0, true, false, picture);
        }

        private static GuideGoal Always(string id, GuideGoalKind kind, ActionKind picture)
        {
            return new GuideGoal(id, kind, 0, false, false, picture);
        }

        private static bool IsRow(GuideGoalKind kind)
        {
            return Enum.IsDefined(typeof(GuideGoalKind), kind) && kind != GuideGoalKind.None && kind != GuideGoalKind.MakeRoom
                && kind != GuideGoalKind.FindGoods && kind != GuideGoalKind.Farewell;
        }

        private static bool IsQuestRow(GuideGoalKind kind)
        {
            return kind == GuideGoalKind.Deliver || kind == GuideGoalKind.GatherItem || kind == GuideGoalKind.GatherCoins;
        }

        private static InvalidOperationException Invalid(string message)
        {
            return new InvalidOperationException("[PlaceholderGuide] " + message);
        }
    }
}
