using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using static CatGames.CatVillage.Editor.EditorAssetUtil;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 안내의 목표 표와 첫 만남의 한 줄의 표와 수치 (M10f S3, S6). 아래의 표가 SO_GuideSettings_Main 의 값의 원본이다. 반복 실행해도 같은 결과다.
    /// 이끄는 범위를 줄이려면 CreateGoals 나 CreateLines 의 줄만 빼고 빌더를 다시 돌린다. 코드와 저장 형식은 그대로다 (저장에 남은 뺀 줄의 id 는 아무 일도 하지 않는다).
    /// </summary>
    internal static class PlaceholderGuide
    {
        internal const string SettingsAssetPath = PlaceholderWorldBuilder.DataFolder + "/SO_GuideSettings_Main.asset";

        // 첫날 심을 칸. 가방의 시작 씨앗보다 적어 첫날 안에 끝난다 (모자라면 심을 수 있는 만큼으로 줄어든다).
        internal const int PlantCount = 4;

        // 새것을 하루에 몰지 않는다: 둘째 날은 밭과 가게와 이웃, 셋째 날은 줍기, 넷째 날은 게시판과 낚시다.
        // 하나라도 낸 뒤에는 상자가 의뢰의 것을 남기므로, 하루 일찍 보이고 내게 하면 씨앗 밑천이 모이기 전에 돈길이 막혀 축사가 이틀쯤 늦는다 (모형).
        // 상자가 들의 것을 남기기 시작하는 날이 이날보다 늦지 않아야 한다 (PlaceholderRanch.ValidateQuest).
        private const int ForageDay = 3;
        internal const int BoardDay = 4;

        // 줍기를 배운 날부터 이틀. 들의 꽃이 처음 가방에 들어오는 때다 (결정 200).
        private const int GiftLastDay = 4;

        // 선물이 온 아침부터 엿새, 7일째까지다 (M10h S8. 처음에는 이틀이었다). 첫날의 목표를 남긴 채 잔 사람과 며칠 뒤에야 집에서 가구를 든 사람에게도 한 번은 보인다.
        // 집에서 가구를 들었을 때만 보이는 줄이라 길어도 다른 목표를 가리지 않는다. 그 안에 놓지 않았으면 조용히 지나간다.
        private const int FurnishDays = 6;

        private const float PointerStep = 0.25f;
        private const float PointerSwitchCells = 1f;

        // 안내의 모양과 시간 (S4, 시작값). 뜻은 GuideSettings 에 있다. 거리와 크기는 캔버스 단위다.
        private const float StampSeconds = 1.1f;
        private const float FarewellSeconds = 6f;
        private const float StampScale = 1.5f;
        private const float CountScale = 1.2f;
        private const float PopSeconds = 0.3f;
        private const int SteadyGoals = 5;

        // 마을 문에서 가게까지 (34칸) 가 걸어서 11초쯤이다. 그보다 짧으면 길 가운데에서 사라져 다음 힌트까지 갈 곳이 없다 (S5, S6 의 자동 주행).
        private const float PointerSeconds = 13f;
        private const float PointerFadeSeconds = 0.2f;
        private const float PointerGap = 10f;
        private const float HopHeight = 12f;
        private const float HopSeconds = 0.32f;
        private const float HopPeriod = 1.3f;
        private const float HintIdleSeconds = 20f;
        private const int HintRefusals = 3;
        private const float HintRefusalSeconds = 6f;
        private const float LongFrameSeconds = 0.5f;
        private const float NudgeSeconds = 4f;

        // 첫 만남의 한 줄 (S6, 시작값).
        private const float LineGapSeconds = 20f;
        private const int LineHoldDays = 2;

        // 한 줄은 3초 (HintSeconds) 떠 있다. 거의 끝까지 떠 있어야 읽은 것이다.
        private const float LineReadSeconds = 2.5f;

        // 게시판 앞에서 할 말은 게시판이 화면에 있는 동안에만 말이 된다 (SE 의 화면 높이가 9칸쯤이다).
        private const float LineReachCells = 6f;

        private const int SpareSeeds = 6;
        private const int RepeatPresses = 3;

        // 좌우, 아래, 위. 가리킴의 틀은 목표 판의 아랫변(176)과 획득 알약의 윗변(272) 밖이고, 대상의 틀은 위 띠의 아랫변(108)과 안내 판의 윗변(96) 밖이다.
        private static readonly Vector3 s_pointerFrame = new Vector3(24f, 280f, 184f);
        private static readonly Vector3 s_targetFrame = new Vector3(40f, 110f, 112f);

        // 실내의 틀 (M10g). 방의 카메라는 멈춰 있어 문 칸이 화면 아랫변에 걸친 채다 (가운데가 아랫변의 0.15 칸 위, 19.5:9 에서는 홈 막대의 여백 밑).
        // 바깥의 틀 (아래 280, 대상 110) 로는 문을 화면 밖으로 쳐서 가리킴이 마루 한가운데에 섰다. 가리킴은 좌우와 같은 여백 (24) 까지 내려오고,
        // 대상은 그림의 윗변이 Safe Area 안이면 화면 안이다. 위쪽은 바깥과 같다.
        private static readonly Vector3 s_roomPointerFrame = new Vector3(24f, 24f, 184f);
        private static readonly Vector3 s_roomTargetFrame = new Vector3(40f, 0f, 112f);

        // 실내의 목표 판 (M10g). 가장 넓은 글 (꼬리까지 한국어 609, 영어 687 단위) 은 오른손 조작의 집에서 작업대·책장·게시판의 윗부분을 덮는다.
        // 읽는 데 드는 몇 초만 펴고 그 뒤에는 그림과 수만 남긴다.
        private const float RoomGoalSeconds = 4f;
        private const float GoalFoldSeconds = 0.2f;
        private const float GoalUnfoldSeconds = 0.5f;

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
                Once("furnish", GuideGoalKind.Furnish, ActionKind.Place, PlaceholderDecor.GiftDay, PlaceholderDecor.GiftDay + FurnishDays - 1),
                Opening("waterAgain", GuideGoalKind.WaterAgain, 0, ActionKind.Water),
                Opening("buySeeds", GuideGoalKind.BuySeeds, 0, ActionKind.Open),
                Once("greet", GuideGoalKind.Greet, ActionKind.Talk),
                Always("pickCrops", GuideGoalKind.PickCrops, ActionKind.Harvest),
                Always("sellGoods", GuideGoalKind.SellGoods, ActionKind.Ship),
                Always("plantSeeds", GuideGoalKind.PlantSeeds, ActionKind.Plant),
                Always("waterCrops", GuideGoalKind.WaterCrops, ActionKind.Water),
                Once(GuideGoal.BoardSeenId, GuideGoalKind.SeeBoard, ActionKind.Open, BoardDay),
                Always("forage", GuideGoalKind.Forage, ActionKind.Forage, ForageDay),
                Always("fish", GuideGoalKind.Fish, ActionKind.Cast, BoardDay),
                Always("deliver", GuideGoalKind.Deliver, ActionKind.Open, BoardDay),
                Always("buyMore", GuideGoalKind.BuyMore, ActionKind.Open),
                Once("gift", GuideGoalKind.Gift, ActionKind.Talk, ForageDay, GiftLastDay),
                Always("rest", GuideGoalKind.Rest, ActionKind.Sleep),
                Once("visitRanch", GuideGoalKind.VisitRanch, ActionKind.Animal),
                Once("tendAnimal", GuideGoalKind.TendAnimal, ActionKind.Animal),
            };
        }

        /// <summary>
        /// 첫 만남의 한 줄의 표. 여럿이 기다리면 위의 것이 먼저다: 지금이 아니면 뜻이 없는 것, 오늘까지인 것, 언제든 되는 것의 차례다.
        /// id 는 저장에 남고 글자 키의 끝이기도 하므로 (notice.line.&lt;id&gt;) 내보낸 뒤에는 바꾸지 않는다. 호출마다 새 배열이다.
        /// </summary>
        internal static GuideLine[] CreateLines()
        {
            return new[]
            {
                new GuideLine("sleep", GuideLineKind.Sleep),
                new GuideLine("fishing", GuideLineKind.Fishing),
                new GuideLine("seasonEnd", GuideLineKind.SeasonEnd),
                new GuideLine("pet", GuideLineKind.Pet),
                // 놓은 자리에서만 맞는 말이다. 놓으면 다음 목표가 문을 가리켜 지도의 줄도 곧바로 선다.
                new GuideLine("rearrange", GuideLineKind.Rearrange),
                new GuideLine("map", GuideLineKind.Map),
                new GuideLine("festival", GuideLineKind.Festival),
                new GuideLine("rain", GuideLineKind.Rain),
                new GuideLine("repeat", GuideLineKind.Repeat),
                new GuideLine("offline", GuideLineKind.Offline),
                new GuideLine("neighbor", GuideLineKind.Neighbor),
                new GuideLine("gift", GuideLineKind.Gift),
                new GuideLine("board", GuideLineKind.Board),
                new GuideLine("forage", GuideLineKind.Forage),
                new GuideLine("ranch", GuideLineKind.Ranch),
                new GuideLine("almanac", GuideLineKind.Almanac),
                new GuideLine("kitchen", GuideLineKind.Kitchen),
                new GuideLine("furniture", GuideLineKind.Furniture),
                new GuideLine("craft", GuideLineKind.Craft),
                new GuideLine("worker", GuideLineKind.Worker),
            };
        }

        /// <summary>두 표가 맞는지 본다. 어긋나면 InvalidOperationException 이다. 에셋을 건드리지 않는다.</summary>
        internal static void Validate()
        {
            Validate(CreateGoals());
            Validate(CreateLines());
        }

        /// <summary>받은 한 줄의 표를 본다. 테스트가 틀린 표를 넣어 본다.</summary>
        internal static void Validate(GuideLine[] lines)
        {
            var ids = new HashSet<string> { GuideGoal.PressedLineId, GuideGoal.WalkedLineId };
            var kinds = new HashSet<GuideLineKind>();
            foreach (GuideLine line in lines)
            {
                if (string.IsNullOrEmpty(line.Id) || !ids.Add(line.Id))
                {
                    throw Invalid("한 줄의 id 가 비었거나 겹치거나 이미 다른 뜻으로 저장에 남는 id 다: " + line.Id);
                }

                if (line.Kind == GuideLineKind.None || !Enum.IsDefined(typeof(GuideLineKind), line.Kind) || !kinds.Add(line.Kind))
                {
                    throw Invalid("한 줄의 표에 쓸 수 없거나 겹치는 때다: " + line.Id + " = " + line.Kind);
                }
            }

            if (lines.Length > GuideLineQueue.MaxRows)
            {
                throw Invalid("한 줄이 너무 많다: " + lines.Length);
            }
        }

        /// <summary>받은 표로 같은 것을 본다. 테스트가 틀린 표를 넣어 본다.</summary>
        internal static void Validate(GuideGoal[] goals)
        {
            var ids = new HashSet<string>();
            var kinds = new HashSet<GuideGoalKind>();
            for (int i = 0; i < goals.Length; i++)
            {
                GuideGoal goal = goals[i];
                if (string.IsNullOrEmpty(goal.Id) || goal.Id == GuideGoal.FarewellId || goal.Id == GuideGoal.QuestKnownId || !ids.Add(goal.Id))
                {
                    throw Invalid("목표의 id 가 비었거나 겹치거나 이미 다른 뜻으로 저장에 남는 id 다: 줄 " + i + " = " + goal.Id);
                }

                // 게시판을 여는 순간 표와 상관없이 이 id 가 적힌다. 다른 줄이 쓰면 하지 않은 일이 끝난 것이 된다.
                if ((goal.Id == GuideGoal.BoardSeenId) != (goal.Kind == GuideGoalKind.SeeBoard))
                {
                    throw Invalid("게시판을 보는 목표만 " + GuideGoal.BoardSeenId + " 를 id 로 쓴다: " + goal.Id + " = " + goal.Kind);
                }

                if (!IsRow(goal.Kind) || !kinds.Add(goal.Kind))
                {
                    throw Invalid("목표 표에 쓸 수 없거나 겹치는 목표다: " + goal.Id + " = " + goal.Kind);
                }

                // 날마다의 일은 의뢰가 끝날 때까지 되풀이되고, 의뢰의 진행은 의뢰가 저장한다. 안내도 적으면 두 저장이 어긋날 수 있다.
                if (goal.IsOneTime == IsDailyRow(goal.Kind))
                {
                    throw Invalid("날마다의 일만 늘 다시 판정한다: " + goal.Id);
                }

                if (goal.IsOpening && !goal.IsOneTime)
                {
                    throw Invalid("처음 며칠의 줄은 한 번짜리여야 건너뛸 수 있다: " + goal.Id);
                }

                if (goal.ToDay > 0 && (!goal.IsOneTime || goal.ToDay < goal.FromDay))
                {
                    throw Invalid("끝나는 날은 한 번짜리 줄에만 있고 시작하는 날보다 이르지 않다: " + goal.Id);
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
                row.FindPropertyRelative("_fromDay").intValue = goals[i].FromDay;
                row.FindPropertyRelative("_toDay").intValue = goals[i].ToDay;
            }

            GuideLine[] lines = CreateLines();
            SerializedProperty lineRows = serialized.FindProperty("_lines");
            lineRows.ClearArray();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            lineRows.arraySize = lines.Length;
            for (int i = 0; i < lines.Length; i++)
            {
                SerializedProperty row = lineRows.GetArrayElementAtIndex(i);
                row.FindPropertyRelative("_id").stringValue = lines[i].Id;
                row.FindPropertyRelative("_kind").intValue = (int)lines[i].Kind;
            }

            serialized.FindProperty("_makeRoomPicture").intValue = (int)ActionKind.Ship;
            serialized.FindProperty("_findGoodsPicture").intValue = (int)ActionKind.Forage;
            serialized.FindProperty("_pointerFrame").vector3Value = s_pointerFrame;
            serialized.FindProperty("_targetFrame").vector3Value = s_targetFrame;
            serialized.FindProperty("_roomPointerFrame").vector3Value = s_roomPointerFrame;
            serialized.FindProperty("_roomTargetFrame").vector3Value = s_roomTargetFrame;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            SetFloat(settings, "_stampSeconds", StampSeconds);
            SetFloat(settings, "_farewellSeconds", FarewellSeconds);
            SetFloat(settings, "_stampScale", StampScale);
            SetFloat(settings, "_countScale", CountScale);
            SetFloat(settings, "_popSeconds", PopSeconds);
            SetInt(settings, "_steadyGoals", SteadyGoals);
            SetFloat(settings, "_roomGoalSeconds", RoomGoalSeconds);
            SetFloat(settings, "_goalFoldSeconds", GoalFoldSeconds);
            SetFloat(settings, "_goalUnfoldSeconds", GoalUnfoldSeconds);
            SetFloat(settings, "_pointerSeconds", PointerSeconds);
            SetFloat(settings, "_pointerFadeSeconds", PointerFadeSeconds);
            SetFloat(settings, "_pointerGap", PointerGap);
            SetFloat(settings, "_hopHeight", HopHeight);
            SetFloat(settings, "_hopSeconds", HopSeconds);
            SetFloat(settings, "_hopPeriod", HopPeriod);
            SetFloat(settings, "_hintIdleSeconds", HintIdleSeconds);
            SetInt(settings, "_hintRefusals", HintRefusals);
            SetFloat(settings, "_hintRefusalSeconds", HintRefusalSeconds);
            SetFloat(settings, "_longFrameSeconds", LongFrameSeconds);
            SetFloat(settings, "_nudgeSeconds", NudgeSeconds);
            SetFloat(settings, "_lineGapSeconds", LineGapSeconds);
            SetInt(settings, "_lineHoldDays", LineHoldDays);
            SetFloat(settings, "_lineReadSeconds", LineReadSeconds);
            SetFloat(settings, "_lineReachCells", LineReachCells);
            SetInt(settings, "_spareSeeds", SpareSeeds);
            SetInt(settings, "_repeatPresses", RepeatPresses);
            SetFloat(settings, "_pointerStep", PointerStep);
            SetFloat(settings, "_pointerSwitchCells", PointerSwitchCells);
        }

        private static GuideGoal Opening(string id, GuideGoalKind kind, int count, ActionKind picture)
        {
            return new GuideGoal(id, kind, count, true, true, picture);
        }

        private static GuideGoal Once(string id, GuideGoalKind kind, ActionKind picture, int fromDay = 0, int toDay = 0)
        {
            return new GuideGoal(id, kind, 0, true, false, picture, fromDay, toDay);
        }

        private static GuideGoal Always(string id, GuideGoalKind kind, ActionKind picture, int fromDay = 0)
        {
            return new GuideGoal(id, kind, 0, false, false, picture, fromDay);
        }

        private static bool IsRow(GuideGoalKind kind)
        {
            return Enum.IsDefined(typeof(GuideGoalKind), kind) && kind != GuideGoalKind.None && kind != GuideGoalKind.MakeRoom
                && kind != GuideGoalKind.FindGoods && kind != GuideGoalKind.Farewell;
        }

        private static bool IsDailyRow(GuideGoalKind kind)
        {
            return kind == GuideGoalKind.Deliver || (kind >= GuideGoalKind.PickCrops && kind <= GuideGoalKind.Rest);
        }

        private static InvalidOperationException Invalid(string message)
        {
            return new InvalidOperationException("[PlaceholderGuide] " + message);
        }
    }
}
