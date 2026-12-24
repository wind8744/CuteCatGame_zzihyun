using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Settings;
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
        private const string CatnipId = "Catnip";
        private const string CloverId = "Clover";
        private const string MinnowId = "Minnow";
        private const string OpeningIds = "\"harvest\",\"plant\",\"water\",\"ship\",\"sleep\",\"waterAgain\",\"buySeeds\"";
        private const string MetIds = OpeningIds + ",\"greet\",\"seeBoard\"";
        private const float HelpStep = 0.05f;
        private const string MapPicturePrefix = "SPR_Map_";
        private const int Morning = 600;
        private const int LaterDay = 8;

        // 마을에 클로버가 난 날.
        private const int CloverDay = 4;

        // 이웃에게 선물하기가 뜨는 첫 날.
        private const int GiftDay = 3;

        // 캣닙이 다 자라는 날수.
        private const int CatnipDays = 2;
        private const int CarrotDays = 3;
        private const int SettleFrames = 600;

        // 의뢰의 줄 번호.
        private const int MinnowEntry = 2;
        private const int CloverEntry = 3;

        // 철마다 한 번씩 볼 날 (철의 스물한째 날).
        private const int LateDay = 21;
        private const int DaysPerSeason = 28;

        private static readonly Vector2Int s_farmSpot = new Vector2Int(4, 11);
        private static readonly Vector2Int s_villageSpot = new Vector2Int(6, 16);

        // 상자의 아래 칸. 위를 보면 상자다.
        private static readonly Vector2Int s_boxFront = new Vector2Int(24, 3);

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
            yield return LoadNoSeeds(VillageId, s_villageSpot, LaterDay, OpeningIds + ",\"greet\"", 0);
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
            Assert.AreNotEqual(GuideGoalKind.SeeBoard, _goals[0].Goal);
            Assert.AreEqual(5, _goals[0].QuestTotal, "게시판을 봤는데 판의 꼬리가 없다");
        }

        [UnityTest]
        public IEnumerator Daily_EachSeason_AsksForSomethingThatCanBeDoneNow([Values(0, 1, 2, 3)] int season)
        {
            // 농장에 난 것은 이미 주웠다. 재화가 모자라면 사러 가기 전에 줍는다.
            yield return LoadGameFrozen();
            int day = LateDay + season * DaysPerSeason;
            yield return LoadWild(
                true, FarmId, s_farmSpot, day, Morning, null, "economy", PlayModeTestHelpers.EconomyJson(100),
                SectionId, GuideJson(true, MetIds, string.Empty), "forage", NothingGrows(day));
            yield return WaitForGoal(season == 3 ? GuideGoalKind.BuyMore : GuideGoalKind.PlantSeeds);
            Assert.IsTrue(Pointer().HasTarget);
            if (season == 3)
            {
                // 의뢰의 작물은 철이 아니다. 겨울에 자라는 씨앗으로 재화를 불린다.
                Assert.AreEqual(GuidePick.NoIndex, Guide.Shown.Entry);
                yield break;
            }

            // 시작 가방에 두 씨앗이 다 있다. 여름과 가을에는 그 철에 자랄 하나만 센다.
            Assert.AreEqual(season == 0 ? 12 : 6, Guide.Shown.Total);
            Assert.AreEqual(GuideTarget.FreeSoil, Guide.Shown.Target);
            Assert.IsFalse(Pointer().IsExit);
        }

        [UnityTest]
        public IEnumerator Buy_SaysWhichSeedAndHowMany_AndPointsToTheDoor()
        {
            // 의뢰의 씨앗 값 (캣닙 열과 당근 열, 300) 이 있으면 의뢰의 작물부터, 모자라면 가장 싼 씨앗이다. 들의 것은 다 냈다.
            yield return LoadGameFrozen();
            foreach (int coins in new[] { 300, 100 })
            {
                yield return LoadNoSeeds(
                    FarmId, s_farmSpot, LaterDay, MetIds, coins, "quest", PlayModeTestHelpers.QuestJson(0, 0, 5, 5, 0, 0), "forage", NothingGrows(LaterDay));
                yield return WaitForGoal(GuideGoalKind.BuyMore);
                Watch();
                PrivateAction(Guide, "Settle")();
                Field("_shown").SetValue(Guide, GuidePick.None);
                PrivateAction(Guide, "Show")();
                GuideGoalChanged goal = _goals[_goals.Count - 1];
                Assert.AreEqual(coins == 300 ? "CarrotSeeds" : "CatnipSeeds", goal.ItemId);
                Assert.AreEqual(0, goal.Count);
                Assert.AreEqual(10, goal.Total);
                Assert.AreEqual(2, goal.QuestDone);
                Assert.AreEqual(5, goal.QuestTotal);
                Assert.IsTrue(Pointer().IsExit);
                StopWatching();
            }
        }

        [UnityTest]
        public IEnumerator Plant_FromTheVillage_PointsHome_UnlessTheHomeFieldIsFull()
        {
            // 마을에도 흙이 있지만 집의 밭으로 보낸다. 난 것은 다 주웠고 재화가 없어 마을에서 볼 일이 없다.
            yield return LoadGameFrozen();
            yield return LoadWild(
                true, VillageId, s_villageSpot, LaterDay, Morning, null, "economy", PlayModeTestHelpers.EconomyJson(0), "forage", NothingGrows(LaterDay),
                "quest", PlayModeTestHelpers.QuestJson(0, 0, 5, 5, 0, 0), SectionId, GuideJson(true, MetIds, string.Empty));
            yield return WaitForGoal(GuideGoalKind.PlantSeeds);
            Assert.IsTrue(Pointer().IsExit);

            // 집의 밭이 다 찼다. 씨앗을 들고 마을에 와 있으면 여기에 심는다.
            WorldDefinition world = PlayModeTestHelpers.FindLoadedAsset<WorldDefinition>();
            var plots = new List<string>();
            for (int i = 0; i < world.RegionCount; i++)
            {
                RegionDefinition region = world.GetRegion(i);
                for (int cell = 0; region.Id == FarmId && cell < region.GetSoilCellCount(0); cell++)
                {
                    plots.Add(PlayModeTestHelpers.PlotJson(FarmId, region.GetSoilCell(cell).x, region.GetSoilCell(cell).y, CatnipId, 0, 1));
                }
            }

            yield return LoadWild(
                true, VillageId, s_villageSpot, LaterDay, Morning, PlayModeTestHelpers.InventoryJson(0, PlayModeTestHelpers.SlotJson("CatnipSeeds", 2)),
                "farm", PlayModeTestHelpers.FarmJson(0, plots.ToArray()), "economy", PlayModeTestHelpers.EconomyJson(0), "forage", NothingGrows(LaterDay),
                "quest", PlayModeTestHelpers.QuestJson(0, 0, 5, 5, 0, 0), SectionId, GuideJson(true, MetIds, string.Empty));
            yield return WaitForGoal(GuideGoalKind.PlantSeeds);
            Assert.AreEqual(2, Guide.Shown.Total);
            Assert.IsFalse(Pointer().IsExit);

            // 두 알 때문에 농장에서 마을까지 보내지는 않는다.
            yield return LoadWild(
                true, FarmId, s_farmSpot, LaterDay, Morning, PlayModeTestHelpers.InventoryJson(0, PlayModeTestHelpers.SlotJson("CatnipSeeds", 2)),
                "farm", PlayModeTestHelpers.FarmJson(0, plots.ToArray()), "economy", PlayModeTestHelpers.EconomyJson(0),
                "quest", PlayModeTestHelpers.QuestJson(0, 0, 5, 5, 0, 0), SectionId, GuideJson(true, MetIds, string.Empty));
            yield return PlayModeTestHelpers.WaitUntil(() => Guide.Shown.Goal != GuideGoalKind.None, "목표");
            Assert.AreNotEqual(GuideGoalKind.PlantSeeds, Guide.Shown.Goal);
        }

        [UnityTest]
        public IEnumerator Daily_GoalAndCountFollowTheHands()
        {
            yield return LoadWild(
                true, FarmId, s_farmSpot, LaterDay, Morning,
                PlayModeTestHelpers.InventoryJson(0, PlayModeTestHelpers.SlotJson("CatnipSeeds", 2)),
                "economy", PlayModeTestHelpers.EconomyJson(0), SectionId, GuideJson(true, MetIds, string.Empty));
            yield return WaitForGoal(GuideGoalKind.PlantSeeds);
            int step = Pointer().Step;
            for (int i = 0; i < 2; i++)
            {
                Assert.AreEqual(GuideTarget.FreeSoil, Guide.Shown.Target);
                Assert.AreEqual(i + "/2", Guide.Shown.Count + "/" + Guide.Shown.Total);
                Assert.AreEqual(step, Pointer().Step, "같은 일이 이어지는데 새 할 일로 쳤다");
                Assert.IsTrue(UseCell(new Vector2Int(5 + i, 11)));
                Assert.IsTrue(UseCell(new Vector2Int(5 + i, 11)));
                yield return null;
                yield return null;
            }

            Assert.AreEqual(GuideGoalKind.WaterCrops, Guide.Shown.Goal);
            Assert.AreEqual("0/2", Guide.Shown.Count + "/" + Guide.Shown.Total);
            Assert.AreEqual(GuideTarget.DryCrop, Guide.Shown.Target);
            Assert.Greater(Pointer().Step, step);
        }

        [UnityTest]
        public IEnumerator Region_Changes_OnlyThePointerMoves()
        {
            yield return LoadNoSeeds(FarmId, s_farmSpot, LaterDay, OpeningIds + ",\"greet\"", 0);
            yield return WaitForGoal(GuideGoalKind.SeeBoard);
            GuidePointerChanged pointer = Pointer();
            Assert.IsTrue(pointer.HasTarget);
            Assert.IsTrue(pointer.IsExit, "농장에서 마을의 게시판은 문을 가리킨다");

            yield return LoadNoSeeds(VillageId, s_villageSpot, LaterDay, OpeningIds + ",\"greet\"", 0);
            yield return WaitForGoal(GuideGoalKind.SeeBoard);
            pointer = Pointer();
            Assert.IsTrue(pointer.HasTarget);
            Assert.IsFalse(pointer.IsExit);
            Assert.AreEqual(new Vector2Int(6, 17), World.CurrentRegion.WorldToCell(pointer.Position));
        }

        [UnityTest]
        public IEnumerator Gift_InTheVillageWithSomethingToSpare_IsAskedOnceAndStamped()
        {
            // 셋째 날의 마을. 호박은 의뢰가 받지 않는다. 씨앗도 재화도 없고 상자는 찼다.
            string bag = PlayModeTestHelpers.InventoryJson(0, PlayModeTestHelpers.SlotJson("Pumpkin", 2));
            yield return LoadWild(
                true, VillageId, s_villageSpot, GiftDay, Morning, bag,
                "economy", PlayModeTestHelpers.EconomyJson(0, PlayModeTestHelpers.SlotJson("Pumpkin", 100)),
                SectionId, GuideJson(true, OpeningIds + ",\"greet\"", "\"neighbor\""));
            yield return WaitForGoal(GuideGoalKind.Gift);
            Assert.AreEqual(GuideTarget.Neighbor, Guide.Shown.Target);
            Assert.IsFalse(Pointer().IsExit);
            Watch();
            string residentId = null;
            for (int i = 0; i < Residents.ResidentCount && residentId == null; i++)
            {
                string id = Residents.GetResident(i).Definition.Id;
                residentId = IsResidentVisible(id) ? id : null;
            }

            RequestTalk(residentId);
            yield return PlayModeTestHelpers.WaitUntil(() => DialoguePanel.IsSecondaryShown, "주기 버튼");
            yield return GiveInDialogue();
            yield return CloseDialogue();
            Assert.AreEqual(1, Bag.CountOf("Pumpkin"), "전제: 하나를 주었다");
            yield return PlayModeTestHelpers.WaitUntil(() => _goals.Count > 0, "선물한 뒤의 목표");
            Assert.IsTrue(_goals[0].IsPreviousReached, "선물했는데 도장이 없다");
            Assert.AreNotEqual(GuideGoalKind.Gift, Guide.Shown.Goal);
            Assert.IsTrue(Saver.SaveNow());
            StringAssert.Contains("\"gift\"", Section());
            Assert.IsTrue(Guide.HasSeenLine("gift"), "이미 한 일을 한 줄로 또 말한다");
        }

        [UnityTest]
        public IEnumerator Gift_AfterItsDays_PassesWithoutAMark()
        {
            string bag = PlayModeTestHelpers.InventoryJson(0, PlayModeTestHelpers.SlotJson("Pumpkin", 2));
            yield return LoadWild(
                true, VillageId, s_villageSpot, GiftDay + 2, Morning, bag, "economy", PlayModeTestHelpers.EconomyJson(0),
                SectionId, GuideJson(true, MetIds, string.Empty));
            yield return PlayModeTestHelpers.WaitUntil(() => Guide.Shown.Goal != GuideGoalKind.None, "목표");
            Assert.AreNotEqual(GuideGoalKind.Gift, Guide.Shown.Goal);
            Assert.IsTrue(Saver.SaveNow());
            StringAssert.DoesNotContain("\"gift\"", Section());
        }

        [UnityTest]
        public IEnumerator Quest_KnownFromTheLedger_WhateverTheSwitchSays()
        {
            // 새 게임은 모른다. 안내가 생기기 전의 저장은 안다: 게시판을 열어 봤는지 적어 두지 않았다.
            FreezeTime();
            yield return StartNewGame();
            yield return WaitForGoal(GuideGoalKind.Harvest);
            Assert.IsFalse(Quests.IsKnown);
            Guide.SetOn(false);
            Assert.IsFalse(Quests.IsKnown, "안내를 껐더니 의뢰를 아는 사람이 됐다");
            Assert.AreEqual(0, Quests.CountWanted(CatnipId));

            yield return LoadWild(true, FarmId, s_farmSpot, 1, Morning, null);
            Assert.IsTrue(Quests.IsKnown);
            Assert.AreEqual(PlayModeTestHelpers.QuestCatnip, Quests.CountWanted(CatnipId));

            // 그런 저장에서 안내를 켜고 이어해도 안다.
            Guide.SetOn(true);
            Assert.IsTrue(Quests.IsKnown, "안내를 켰더니 의뢰를 잊었다");
            Assert.IsTrue(Saver.SaveNow());
            yield return Relaunch(SceneNames.Game);
            Assert.IsTrue(Guide.IsOn, "전제: 켠 채로 이어 한다");
            Assert.IsTrue(Quests.IsKnown, "껐다 켰더니 의뢰를 잊었다");
            StringAssert.Contains("\"" + GuideGoal.QuestKnownId + "\"", Section());
        }

        [UnityTest]
        public IEnumerator Board_Opened_IsRememberedAtOnce_WhateverTheTableAsks([Values(true, false)] bool isGuideOn)
        {
            // 판정이 표의 줄을 읽기 전에 이미 적혀 있다: 표에서 게시판의 목표를 빼도 상자의 규칙은 남는다.
            yield return LoadWild(true, VillageId, s_villageSpot, 1, Morning, null, SectionId, GuideJson(isGuideOn, "\"harvest\"", string.Empty));
            Assert.IsFalse(Guide.RemembersQuest, "전제");
            RequestBoard();
            Assert.IsTrue(Board.IsOpen, "전제");
            Assert.IsTrue(Guide.RemembersQuest, "게시판을 열었는데 적지 않았다");
            yield return null;
            yield return CloseBoard();
            Assert.IsTrue(Saver.SaveNow());
            StringAssert.Contains("\"" + GuideGoal.BoardSeenId + "\"", Section());
            yield return Relaunch(SceneNames.Game);
            Assert.IsTrue(Quests.IsKnown, "껐다 켰더니 의뢰를 잊었다");
            for (int i = 0; i < Quests.EntryCount; i++)
            {
                Assert.IsFalse(Quests.IsKeeping(i), "게시판을 일찍 본 것만으로 상자가 남긴다: 줄 " + i);
            }
        }

        [UnityTest]
        public IEnumerator Gather_LeftHalfway_TheFarmBoxKeepsIt([Values(true, false)] bool isBoardSeenEarly)
        {
            // 넷째 날에 피라미를 낚아 온 사람이 안내대로 클로버를 하나 줍고, 내기 전에 농장의 상자 앞에 선다. 게시판을 스스로 먼저 본 사람도 같다.
            // 다른 자리의 것은 이미 주웠다. 남은 것이 있으면 농장에서도 모으기가 먼저다.
            yield return LoadGameFrozen();
            int spot = FindClover(VillageId, CloverDay, out int day);
            Assert.AreEqual(CloverDay, day, "전제: 안내가 게시판을 보이는 날에 마을에 클로버가 난다");
            yield return LoadWild(
                false, VillageId, s_villageSpot, day, Morning,
                PlayModeTestHelpers.InventoryJson(
                    Inventory.NoSelection, PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, 1),
                    PlayModeTestHelpers.SlotJson(MinnowId, PlayModeTestHelpers.QuestMinnow)),
                "economy", PlayModeTestHelpers.EconomyJson(0), "forage", OnlyGrowsAt(spot, day), SectionId,
                GuideJson(true, isBoardSeenEarly ? MetIds : OpeningIds + ",\"greet\"", "\"walk\",\"press\",\"map\",\"board\",\"forage\""));
            if (!isBoardSeenEarly)
            {
                yield return WaitForGoal(GuideGoalKind.SeeBoard);
                yield return OpenBoard();
                yield return CloseBoard();
            }

            yield return WaitForGoal(GuideGoalKind.Forage);
            yield return PlayModeTestHelpers.WaitUntil(() => Pointer().HasTarget, "클로버를 가리킴");
            Assert.IsTrue(UseCell(World.CurrentRegion.WorldToCell(Pointer().Position)), "가리킨 것을 줍지 못했다");
            Assert.AreEqual(1, Bag.CountOf(CloverId), "전제: 하나를 주웠다");

            yield return OpenMapAndPick(FarmId);
            yield return PlayModeTestHelpers.WaitUntil(() => World.CurrentRegion.Id == FarmId && !World.IsTransitioning, "농장으로 돌아옴");
            yield return WaitForGoal(GuideGoalKind.Deliver);
            yield return PressBox();
            Assert.AreEqual(0, Economy.ShippedCount, "모으라 한 것이 한 번에 팔렸다");
            Assert.AreEqual(1, Bag.CountOf(CloverId));
            Assert.AreEqual(PlayModeTestHelpers.QuestMinnow, Bag.CountOf(MinnowId));

            // 껐다 켜도 같다. 저장에는 게시판을 본 것과 날이 있을 뿐이다.
            Assert.IsTrue(Saver.SaveNow());
            yield return Relaunch(SceneNames.Game);
            yield return null;
            yield return null;
            Assert.AreEqual(GuideGoalKind.Deliver, Guide.Shown.Goal, "껐다 켰더니 다른 것을 시킨다");
            yield return PressBox();
            Assert.AreEqual(0, Economy.ShippedCount, "껐다 켰더니 팔렸다");

            // 그날 거둔 작물은 아직 첫 수입이다. 그것만 간다.
            Assert.IsTrue(PlayModeTestHelpers.FindLoadedAsset<ItemCatalog>().TryGetItem(CatnipId, out ItemDefinition catnip));
            Assert.IsTrue(Bag.TryAdd(catnip, 2), "전제");
            yield return WaitForGoal(GuideGoalKind.SellGoods);
            yield return PressBox();
            Assert.AreEqual(2, Economy.CountShipped(CatnipId));
            Assert.AreEqual(2, Economy.ShippedCount, "작물과 함께 팔렸다");
            yield return PlayModeTestHelpers.WaitUntil(() => Guide.Shown.Goal != GuideGoalKind.SellGoods, "넣은 뒤의 목표");
        }

        [UnityTest]
        public IEnumerator Gather_BackFromTheVillage_LeavesQuestFindsForTomorrow()
        {
            // 농장에 클로버 하나만 남은 날이다. 마을에 가기 전에는 가는 길의 것이고, 다녀온 저녁에는 의뢰의 것으로도 팔 것으로도 세지 않는다: 그 하나를 내러 다시 가게 된다.
            yield return LoadGameFrozen();
            int spot = FindClover(FarmId, LaterDay, out int day);
            yield return LoadWild(
                false, FarmId, s_farmSpot, day, Morning,
                PlayModeTestHelpers.InventoryJson(Inventory.NoSelection, PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, 1)),
                "economy", PlayModeTestHelpers.EconomyJson(0), "forage", OnlyGrowsAt(spot, day), SectionId, GuideJson(true, MetIds, "\"walk\",\"press\",\"map\""));
            yield return WaitForGoal(GuideGoalKind.Forage);
            var facts = (GuideFacts)Field("_facts").GetValue(Guide);
            Assert.IsTrue(facts.GetEntry(CloverEntry).IsKept, "전제: 상자가 의뢰의 것을 남긴다");
            Assert.AreEqual(1, facts.ForageHere);
            Assert.IsTrue(facts.GetEntry(MinnowEntry).IsFoundNow, "전제: 낚을 수 있다");

            yield return OpenMapAndPick(VillageId);
            yield return PlayModeTestHelpers.WaitUntil(() => World.CurrentRegion.Id == VillageId && !World.IsTransitioning, "마을로 넘어감");
            yield return OpenMapAndPick(FarmId);
            yield return PlayModeTestHelpers.WaitUntil(() => World.CurrentRegion.Id == FarmId && !World.IsTransitioning, "농장으로 돌아옴");
            yield return PlayModeTestHelpers.WaitUntil(() => Guide.Shown.Goal != GuideGoalKind.Forage, "다음 목표");
            PrivateAction(Guide, "Settle")();
            Assert.IsNotNull(Forage.GetItemAtSpot(spot), "전제: 클로버가 그대로 있다");
            Assert.AreEqual(0, facts.ForageSpots, "상자가 받지 않을 클로버를 팔 것으로 센다");
            Assert.IsFalse(facts.GetEntry(CloverEntry).IsFoundNow);
            Assert.IsFalse(facts.GetEntry(MinnowEntry).IsFoundNow, "다녀왔는데 의뢰의 물고기를 낚으라고 한다");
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
            StringAssert.DoesNotContain("\"farewell\"", Section(), "보기도 전에 본 것으로 적었다");
            PrivateAction(Guide, "Settle")();
            PrivateAction(Guide, "Show")();
            Assert.AreEqual(0, _goals.Count, "끝의 인사가 바로 지워졌다");
            StopWatching();

            // 읽기 전에 껐다. 다음에 다시 나온다. 창이 떠 있는 동안에는 흘러가지 않는다.
            yield return Relaunch(SceneNames.Game);
            yield return WaitForGoal(GuideGoalKind.Farewell);
            GuideGoalPlate plate = Object.FindAnyObjectByType<GuideGoalPlate>();
            yield return PlayModeTestHelpers.WaitUntil(() => plate.Goal == GuideGoalKind.Farewell, "끝의 인사");
            EventBus bus = Services.Get<EventBus>();
            bus.Publish(new ControlsLockChanged(true));
            plate.Advance(600f);
            Assert.IsTrue(plate.IsVisible, "창에 가린 사이에 흘러갔다");
            bus.Publish(new ControlsLockChanged(false));
            plate.Advance(600f);
            Assert.IsFalse(plate.IsVisible);
            yield return null;
            yield return null;
            Assert.IsTrue(Saver.SaveNow());
            StringAssert.Contains("\"farewell\"", Section(), "다 보았는데 적지 않았다");

            yield return Relaunch(SceneNames.Game);
            yield return null;
            yield return null;
            Assert.IsTrue(Guide.IsOn);
            Assert.AreEqual(GuideGoalKind.None, Guide.Shown.Goal, "끝의 인사가 다시 나왔다");
        }

        [UnityTest]
        public IEnumerator Harvest_SoilInFront_DoesNotAskForSeedsUntilAllIsPicked()
        {
            FreezeTime();
            yield return StartNewGame();
            yield return WaitForGoal(GuideGoalKind.Harvest);
            Assert.IsTrue(UseCell(new Vector2Int(5, 11)));
            StandFacing(s_farmSpot, Vector2Int.right);
            yield return null;
            yield return null;
            Assert.AreEqual(GuideGoalKind.Harvest, Guide.Shown.Goal, "전제: 아직 거두는 중이다");
            Assert.IsFalse(Player.Offer.HasAction, "목표는 거두기인데 버튼은 " + Player.Offer.Kind);

            // 남은 작물이 없던 다른 흙을 스스로 갈았다. 거기서는 씨앗을 권한다.
            Assert.IsTrue(UseCell(new Vector2Int(10, 11)));
            StandFacing(new Vector2Int(11, 11), Vector2Int.left);
            yield return null;
            yield return null;
            Assert.AreEqual(GuideGoalKind.Harvest, Guide.Shown.Goal, "전제: 아직 거두는 중이다");
            Assert.AreEqual(ActionKind.PickSeed, Player.Offer.Kind, "거두는 동안 밭 전체에서 씨앗 고르기가 사라졌다");
            StandFacing(s_farmSpot, Vector2Int.right);
            yield return null;

            // 씨앗을 스스로 든 사람은 심는다.
            SelectItem("CatnipSeeds");
            yield return null;
            Assert.AreEqual(ActionKind.Plant, Player.Offer.Kind);
            Bag.ToggleSelection(Bag.SelectedIndex);

            for (int x = 6; x <= 8; x++)
            {
                Assert.IsTrue(UseCell(new Vector2Int(x, 11)));
            }

            StandFacing(s_farmSpot, Vector2Int.right);
            yield return PlayModeTestHelpers.WaitUntil(() => Guide.Shown.Goal == GuideGoalKind.Plant, "심기 목표");
            yield return null;
            Assert.AreEqual(ActionKind.PickSeed, Player.Offer.Kind, "심을 때인데 씨앗을 권하지 않는다");
        }

        [UnityTest]
        public IEnumerator Harvest_GuideOff_SoilAsksForSeeds()
        {
            FreezeTime();
            yield return StartNewGame();
            yield return WaitForGoal(GuideGoalKind.Harvest);
            Guide.SetOn(false);
            Assert.IsTrue(UseCell(new Vector2Int(5, 11)));
            StandFacing(s_farmSpot, Vector2Int.right);
            yield return null;
            yield return null;
            Assert.AreEqual(ActionKind.PickSeed, Player.Offer.Kind);
        }

        [UnityTest]
        public IEnumerator Press_ThatOnlyOpensTheBag_IsNotProgress()
        {
            yield return LoadWild(
                true, FarmId, s_farmSpot, 1, Morning, null,
                "farm", PlayModeTestHelpers.FarmJson(0, PlayModeTestHelpers.PlotJson(FarmId, 5, 11, string.Empty, 0, 0)),
                SectionId, GuideJson(true, "\"harvest\"", "\"walk\""));
            yield return WaitForGoal(GuideGoalKind.Plant);
            StandFacing(s_farmSpot, Vector2Int.right);
            yield return null;
            yield return null;
            Assert.AreEqual(ActionKind.PickSeed, Player.Offer.Kind, "전제: 씨앗을 고르라고 한다");
            Pass(5f);
            float idle = IdleSeconds();
            Assert.Greater(idle, 4f, "전제: 막힌 시간이 쌓였다");
            yield return TouchActionButton();
            Assert.IsTrue(Hotbar.IsChoosing, "전제: 가방이 펼쳐졌다");
            yield return TouchActionButton();
            yield return null;
            Assert.GreaterOrEqual(IdleSeconds(), idle, "펼치기만 했는데 진전으로 쳤다");
            Assert.IsTrue(Guide.HasSeenLine("press"), "버튼을 아는 사람인데 적지 않았다");

            // 고르면 (그리고 심으면) 진전이다.
            TapSlot(SlotOf("CatnipSeeds"));
            yield return null;
            yield return TouchActionButton();
            yield return null;
            Assert.AreEqual(5, Bag.CountOf("CatnipSeeds"), "전제: 심었다");
            Assert.Less(IdleSeconds(), idle, "심었는데 진전이 아니다");
        }

        // 문과 지도 (둘 다 TransitionToAsync 를 지난다). 새 지역에 들어선 뒤 화면이 다 걷힐 때까지 보이지 않고, 처음 그려질 때 제자리다.
        [UnityTest]
        public IEnumerator Region_Crossing_PointerWaitsAndStartsInPlace([Values(false, true)] bool byMap)
        {
            yield return LoadWild(
                false, FarmId, s_farmSpot, LaterDay, Morning, NoSeedsJson(), "economy", PlayModeTestHelpers.EconomyJson(0),
                SectionId, GuideJson(true, OpeningIds + ",\"greet\"", "\"walk\",\"press\""));
            yield return WaitForGoal(GuideGoalKind.SeeBoard);
            Services.Get<DeviceSettings>().SetReduceShake(true);
            GuidePointer pointer = Object.FindAnyObjectByType<GuidePointer>();
            yield return PlayModeTestHelpers.WaitUntil(() => pointer.IsShown, "전제: 문을 가리킨다");
            if (byMap)
            {
                yield return OpenMapAndPick(VillageId);
            }
            else
            {
                PushIntoPortalTo(VillageId);
            }

            yield return PlayModeTestHelpers.WaitUntil(() => World.CurrentRegion.Id == VillageId, "마을로 넘어감");
            ReleaseStick();

            // 이 코루틴은 가리킴의 LateUpdate 앞에 깨어난다. 넘어간 프레임의 그림은 다음에 본다.
            yield return null;
            int hidden = 0;
            while (World.IsTransitioning)
            {
                Assert.IsFalse(pointer.IsShown, "화면이 걷히는 동안 앞 지역의 자리를 가리킨다");
                hidden++;
                yield return null;
            }

            Assert.Greater(hidden, 0, "전제: 걷히는 동안을 보았다");
            yield return PlayModeTestHelpers.WaitUntil(() => pointer.IsShown, "마을에서 다시 가리킴");
            GuidePointerChanged target = Pointer();
            Assert.IsFalse(target.IsExit);
            Assert.AreEqual(new Vector2Int(6, 17), World.CurrentRegion.WorldToCell(target.Position), "처음 그려진 자리가 마을의 게시판이 아니다");
            Assert.AreEqual(0f, SlideOf(pointer).magnitude, 0.01f, "다른 자리에서 미끄러져 온다");
        }

        [UnityTest]
        public IEnumerator SameWork_LeftInAnotherRegion_IsPointedAtAgain_AndTheHintSaysWhere()
        {
            // 농장과 마을에 마른 작물이 하나씩 있다. 씨앗도 돈도 없다.
            string farm = PlayModeTestHelpers.FarmJson(
                0, PlayModeTestHelpers.PlotJson(FarmId, 5, 11, CatnipId, 0, 0),
                PlayModeTestHelpers.PlotJson(VillageId, VillageSoil().x, VillageSoil().y, CatnipId, 0, 0));
            yield return LoadWild(
                true, FarmId, s_farmSpot, LaterDay, Morning, PlayModeTestHelpers.InventoryJson(0, PlayModeTestHelpers.SlotJson(string.Empty, 0)),
                "farm", farm, "economy", PlayModeTestHelpers.EconomyJson(0), SectionId, GuideJson(true, MetIds, "\"walk\",\"press\",\"map\",\"offline\""));
            yield return PlayModeTestHelpers.WaitUntil(() => Guide.Shown.Target == GuideTarget.DryCrop, "마른 작물을 가리킴");
            Assert.IsFalse(Pointer().IsExit, "전제: 농장의 것부터다");
            int step = Pointer().Step;
            Assert.IsTrue(UseCell(new Vector2Int(5, 11)));
            yield return PlayModeTestHelpers.WaitUntil(() => Pointer().IsExit, "마을의 것이 남음");
            Assert.AreEqual(GuideTarget.DryCrop, Guide.Shown.Target, "전제: 같은 종류의 일이다");
            Assert.Greater(Pointer().Step, step, "다른 지역의 일이 됐는데 다시 보이지 않는다");

            using (var hints = new EventLog<GuideHint>())
            {
                Pass(PlayModeTestHelpers.FindLoadedAsset<GuideSettings>().HintIdleSeconds + 1f);
                Assert.AreEqual(TextKeys.NoticeGuideAway, hints.Last.Key, "눈앞에 없는 칸에 물을 주라고 한다");
            }

            yield return PlayModeTestHelpers.WaitUntil(() => Notice.IsVisible, "힌트가 뜸");
            Assert.AreEqual("Not here! Follow the mark", Notice.Text);
            Assert.IsTrue(Guide.HasHintedElsewhere);
        }

        [UnityTest]
        public IEnumerator WorldTap_BeforeTheFirstPress_HopsTheButtonNotTheStick([Values(false, true)] bool inStickZone)
        {
            FreezeTime();
            yield return StartNewGame();
            yield return WaitForGoal(GuideGoalKind.Harvest);
            Assert.AreEqual(ActionKind.Harvest, Player.Offer.Kind, "전제: 할 일이 버튼에 있다");
            ActionPadButton button = Object.FindAnyObjectByType<ActionPadButton>();
            StickRestHint stick = Object.FindAnyObjectByType<StickRestHint>();
            var spot = new Vector2(Screen.width * (inStickZone ? 0.2f : 0.62f), Screen.height * (inStickZone ? 0.35f : 0.55f));
            int hops = button.NudgeCount;
            int bounces = stick.BounceCount;
            float tapped = Time.realtimeSinceStartup;
            yield return PlayModeTestHelpers.TouchAt(ControlTouch, spot);
            yield return PlayModeTestHelpers.WaitUntil(() => button.NudgeCount > hops, "동작 버튼이 튐");
            Assert.Less(Time.realtimeSinceStartup - tapped, 1f, "누름의 답이 아니라 가만히 있어 튄 것이다");
            yield return null;
            Assert.AreEqual(hops + 1, button.NudgeCount);
            Assert.AreEqual(bounces, stick.BounceCount, "작물을 눌렀는데 스틱이 답한다");

            // 한 번 누른 뒤로는 버튼이 답하지 않는다.
            yield return TouchActionButton();
            yield return null;
            Assert.IsTrue(Guide.HasSeenLine("press"), "전제: 눌렀다");
            yield return PlayModeTestHelpers.TouchAt(ControlTouch, spot);
            yield return null;
            yield return null;
            Assert.AreEqual(hops + 1, button.NudgeCount);
        }

        [UnityTest]
        public IEnumerator Pick_BagTakesOnlyOneKind_PointsAtThatCrop_ThenAsksForRoom()
        {
            // 바로 앞의 캣닙은 가방에 들어가지 않고, 먼 당근은 들어간다.
            yield return LoadWild(
                true, FarmId, s_farmSpot, LaterDay, Morning, FullBagWith("Carrot"),
                "farm", PlayModeTestHelpers.FarmJson(
                    0, PlayModeTestHelpers.PlotJson(FarmId, 5, 11, CatnipId, CatnipDays, 0), PlayModeTestHelpers.PlotJson(FarmId, 8, 11, "Carrot", CarrotDays, 0)),
                SectionId, GuideJson(true, MetIds, string.Empty));
            yield return WaitForGoal(GuideGoalKind.PickCrops);
            yield return null;
            Assert.AreEqual(new Vector2Int(8, 11), World.CurrentRegion.WorldToCell(Pointer().Position), "거둘 수 없는 작물을 가리킨다");

            Assert.IsTrue(UseCell(new Vector2Int(8, 11)));
            yield return WaitForGoal(GuideGoalKind.MakeRoom);
        }

        [UnityTest]
        public IEnumerator Fish_BagCannotTakeEveryFish_AsksForRoomFirst()
        {
            // 피라미는 들어가지만 이 물에서 무는 다른 물고기는 들어가지 않는다. 그 물고기가 물면 낚고도 놓친다.
            yield return LoadWild(
                true, FarmId, s_farmSpot, LaterDay, Morning, FullBagWith("Minnow", PlayModeTestHelpers.RodItemId),
                "economy", PlayModeTestHelpers.EconomyJson(100), "quest", PlayModeTestHelpers.QuestJson(0, 0, 0, 5, 0, 0),
                SectionId, GuideJson(true, MetIds, string.Empty));
            yield return WaitForGoal(GuideGoalKind.MakeRoom);
        }

        // 가리키는 것의 종류마다 (밭의 칸, 문, 이웃, 게시판, 동물) 자리를 찾는 길이 다르다.
        [UnityTest]
        public IEnumerator Frame_DoesNotAllocate(
            [Values(GuideTarget.Neighbor, GuideTarget.Board, GuideTarget.FreeSoil, GuideTarget.DryCrop, GuideTarget.ShippingBox, GuideTarget.Bed, GuideTarget.SeedShop, GuideTarget.Ranch, GuideTarget.Animal,
                GuideTarget.LeftoverCrop, GuideTarget.RipeCrop, GuideTarget.ForageSpot, GuideTarget.FishingWater, GuideTarget.Goods)] GuideTarget target)
        {
            yield return LoadPointingAt(target);
            yield return PlayModeTestHelpers.WaitUntil(() => Guide.Shown.Target == target && Pointer().HasTarget, "가리킴: " + target);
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

        private IEnumerator LoadPointingAt(GuideTarget target)
        {
            const string BeforeShip = "\"harvest\",\"plant\",\"water\"";
            switch (target)
            {
                case GuideTarget.Neighbor:
                    return LoadGuide(VillageId, s_villageSpot, LaterDay, OpeningIds, 0);
                case GuideTarget.Board:
                    return LoadNoSeeds(VillageId, s_villageSpot, LaterDay, OpeningIds + ",\"greet\"", 0);
                case GuideTarget.FreeSoil:
                    return LoadGuide(FarmId, s_farmSpot, LaterDay, MetIds, 0);
                case GuideTarget.DryCrop:
                    return LoadWild(
                        true, FarmId, s_farmSpot, 1, Morning, null,
                        "farm", PlayModeTestHelpers.FarmJson(0, PlayModeTestHelpers.PlotJson(FarmId, 6, 11, CatnipId, 0, 0)),
                        SectionId, GuideJson(true, "\"harvest\",\"plant\"", string.Empty));
                case GuideTarget.ShippingBox:
                    return LoadWild(
                        true, FarmId, s_farmSpot, 1, Morning, PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(CatnipId, 4)),
                        SectionId, GuideJson(true, BeforeShip, string.Empty));
                case GuideTarget.LeftoverCrop:
                    return LoadWild(
                        true, FarmId, s_farmSpot, 1, Morning, null,
                        "farm", PlayModeTestHelpers.FarmJson(0, PlayModeTestHelpers.PlotJson(FarmId, 6, 11, CatnipId, CatnipDays, 0)),
                        SectionId, GuideJson(true, string.Empty, string.Empty));
                case GuideTarget.RipeCrop:
                    return LoadWild(
                        true, FarmId, s_farmSpot, LaterDay, Morning, NoSeedsJson(),
                        "farm", PlayModeTestHelpers.FarmJson(0, PlayModeTestHelpers.PlotJson(FarmId, 6, 11, CatnipId, CatnipDays, 0)),
                        SectionId, GuideJson(true, MetIds, string.Empty));
                case GuideTarget.ForageSpot:
                    return LoadNoSeeds(VillageId, s_villageSpot, CloverDay, MetIds, 0, "quest", PlayModeTestHelpers.QuestJson(0, 0, 5, 0, 0, 0));
                case GuideTarget.FishingWater:
                    return LoadWithRod("quest", PlayModeTestHelpers.QuestJson(0, 0, 0, 5, 0, 0));
                case GuideTarget.Goods:
                    return LoadWithRod("quest", PlayModeTestHelpers.QuestJson(0, 0, 5, 5, 0, 0));
                case GuideTarget.Bed:
                    return LoadGuide(FarmId, s_farmSpot, 1, BeforeShip + ",\"ship\"", 0);
                case GuideTarget.SeedShop:
                    // 상자가 차 있어 재화는 곧 넉넉하다. 난 것을 줍지 않고 의뢰의 씨앗을 사러 간다.
                    return LoadWild(
                        true, FarmId, s_farmSpot, LaterDay, Morning, NoSeedsJson(),
                        "economy", PlayModeTestHelpers.EconomyJson(300, PlayModeTestHelpers.SlotJson("Pumpkin", 100)),
                        "quest", PlayModeTestHelpers.QuestJson(0, 0, 5, 5, 0, 0), SectionId, GuideJson(true, MetIds, string.Empty));
                case GuideTarget.Ranch:
                    return LoadWild(
                        true, FarmId, s_farmSpot, LaterDay, Morning, null,
                        "quest", PlayModeTestHelpers.CompletedQuestJson(1), SectionId, GuideJson(true, MetIds, string.Empty));
                default:
                    return LoadWild(
                        true, PlayModeTestHelpers.RanchRegionId, RanchData.GetAnimalCell(0) + Vector2Int.down, LaterDay, Morning, null,
                        "quest", PlayModeTestHelpers.CompletedQuestJson(1), SectionId, GuideJson(true, MetIds, string.Empty));
            }
        }

        // 막힌 때를 재는 시계로 실제 시간을 넘긴다 (한 번에 많이 넘기면 긴 프레임으로 친다).
        private static void Pass(float seconds)
        {
            GuideController guide = Guide;
            for (float passed = 0f; passed < seconds; passed += HelpStep)
            {
                guide.Help(HelpStep);
            }
        }

        private static float IdleSeconds()
        {
            return ((GuideHintTimer)Field("_hintTimer").GetValue(Guide)).IdleSeconds;
        }

        // 마을에서 갈 수 있는 첫 흙 칸.
        private static Vector2Int VillageSoil()
        {
            WorldDefinition world = PlayModeTestHelpers.FindLoadedAsset<WorldDefinition>();
            for (int x = 0; x < 40; x++)
            {
                for (int y = 0; y < 40; y++)
                {
                    if (world.IsSoil(VillageId, new Vector2Int(x, y), 0))
                    {
                        return new Vector2Int(x, y);
                    }
                }
            }

            Assert.Fail("전제: 마을에 흙이 없다");
            return default;
        }

        private IEnumerator OpenMapAndPick(string regionId)
        {
            MapPanel panel = Object.FindAnyObjectByType<MapPanel>(FindObjectsInactive.Include);
            GameObject.Find(HudCanvasName).transform.Find("Map").GetComponent<Button>().onClick.Invoke();
            yield return PlayModeTestHelpers.WaitUntil(() => panel.IsOpen, "지도가 뜸");
            yield return PlayModeTestHelpers.WaitForWindowTapGuards();
            foreach (Image picture in panel.GetComponentsInChildren<Image>(true))
            {
                if (picture.sprite != null && picture.sprite.name == MapPicturePrefix + regionId)
                {
                    picture.transform.parent.GetComponentInChildren<Button>(true).onClick.Invoke();
                    yield break;
                }
            }

            Assert.Fail("지도에 카드가 없다: " + regionId);
        }

        // 문 바로 안쪽 칸에 서서 문 쪽으로 민다.
        private void PushIntoPortalTo(string regionId)
        {
            Region region = World.CurrentRegion;
            RegionPortal portal = Array.Find(region.GetComponentsInChildren<RegionPortal>(true), item => item.TargetRegionId == regionId);
            Assert.IsNotNull(portal, regionId + " 로 가는 문이 없다");
            Vector2Int door = region.WorldToCell(portal.transform.position);
            foreach (Vector2Int side in new[] { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down })
            {
                if (region.WalkGrid.IsWalkable(door + side) && !region.TryGetPortalAt(door + side, out _))
                {
                    StandAt(door + side);
                    HoldStick(-side);
                    return;
                }
            }

            Assert.Fail("문 앞에 설 칸이 없다");
        }

        private static Vector2 SlideOf(GuidePointer pointer)
        {
            FieldInfo field = typeof(GuidePointer).GetField("_slide", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field);
            return (Vector2)field.GetValue(pointer);
        }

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

        private static string NoSeedsJson()
        {
            return PlayModeTestHelpers.InventoryJson(0, PlayModeTestHelpers.SlotJson(string.Empty, 0));
        }

        // 그날 모든 자리의 것을 이미 주웠다. 자리는 불러온 씬의 표에서 읽는다.
        private string NothingGrows(int day)
        {
            var spots = new string[Wilds.ForageSpotCount];
            for (int i = 0; i < spots.Length; i++)
            {
                Vector2Int cell = Wilds.GetForageCell(i);
                spots[i] = PlayModeTestHelpers.ForageSpotJson(Wilds.GetForageRegionId(i), cell.x, cell.y, day);
            }

            return PlayModeTestHelpers.ForageJson(spots);
        }

        // 그날 그 자리의 것만 남았다.
        private string OnlyGrowsAt(int spot, int day)
        {
            var spots = new List<string>();
            for (int i = 0; i < Wilds.ForageSpotCount; i++)
            {
                if (i != spot)
                {
                    Vector2Int cell = Wilds.GetForageCell(i);
                    spots.Add(PlayModeTestHelpers.ForageSpotJson(Wilds.GetForageRegionId(i), cell.x, cell.y, day));
                }
            }

            return PlayModeTestHelpers.ForageJson(spots.ToArray());
        }

        // 봄에 그 지역에 클로버가 나는 자리와, fromDay 부터 처음인 그날.
        private int FindClover(string regionId, int fromDay, out int day)
        {
            for (day = fromDay; day < DaysPerSeason; day++)
            {
                for (int i = 0; i < Wilds.ForageSpotCount; i++)
                {
                    ItemDefinition item = Wilds.GetForageItem(i, day, Season.Spring);
                    if (item != null && item.Id == CloverId && Wilds.GetForageRegionId(i) == regionId)
                    {
                        return i;
                    }
                }
            }

            Assert.Fail("봄에 클로버가 나는 날이 없다: " + regionId);
            return GuidePick.NoIndex;
        }

        // 심을 것이 없는 날. 시작 가방의 씨앗이 있으면 어느 날이든 심기가 먼저다.
        private IEnumerator LoadNoSeeds(string regionId, Vector2Int cell, int day, string goalIds, int coins, params string[] sections)
        {
            var all = new List<string>(sections)
            {
                "economy", PlayModeTestHelpers.EconomyJson(coins), SectionId, GuideJson(true, goalIds, string.Empty),
            };
            yield return LoadWild(true, regionId, cell, day, Morning, NoSeedsJson(), all.ToArray());
        }

        // 낚싯대뿐인 가방과 빈 밭, 재화 0.
        private IEnumerator LoadWithRod(params string[] sections)
        {
            var all = new List<string>(sections)
            {
                "economy", PlayModeTestHelpers.EconomyJson(0), SectionId, GuideJson(true, MetIds, string.Empty),
            };
            string bag = PlayModeTestHelpers.InventoryJson(Inventory.NoSelection, PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, 1));
            yield return LoadWild(true, FarmId, s_farmSpot, LaterDay, Morning, bag, all.ToArray());
        }

        // 그것들이 하나씩 들었고 나머지 칸은 이 철에 못 심는 씨앗으로 찬 가방.
        private static string FullBagWith(params string[] itemIds)
        {
            var slots = new string[PlayModeTestHelpers.BagSlotCount];
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i] = PlayModeTestHelpers.SlotJson(i < itemIds.Length ? itemIds[i] : "PumpkinSeeds", 1);
            }

            return PlayModeTestHelpers.InventoryJson(Inventory.NoSelection, slots);
        }

        private IEnumerator LoadGuideJson(string regionId, Vector2Int cell, int day, string guideJson, int coins)
        {
            yield return LoadWild(
                true, regionId, cell, day, Morning, null, "economy", PlayModeTestHelpers.EconomyJson(coins), SectionId, guideJson);
        }

        // 상자 앞에 서서 동작 버튼과 같은 길로 한 번 누른다.
        private IEnumerator PressBox()
        {
            StandFacing(s_boxFront, Vector2Int.up);
            yield return null;
            yield return null;
            Assert.AreEqual(ActionKind.Ship, Player.Offer.Kind, "전제: 상자를 본다");
            Act();
            yield return null;
        }

        private bool HasSeeds()
        {
            return Bag.CountOf("CatnipSeeds") + Bag.CountOf("CarrotSeeds") > 0;
        }

        private static IEnumerator WaitForGoal(GuideGoalKind goal)
        {
            for (int i = 0; i < SettleFrames && Guide.Shown.Goal != goal; i++)
            {
                yield return null;
            }

            Assert.AreEqual(goal, Guide.Shown.Goal);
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
