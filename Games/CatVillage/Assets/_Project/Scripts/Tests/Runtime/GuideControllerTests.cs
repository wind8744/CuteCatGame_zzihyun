using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 안내의 주인을 실제 씬에서 본다 (M10f S3). 전부 [정지] 다.
    /// 타이틀의 새 게임에서만 켜지고, 옛 저장에는 섹션이 생기지 않고, 목표는 상태를 따라 바뀌되 조작이 잠긴 동안에는 바뀌지 않고, 저장과 이어하기에서 이어진다.
    /// </summary>
    public sealed class GuideControllerTests : SceneTestBase
    {
        private const string SectionId = "guide";
        private const string TitleCanvasName = "UI_TitleScreen";
        private const string FarmId = PlayModeTestHelpers.FarmRegionId;
        private const string VillageId = PlayModeTestHelpers.VillageRegionId;
        private const string CarrotId = "Carrot";
        private const string CatnipId = "Catnip";
        private const string OpeningIds = "\"harvest\",\"plant\",\"water\",\"ship\",\"sleep\",\"waterAgain\",\"buySeeds\"";
        private const string MetIds = OpeningIds + ",\"greet\",\"seeBoard\"";
        private const int Morning = 600;
        private const int LaterDay = 8;

        // 철이 열흘 안에 끝나 의뢰의 아이템부터 모으는 날 (그 전에는 재화부터다).
        private const int LateDay = 21;
        private const int DaysPerSeason = 28;

        private static readonly Vector2Int s_farmSpot = new Vector2Int(4, 11);
        private static readonly Vector2Int s_villageSpot = new Vector2Int(6, 16);

        private readonly List<GuideGoalChanged> _goals = new List<GuideGoalChanged>();
        private readonly List<GuidePointerChanged> _pointers = new List<GuidePointerChanged>();
        private EventBus _bus;

        private static GuideController Guide => Object.FindAnyObjectByType<GuideController>();

        [TearDown]
        public void StopWatching()
        {
            if (_bus != null)
            {
                _bus.Unsubscribe<GuideGoalChanged>(_goals.Add);
                _bus.Unsubscribe<GuidePointerChanged>(_pointers.Add);
                _bus = null;
            }

            _goals.Clear();
            _pointers.Clear();
        }

        [UnityTest]
        public IEnumerator NewGame_FollowsTheField_SavesAndContinues()
        {
            FreezeTime();
            yield return StartNewGame();
            yield return WaitForGoal(GuideGoalKind.Harvest);
            Assert.IsTrue(Guide.IsOn);
            AssertGoal(GuideGoalKind.Harvest, 0, 4, false);
            AssertPointsAt(new Vector2Int(5, 11));

            Assert.IsTrue(UseCell(new Vector2Int(5, 11)));
            yield return null;
            yield return null;
            AssertGoal(GuideGoalKind.Harvest, 1, 4, false);
            for (int x = 6; x <= 8; x++)
            {
                Assert.IsTrue(UseCell(new Vector2Int(x, 11)));
            }

            yield return null;
            yield return null;
            AssertGoal(GuideGoalKind.Plant, 0, 4, true);

            // 보이던 줄이 아니어도 이룬 일은 적힌다. 상자가 씨앗까지 가져가는 규칙이면 심기를 할 수 없어 잠으로 가고, 씨앗을 두는 규칙이면 심기가 남는다.
            RequestShip();
            Assert.IsTrue(Saver.SaveNow());
            StringAssert.Contains("\"ship\"", Section(), "넣고 바로 저장한 것이 실리지 않았다");
            yield return null;
            yield return null;
            Assert.AreEqual(0, Bag.CountOf(CatnipId), "전제: 수확물을 넣었다");
            GuideGoalKind before = HasSeeds() ? GuideGoalKind.Plant : GuideGoalKind.Sleep;
            Assert.AreEqual(before, Guide.Shown.Goal);

            string saved = Section();
            StopWatching();
            yield return Relaunch(SceneNames.Game);
            yield return WaitForGoal(before);
            Assert.IsTrue(Saver.SaveNow());
            Assert.AreEqual(saved, Section(), "이어하기가 장부를 바꿨다");
        }

        [UnityTest]
        public IEnumerator Sleep_HoldsTheGoalUntilTheMorningIsShown()
        {
            yield return LoadGuide(FarmId, s_farmSpot, 1, "\"harvest\",\"plant\",\"water\",\"ship\"", 0);
            yield return WaitForGoal(GuideGoalKind.Sleep);
            Watch();
            RequestSleep(true);
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 패널이 뜸");
            Assert.AreEqual(0, _goals.Count, "자는 동안 목표가 바뀌었다");
            PlayModeTestHelpers.Click(SummaryPanel, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => _goals.Count > 0, "아침의 목표");
            Assert.IsFalse(Cycle.IsBusy, "흐름이 끝나기 전에 목표가 바뀌었다");
            Assert.IsTrue(_goals[0].IsPreviousReached, "잔 것에 도장이 없다");
            StringAssert.Contains("\"sleep\"", Section(), "아침의 저장에 잔 것이 없다");
        }

        [UnityTest]
        public IEnumerator OldSave_NoSectionAndNoEvents_UntilTurnedOn()
        {
            FreezeTime();
            yield return LoadWild(true, FarmId, s_farmSpot, LaterDay, Morning, null);
            Watch();
            yield return null;
            yield return null;
            Assert.IsFalse(Guide.IsOn);
            Assert.AreEqual(0, _goals.Count + _pointers.Count);
            Assert.IsTrue(Saver.SaveNow());
            Assert.IsNull(Section(), "켜지 않은 안내가 저장에 섹션을 만들었다");

            // 지내던 저장에서 켜면 밭일을 다시 시키지 않는다.
            Guide.SetOn(true);
            yield return PlayModeTestHelpers.WaitUntil(() => _goals.Count > 0, "켠 뒤의 목표");
            Assert.AreEqual(GuideGoalKind.Greet, _goals[0].Goal, "10:00 에는 밖에 나온 이웃이 있다");
            Assert.IsTrue(Saver.SaveNow());
            StringAssert.Contains(OpeningIds, Section());

            // 끄면 그 자리에서 사라진다. 섹션은 꺼진 채로 남는다.
            Guide.SetOn(false);
            Assert.AreEqual(GuideGoalKind.None, _goals[_goals.Count - 1].Goal);
            Assert.IsFalse(_pointers[_pointers.Count - 1].HasTarget);
            Assert.IsTrue(Saver.SaveNow());
            StringAssert.Contains("\"_isOn\":false", Section());
        }

        [UnityTest]
        public IEnumerator UnknownIds_SurviveLoadAndSave()
        {
            string json = GuideJson(true, MetIds + ",\"dance\"", "\"moon\"");
            yield return LoadGuideJson(VillageId, s_villageSpot, LaterDay, json, 0);
            yield return null;
            Assert.IsTrue(Saver.SaveNow());
            Assert.AreEqual(json, Section());
            Assert.IsTrue(Guide.HasSeenLine("moon"));
        }

        [UnityTest]
        public IEnumerator BrokenSection_StaysOffAndIsReplacedByAnEmptyOne()
        {
            LogAssert.Expect(LogType.Exception, new Regex("InvalidDataException"));
            yield return LoadGuideJson(VillageId, s_villageSpot, 1, GuideJson(true, "\"plant\",\"plant\"", string.Empty), 0);
            yield return null;
            Assert.IsFalse(Guide.IsOn);
            Assert.AreEqual(GuideGoalKind.None, Guide.Shown.Goal);
            Assert.IsTrue(Saver.SaveNow());
            StringAssert.StartsWith("{\"_isOn\":false", Section());

            // 다음에 켤 때는 상한 곳이 없다 (오류가 나면 테스트 러너가 실패로 만든다).
            yield return Relaunch(SceneNames.Game);
            Assert.IsFalse(Guide.IsOn);
        }

        [UnityTest]
        public IEnumerator Windows_CountOnlyWhenTheyReallyOpen()
        {
            yield return LoadGuide(VillageId, s_villageSpot, LaterDay, OpeningIds + ",\"greet\"", 0);
            yield return WaitForGoal(GuideGoalKind.SeeBoard);
            yield return OpenShop();

            // 가게 창이 떠 있는 동안의 게시판 요청은 버려진다.
            RequestBoard();
            Assert.IsFalse(Board.IsOpen, "전제: 요청이 버려졌다");
            yield return CloseShop();
            yield return null;
            yield return null;
            Assert.AreEqual(GuideGoalKind.SeeBoard, Guide.Shown.Goal);

            Watch();
            yield return OpenBoard();
            yield return null;
            Assert.AreEqual(0, _goals.Count, "창이 떠 있는 동안 목표가 바뀌었다");
            yield return CloseBoard();
            yield return PlayModeTestHelpers.WaitUntil(() => _goals.Count > 0, "게시판을 본 뒤의 목표");
            Assert.IsTrue(_goals[0].IsPreviousReached);
            Assert.AreEqual(GuideGoalKind.GatherCoins, _goals[0].Goal);
        }

        [UnityTest]
        public IEnumerator Quest_EachSeason_AsksForSomethingThatCanBeDoneNow([Values(0, 1, 2, 3)] int season)
        {
            yield return LoadGuide(FarmId, s_farmSpot, LateDay + season * DaysPerSeason, MetIds, 100);
            string itemId = season == 0 || season == 2 ? CarrotId : season == 1 ? CatnipId : string.Empty;
            GuideGoalKind goal = season == 3 ? GuideGoalKind.GatherCoins : GuideGoalKind.GatherItem;
            yield return WaitForGoal(goal);
            GuidePick shown = Guide.Shown;
            if (season == 3)
            {
                Assert.AreEqual(500, shown.Total);
                yield break;
            }

            // 시작 가방에 두 씨앗이 다 있다. 바로 여기의 밭이다.
            Assert.AreEqual(itemId, QuestItemId(shown.Entry));
            Assert.AreEqual(GuideTarget.FreeSoil, shown.Target);
            Assert.IsTrue(Pointer().HasTarget);
            Assert.IsFalse(Pointer().IsExit);
        }

        [UnityTest]
        public IEnumerator Quest_NoCarrotSeeds_PointsToTheDoorTowardTheShop()
        {
            yield return LoadWild(
                true, FarmId, s_farmSpot, LateDay, Morning,
                PlayModeTestHelpers.InventoryJson(0, PlayModeTestHelpers.SlotJson("CatnipSeeds", 5)),
                "economy", PlayModeTestHelpers.EconomyJson(100), SectionId, GuideJson(true, MetIds, string.Empty));
            yield return WaitForGoal(GuideGoalKind.GatherItem);
            Assert.AreEqual(CarrotId, QuestItemId(Guide.Shown.Entry));
            Assert.AreEqual(GuideTarget.SeedShop, Guide.Shown.Target);
            Assert.IsTrue(Pointer().IsExit);
        }

        [UnityTest]
        public IEnumerator Quest_SpringIsLong_SavesUpFirst_AndKeepsOneField()
        {
            // 마을에도 흙이 있지만, 이미 가꾸는 농장의 밭으로 보낸다.
            yield return LoadGuide(VillageId, s_villageSpot, LaterDay, MetIds, 100);
            yield return WaitForGoal(GuideGoalKind.GatherCoins);
            Assert.AreEqual(GuideTarget.FreeSoil, Guide.Shown.Target);
            Assert.IsTrue(Pointer().IsExit);
        }

        [UnityTest]
        public IEnumerator Step_ChangesWithTheThingToDo()
        {
            yield return LoadWild(
                true, FarmId, s_farmSpot, LaterDay, Morning,
                PlayModeTestHelpers.InventoryJson(0, PlayModeTestHelpers.SlotJson("CatnipSeeds", 2)),
                "economy", PlayModeTestHelpers.EconomyJson(0), SectionId, GuideJson(true, MetIds, string.Empty));
            yield return WaitForGoal(GuideGoalKind.GatherCoins);
            int step = Pointer().Step;
            for (int i = 0; i < 2; i++)
            {
                Assert.AreEqual(GuideTarget.FreeSoil, Guide.Shown.Target);
                Assert.AreEqual(step, Pointer().Step, "같은 일이 이어지는데 새 할 일로 쳤다");
                Assert.IsTrue(UseCell(new Vector2Int(5 + i, 11)));
                Assert.IsTrue(UseCell(new Vector2Int(5 + i, 11)));
                yield return null;
                yield return null;
            }

            Assert.AreEqual(GuideGoalKind.GatherCoins, Guide.Shown.Goal);
            Assert.AreEqual(GuideTarget.DryCrop, Guide.Shown.Target);
            Assert.Greater(Pointer().Step, step);
        }

        [UnityTest]
        public IEnumerator Region_Changes_OnlyThePointerMoves()
        {
            yield return LoadGuide(FarmId, s_farmSpot, LaterDay, OpeningIds + ",\"greet\"", 0);
            yield return WaitForGoal(GuideGoalKind.SeeBoard);
            GuidePointerChanged pointer = Pointer();
            Assert.IsTrue(pointer.HasTarget);
            Assert.IsTrue(pointer.IsExit, "농장에서 마을의 게시판은 문을 가리킨다");

            yield return LoadGuide(VillageId, s_villageSpot, LaterDay, OpeningIds + ",\"greet\"", 0);
            yield return WaitForGoal(GuideGoalKind.SeeBoard);
            pointer = Pointer();
            Assert.IsTrue(pointer.HasTarget);
            Assert.IsFalse(pointer.IsExit);
            Assert.AreEqual(new Vector2Int(6, 17), World.CurrentRegion.WorldToCell(pointer.Position));
        }

        [UnityTest]
        public IEnumerator Ranch_VisitedThenTended_EndsWithOneFarewell()
        {
            var sections = new[]
            {
                "quest", PlayModeTestHelpers.CompletedQuestJson(1),
                SectionId, GuideJson(true, MetIds, string.Empty),
            };
            yield return LoadWild(true, FarmId, s_farmSpot, LaterDay, Morning, null, sections);
            yield return WaitForGoal(GuideGoalKind.VisitRanch);
            Assert.IsTrue(Pointer().IsExit);

            yield return LoadWild(true, PlayModeTestHelpers.RanchRegionId, RanchData.GetAnimalCell(0) + Vector2Int.down, LaterDay, Morning, null, sections);
            yield return WaitForGoal(GuideGoalKind.TendAnimal);
            Assert.IsTrue(Pointer().HasTarget);
            Assert.IsFalse(Pointer().IsExit);

            // 돌본 저장: 끝의 인사가 한 번 나오고, 판이 스스로 내릴 때까지 "없음" 으로 덮이지 않는다. 다시 켜면 나오지 않는다.
            yield return LoadWild(
                true, FarmId, s_farmSpot, LaterDay, Morning, null,
                "quest", PlayModeTestHelpers.CompletedQuestJson(1),
                "ranch", PlayModeTestHelpers.RanchJson(PlayModeTestHelpers.RanchAnimalJson(LaterDay - 1, 0, 0)),
                SectionId, GuideJson(true, MetIds, string.Empty));
            yield return WaitForGoal(GuideGoalKind.Farewell);
            Watch();
            Assert.IsTrue(Saver.SaveNow());
            StringAssert.Contains("\"farewell\"", Section());
            PrivateAction(Guide, "Settle")();
            PrivateAction(Guide, "Show")();
            Assert.AreEqual(0, _goals.Count, "끝의 인사가 바로 지워졌다");
            StopWatching();

            yield return Relaunch(SceneNames.Game);
            yield return null;
            yield return null;
            Assert.IsTrue(Guide.IsOn);
            Assert.AreEqual(GuideGoalKind.None, Guide.Shown.Goal, "끝의 인사가 다시 나왔다");
        }

        [UnityTest]
        public IEnumerator Frame_DoesNotAllocate()
        {
            yield return LoadGuide(VillageId, s_villageSpot, LaterDay, OpeningIds, 0);
            yield return null;
            yield return null;
            GuideController guide = Guide;
            Action settle = PrivateAction(guide, "Settle");
            Action show = PrivateAction(guide, "Show");
            Action update = PrivateAction(guide, "Update");
            TestDelegate frame = () =>
            {
                settle();
                show();
                update();
            };
            frame();
            Assert.That(frame, Is.Not.AllocatingGCMemory());
        }

        // ---- 도우미 ----

        private void Watch()
        {
            _bus = Services.Get<EventBus>();
            _bus.Subscribe<GuideGoalChanged>(_goals.Add);
            _bus.Subscribe<GuidePointerChanged>(_pointers.Add);
        }

        private IEnumerator StartNewGame()
        {
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            Watch();
            PlayModeTestHelpers.Click(GameObject.Find(TitleCanvasName).transform, "NewGameButton");
            yield return PlayModeTestHelpers.PickFurAndWaitForGame();
            yield return BindGame();
        }

        private IEnumerator LoadGuide(string regionId, Vector2Int cell, int day, string goalIds, int coins)
        {
            yield return LoadGuideJson(regionId, cell, day, GuideJson(true, goalIds, string.Empty), coins);
        }

        private IEnumerator LoadGuideJson(string regionId, Vector2Int cell, int day, string guideJson, int coins)
        {
            yield return LoadWild(
                true, regionId, cell, day, Morning, null, "economy", PlayModeTestHelpers.EconomyJson(coins), SectionId, guideJson);
        }

        private bool HasSeeds()
        {
            return Bag.CountOf("CatnipSeeds") + Bag.CountOf("CarrotSeeds") > 0;
        }

        private static IEnumerator WaitForGoal(GuideGoalKind goal)
        {
            yield return PlayModeTestHelpers.WaitUntil(() => Guide.Shown.Goal == goal, "목표: " + goal);
        }

        private void AssertGoal(GuideGoalKind goal, int count, int total, bool isPreviousReached)
        {
            GuideGoalChanged last = _goals[_goals.Count - 1];
            Assert.AreEqual(goal, last.Goal);
            Assert.AreEqual(count, last.Count);
            Assert.AreEqual(total, last.Total);
            Assert.AreEqual(isPreviousReached, last.IsPreviousReached, "도장");
            Assert.AreNotEqual(ActionKind.None, last.Picture);
        }

        private void AssertPointsAt(Vector2Int cell)
        {
            GuidePointerChanged last = _pointers[_pointers.Count - 1];
            Assert.IsTrue(last.HasTarget);
            Assert.IsFalse(last.IsExit);
            Assert.AreEqual(cell, World.CurrentRegion.WorldToCell(last.Position));
        }

        private static GuidePointerChanged Pointer()
        {
            return (GuidePointerChanged)Field("_pointer").GetValue(Guide);
        }

        private static string QuestItemId(int entry)
        {
            return ((QuestDefinition)Field("_quest").GetValue(Guide)).GetItem(entry).Id;
        }

        private static FieldInfo Field(string name)
        {
            FieldInfo field = typeof(GuideController).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "GuideController 에 없다: " + name);
            return field;
        }

        private static Action PrivateAction(object target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, target.GetType().Name + "." + methodName + " 이 없다");
            return (Action)Delegate.CreateDelegate(typeof(Action), target, method);
        }

        private string Section()
        {
            return PlayModeTestHelpers.ReadSection(SaveDirectory, SectionId);
        }

        private static string GuideJson(bool isOn, string goalIds, string lineIds)
        {
            return "{\"_isOn\":" + (isOn ? "true" : "false") + ",\"_goalIds\":[" + goalIds + "],\"_lineIds\":[" + lineIds + "]}";
        }
    }
}
