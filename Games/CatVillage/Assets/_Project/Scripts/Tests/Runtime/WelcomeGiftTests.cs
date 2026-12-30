using System;
using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 첫 아침의 선물 (M10h S5): 둘째 날이 시작될 때 이웃이 집들이 깔개를 두고 간다. 날을 넘기는 길마다 하나뿐이고, 골라져 있고, 같은 저장에 실리고, 정산에 한 줄로 나온다.
    /// 가방이 찬 날에는 방에 놓여 있다. 뒤쪽은 놓아 보라는 안내 (목표, 힌트 둘, 놓은 뒤의 한 줄) 와 놓자마자 다시 집은 때다.
    /// </summary>
    public sealed class WelcomeGiftTests : SceneTestBase
    {
        private const string GuideSectionId = "guide";
        private const string InventorySectionId = "inventory";
        private const string RugId = PlayModeTestHelpers.WelcomeRugItemId;
        private const string FarmId = PlayModeTestHelpers.FarmRegionId;
        private const string HomeId = PlayModeTestHelpers.HomeRegionId;
        private const string FirstDayIds = "\"harvest\",\"plant\",\"water\",\"ship\",\"sleep\"";
        private const string FurnishId = "\"furnish\"";
        private const string RearrangeId = "rearrange";
        private const string FarmEntrance = "FromHome";
        private const string HomeEntrance = "FromFarm";
        private const int GiftDay = 2;
        private const int Morning = 600;
        private const int LongAwayDays = 5;
        private const float HelpStep = 0.05f;
        private const float Tick = 0.02f;

        private static readonly Vector2Int s_wakeCell = new Vector2Int(1, 4);
        private static readonly Vector2Int s_bedCell = new Vector2Int(1, 5);
        private static readonly Vector2Int s_wakeFront = new Vector2Int(1, 3);
        private static readonly Vector2Int s_firstGiftCell = new Vector2Int(2, 3);
        private static readonly Vector2Int s_secondGiftCell = new Vector2Int(3, 3);
        private static readonly Vector2Int s_farmSpot = new Vector2Int(4, 11);
        private static readonly Vector2Int s_farmDoorSpot = new Vector2Int(22, 2);

        /// <summary>날을 넘기는 길. 그동안은 하루와 여러 날이다.</summary>
        public enum NightPath
        {
            Bed,
            Forced,
            AwayOneDay,
            AwayManyDays,
        }

        private static GuideController Guide => Object.FindAnyObjectByType<GuideController>();

        private static GuideLines Lines => Object.FindAnyObjectByType<GuideLines>();

        private static GuideSettings Settings => PlayModeTestHelpers.FindLoadedAsset<GuideSettings>();

        private static string GiftLine => Text(TextKeys.SummaryLineGift);

        // ------------------------------------------------------------------ 받기

        [UnityTest]
        public IEnumerator FirstMorning_EveryPath_GivesOneRugHeldAndSavedWithTheDay([Values] NightPath path)
        {
            yield return LoadNight(path, null);
            Assert.AreEqual(0, Bag.CountOf(RugId), "전제: 첫날에는 없다");
            yield return PassNight(path);

            // 판이 떠 있다: 이미 가방과 저장에 있다. 저장은 판보다 먼저다.
            Assert.AreEqual(1, Bag.CountOf(RugId), "선물의 수");
            StringAssert.Contains(RugId, PlayModeTestHelpers.ReadSection(SaveDirectory, InventorySectionId), "선물이 날짜와 같은 저장에 실리지 않았다");
            Assert.AreEqual(1, CountOf(GiftLine, SummaryText), "정산의 선물 줄: " + SummaryText);
            Assert.AreEqual(1, CountOf(GiftLine, SummaryPanel.BodyText), "선물이 첫 줄에 섞였다");
            yield return DismissSummary();

            Assert.AreEqual(HomeId, World.CurrentRegion.Id);
            Assert.AreEqual(s_wakeCell, PlayerCell, "전제: 침대 옆에서 깬다");
            Assert.AreEqual(RugId, Bag.SelectedItem != null ? Bag.SelectedItem.Id : null, "선물이 골라져 있지 않다");
            Assert.AreEqual(0, Decor.PieceCount, "가방에 자리가 있는데 놓였다");

            // 깬 자리에서 걷지 않고 누르면 놓인다.
            yield return null;
            Player.Steer(Vector2.zero);
            Assert.AreEqual(ActionKind.Place, Player.PickOffer().Kind, "깨자마자 놓기가 버튼에 없다");
            Assert.IsTrue(Act());
            AssertPiece(s_wakeFront, RugId);
            Assert.AreEqual(0, Bag.CountOf(RugId));
        }

        [UnityTest]
        public IEnumerator FirstMorning_FullBag_LaysItOnTheFirstOpenCell(
            [Values(NightPath.Bed, NightPath.Forced, NightPath.AwayManyDays)] NightPath path, [Values(false, true)] bool isFirstCellTaken)
        {
            yield return LoadNight(path, PlayModeTestHelpers.FullBagJson(1), PlayModeTestHelpers.DecorSectionId, TakenRoom(isFirstCellTaken));
            string[] bag = SnapshotBag();
            Vector2Int cell = isFirstCellTaken ? s_secondGiftCell : s_firstGiftCell;
            using (var moved = new EventLog<DecorMoved>())
            {
                yield return PassNight(path);
                Assert.AreEqual(1, CountOf(GiftLine, SummaryText), "정산의 선물 줄: " + SummaryText);
                StringAssert.Contains(
                    RugId, PlayModeTestHelpers.ReadSection(SaveDirectory, PlayModeTestHelpers.DecorSectionId), "놓인 선물이 날짜와 같은 저장에 실리지 않았다");
                AssertBagUnchanged(bag, "가득 찬 가방이 바뀌었다");
                yield return DismissSummary();
                Assert.AreEqual(0, moved.Count, "플레이어가 놓지 않았는데 놓는 소리가 난다");
            }

            // 깬 방에 이미 놓여 있고 (모델, 그림, 길), 나갔다 와도 이어해도 그대로다.
            AssertPiece(cell, RugId);
            Assert.AreEqual(isFirstCellTaken ? 2 : 1, Decor.PieceCount);
            Assert.IsTrue(World.WarpTo(FarmId, FarmEntrance));
            Assert.IsTrue(World.WarpTo(HomeId, HomeEntrance));
            AssertPiece(cell, RugId);
            Assert.IsTrue(Saver.SaveNow());
            yield return Relaunch(SceneNames.Game);
            AssertPiece(cell, RugId);
        }

        [UnityTest]
        public IEnumerator FirstMorning_NoOpenCellAndFullBag_SaysNothing()
        {
            // 첫 밤에는 있을 수 없는 방이다. 그래도 없는 선물을 받았다고 하지 않고, 나머지 밤은 그대로 지난다.
            DecorSettings settings = PlayModeTestHelpers.FindLoadedAsset<DecorSettings>();
            var pieces = new string[settings.GiftCellCount];
            for (int i = 0; i < pieces.Length; i++)
            {
                Vector2Int cell = settings.GetGiftCell(i);
                pieces[i] = PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.RugItemId, cell.x, cell.y);
            }

            yield return LoadNight(NightPath.Bed, PlayModeTestHelpers.FullBagJson(1), PlayModeTestHelpers.DecorSectionId, PlayModeTestHelpers.DecorJson(0, pieces));
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("GiftLost"));
            yield return PassNight(NightPath.Bed);
            Assert.AreEqual(0, CountOf(GiftLine, SummaryText), SummaryText);
            yield return DismissSummary();
            Assert.AreEqual(pieces.Length, Decor.PieceCount);
            Assert.AreEqual(GiftDay, Cycle.Day);
        }

        [UnityTest]
        public IEnumerator FirstMorning_AnotherItemOrTheEmptySlotIsHeld_EndsWithTheRugHeld([Values(false, true)] bool isEmptySlotHeld)
        {
            // 새 게임 가방의 첫 칸은 비어 있다. 그 칸을 골라 둔 채 자면 선물이 바로 그 칸에 든다: 다시 고르면 풀려 버린다.
            yield return LoadNight(NightPath.Forced, PlayModeTestHelpers.StarterInventoryJson(isEmptySlotHeld ? 0 : PlayModeTestHelpers.RodSlot));
            Assert.AreEqual(isEmptySlotHeld, Bag.SelectedIndex == LowestEmptySlot(), "전제: 고른 칸");
            yield return PassNight(NightPath.Forced);
            Assert.AreEqual(RugId, Bag.SelectedItem != null ? Bag.SelectedItem.Id : null, "선물이 골라져 있지 않다");
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator FirstMorning_GuideOff_StillGivesTheRug()
        {
            yield return LoadNight(NightPath.Bed, null, GuideSectionId, PlayModeTestHelpers.GuideOffJson());
            Assert.IsFalse(Guide.IsOn, "전제: 안내를 껐다");
            yield return PassNight(NightPath.Bed);
            Assert.AreEqual(1, CountOf(GiftLine, SummaryText));
            yield return DismissSummary();
            Assert.AreEqual(1, Bag.CountOf(RugId), "안내를 끈 사람에게 선물이 없다");
            Assert.AreEqual(GuideGoalKind.None, Guide.Shown.Goal);
        }

        [UnityTest]
        public IEnumerator LaterMornings_NeverGiveIt([Values(NightPath.Bed, NightPath.AwayManyDays)] NightPath path, [Values(2, 8)] int day)
        {
            // 이미 둘째 날을 지난 저장: 예전 빌드에서 시작한 사람에게는 오지 않는다.
            yield return LoadWild(true, HomeId, s_wakeCell, day, Morning, null);
            yield return PassNight(path);
            Assert.AreEqual(0, CountOf(GiftLine, SummaryText), SummaryText);
            yield return DismissSummary();
            Assert.AreEqual(0, Bag.CountOf(RugId));
            Assert.AreEqual(0, Decor.PieceCount);
        }

        [UnityTest]
        public IEnumerator Continue_AfterTheGift_NeverGivesItAgain([Values(false, true)] bool isKilledOnTheSummary)
        {
            yield return LoadNight(NightPath.Bed, null);
            yield return PassNight(NightPath.Bed);
            if (!isKilledOnTheSummary)
            {
                yield return DismissSummary();
                Saver.SaveNow();
            }

            // 판이 떠 있는 채 꺼졌어도 날짜와 선물이 함께 저장돼 있다.
            yield return Relaunch(SceneNames.Game);
            Assert.AreEqual(GiftDay, Cycle.Day);
            Assert.AreEqual(1, Bag.CountOf(RugId), "이어하니 선물의 수가 다르다");
            yield return SleepToSummary();
            Assert.AreEqual(0, CountOf(GiftLine, SummaryText), SummaryText);
            yield return DismissSummary();
            Assert.AreEqual(1, Bag.CountOf(RugId), "다음 날 또 왔다");
        }

        // ------------------------------------------------------------------ 놓아 보라는 안내

        [UnityTest]
        public IEnumerator Furnish_AskedOnWaking_StampedWhenPlaced_AndPickingItUpAgainIsQuiet()
        {
            yield return LoadNight(NightPath.Bed, null, GuideSectionId, GuideJson(FirstDayIds, "\"press\",\"walk\",\"map\""));
            yield return PassNight(NightPath.Bed);
            yield return DismissSummary();
            yield return WaitForGoal(GuideGoalKind.Furnish);
            GuideGoalPlate plate = Object.FindAnyObjectByType<GuideGoalPlate>();
            yield return PlayModeTestHelpers.WaitUntil(() => plate.Goal == GuideGoalKind.Furnish, "판의 목표");
            ActionPadButton button = Object.FindAnyObjectByType<ActionPadButton>();
            yield return PlayModeTestHelpers.WaitUntil(() => button.ShownKind == ActionKind.Place, "놓기 버튼");
            Assert.AreSame(button.ShownIcon, plate.Picture, "판의 그림이 누를 버튼의 그림이 아니다");

            using var goals = new EventLog<GuideGoalChanged>();
            Assert.IsTrue(Act());
            AssertPiece(s_wakeFront, RugId);
            yield return PlayModeTestHelpers.WaitUntil(() => goals.Count > 0, "놓은 뒤의 목표");
            Assert.IsTrue(goals.Events[0].IsPreviousReached, "놓았는데 도장이 없다");
            Assert.AreNotEqual(GuideGoalKind.Furnish, Guide.Shown.Goal);
            GuideGoalKind next = Guide.Shown.Goal;

            // 같은 자리에서 한 번 더 눌렀다: 다시 집힌다. 목표는 그대로 다음 것이고 도장도 다시 찍히지 않는다.
            goals.Clear();
            Assert.AreEqual(ActionKind.Take, Player.PickOffer().Kind, "전제: 놓은 것을 다시 집는 버튼이다");
            Assert.IsTrue(Act());
            AssertNoPiece(s_wakeFront);
            Assert.AreEqual(1, Bag.CountOf(RugId));
            yield return null;
            yield return null;
            Assert.AreEqual(next, Guide.Shown.Goal, "다시 집었더니 목표가 바뀌었다");
            foreach (GuideGoalChanged changed in goals.Events)
            {
                Assert.IsFalse(changed.IsPreviousReached, "다시 집었는데 도장이 찍혔다");
            }

            // 되집힌 사람에게도 "다시 집어서 옮길 수 있다" 가 뜬다.
            yield return WaitForLine(RearrangeId);
            Notice.Advance(Settings.LineReadSeconds);
            Assert.IsTrue(Guide.HasSeenLine(RearrangeId));
            Assert.IsTrue(Saver.SaveNow());
            StringAssert.Contains(FurnishId, PlayModeTestHelpers.ReadSection(SaveDirectory, GuideSectionId));

            // 거둔 가구는 골라져 있지 않다 (있던 규칙). 골라서 또 놓아도 같은 말을 하지 않고, 이어해도 목표가 다시 나오지 않는다.
            Assert.IsNull(Bag.SelectedItem);
            SelectItem(RugId);
            Assert.IsTrue(UseCell(s_wakeFront));
            AssertPiece(s_wakeFront, RugId);
            Assert.IsFalse(IsWaiting(RearrangeId));
            Assert.IsTrue(UseCell(s_wakeFront));
            AssertNoPiece(s_wakeFront);
            Saver.SaveNow();
            yield return Relaunch(SceneNames.Game);
            yield return PlayModeTestHelpers.WaitUntil(() => Guide.Shown.Goal != GuideGoalKind.None, "이어한 목표");
            Assert.AreNotEqual(GuideGoalKind.Furnish, Guide.Shown.Goal);
        }

        [UnityTest]
        public IEnumerator Furnish_NotPlaced_IsAskedTheNextDayAndThenPasses()
        {
            yield return LoadNight(NightPath.Forced, null, GuideSectionId, GuideJson(FirstDayIds, "\"press\",\"walk\""));
            yield return PassNight(NightPath.Forced);
            yield return DismissSummary();
            yield return WaitForGoal(GuideGoalKind.Furnish);

            // 놓지 않고 밭으로 나가면 밭의 일을 한다. 도장은 없다.
            using (var goals = new EventLog<GuideGoalChanged>())
            {
                Assert.IsTrue(World.WarpTo(FarmId, FarmEntrance));
                yield return PlayModeTestHelpers.WaitUntil(() => goals.Count > 0, "밖의 목표");
                Assert.IsFalse(goals.Events[0].IsPreviousReached, "놓지 않았는데 도장이 찍혔다");
                Assert.AreNotEqual(GuideGoalKind.Furnish, Guide.Shown.Goal);
            }

            yield return Sleep();
            Assert.AreEqual(GiftDay + 1, Cycle.Day);
            yield return WaitForGoal(GuideGoalKind.Furnish);
            yield return Sleep();
            yield return PlayModeTestHelpers.WaitUntil(() => Guide.Shown.Goal != GuideGoalKind.None, "넷째 날의 목표");
            yield return null;
            Assert.AreNotEqual(GuideGoalKind.Furnish, Guide.Shown.Goal, "사흘째가 지났는데 남았다");
            Assert.AreEqual(1, Bag.CountOf(RugId), "선물은 그대로다");
            Saver.SaveNow();
            StringAssert.DoesNotContain(FurnishId, PlayModeTestHelpers.ReadSection(SaveDirectory, GuideSectionId), "하지 않은 것을 해낸 것으로 적었다");
        }

        [UnityTest]
        public IEnumerator Furnish_Stuck_HintSaysToPickItOrToFaceTheFloor([Values(false, true)] bool isHeld)
        {
            string bag = PlayModeTestHelpers.InventoryJson(
                isHeld ? 0 : Inventory.NoSelection, PlayModeTestHelpers.SlotJson(RugId, 1));
            yield return LoadWild(
                true, HomeId, s_wakeCell, GiftDay, Morning, bag, GuideSectionId, GuideJson(FirstDayIds, "\"press\",\"walk\""));
            yield return WaitForGoal(GuideGoalKind.Furnish);
            Assert.IsFalse(Guide.IsPointingElsewhere);
            using var hints = new EventLog<GuideHint>();
            GuideController guide = Guide;
            for (float passed = 0f; passed < Settings.HintIdleSeconds + 1f; passed += HelpStep)
            {
                guide.Help(HelpStep);
            }

            Assert.AreEqual(isHeld ? TextKeys.NoticeGuidePlace : TextKeys.NoticeGuidePickFurniture, hints.Last.Key);
        }

        [UnityTest]
        public IEnumerator RearrangeLine_ReadOrPickedByOneself_IsNotSaidAgain([Values(false, true)] bool isMovedEarly)
        {
            // 놓은 것이 없는 채로 켠 사람이 가구를 놓는다. 틈이 지나기 전에 다른 가구를 집어도 기다리던 줄은 남는다.
            string rooms = isMovedEarly ? PlayModeTestHelpers.DecorJson(0, PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.ChairItemId, 3, 3)) : PlayModeTestHelpers.DecorJson(0);
            yield return LoadWild(
                true, HomeId, s_firstGiftCell, GiftDay, Morning,
                PlayModeTestHelpers.InventoryJson(0, PlayModeTestHelpers.SlotJson(RugId, 1)),
                PlayModeTestHelpers.DecorSectionId, rooms, GuideSectionId, GuideJson(FirstDayIds + "," + FurnishId, "\"press\",\"walk\",\"map\",\"furniture\""));
            if (isMovedEarly)
            {
                // 한 번도 놓지 않고 있던 가구를 스스로 집었다: 이미 아는 것이다.
                Assert.IsTrue(UseCell(s_secondGiftCell));
                Assert.IsTrue(Guide.HasSeenLine(RearrangeId), "스스로 집었는데 적지 않았다");
                yield break;
            }

            Assert.IsTrue(UseCell(s_secondGiftCell));
            AssertPiece(s_secondGiftCell, RugId);
            Assert.IsTrue(IsWaiting(RearrangeId), "놓았는데 줄을 서지 않았다");
            Assert.IsTrue(UseCell(s_secondGiftCell));
            Assert.IsFalse(Guide.HasSeenLine(RearrangeId), "읽기 전에 되집혔는데 아는 것으로 쳤다");
            yield return WaitForLine(RearrangeId);
        }

        [UnityTest]
        public IEnumerator RearrangeLine_RightAfterAnotherLine_DoesNotWaitForTheGap()
        {
            // 첫 아침에는 전날 밤에 읽은 줄의 틈이 남아 있다. 기다리면 집을 나선 뒤라 뜨지 못한다.
            yield return LoadWild(
                true, HomeId, s_firstGiftCell, GiftDay, Morning,
                PlayModeTestHelpers.InventoryJson(0, PlayModeTestHelpers.SlotJson(RugId, 1)),
                GuideSectionId, GuideJson(FirstDayIds, "\"press\",\"walk\",\"map\",\"furniture\""));
            yield return OpenAlmanac();
            yield return CloseAlmanac();
            yield return WaitForLine("almanac");
            Notice.Advance(Settings.LineReadSeconds);
            Assert.IsTrue(Guide.HasSeenLine("almanac"), "전제: 앞의 줄을 막 읽었다");
            Notice.Advance(Settings.LineReadSeconds * 10f);
            Assert.IsFalse(Notice.IsVisible, "전제: 앞의 줄이 내려갔다");
            SelectItem(RugId);
            Assert.IsTrue(UseCell(s_secondGiftCell));
            for (int i = 0; i < 3; i++)
            {
                yield return null;
                Notice.Advance(Tick);
            }

            Assert.IsTrue(Notice.IsVisible, "놓았는데 앞 줄의 틈을 기다린다");
            Assert.AreEqual(Text(TextKeys.GuideLine(RearrangeId)), Notice.Text);
        }

        // ------------------------------------------------------------------ 도우미

        // 그 길로 밤을 맞을 자리에서 첫날을 연다. 억지 잠은 농장에서다 (집으로 옮겨진 뒤에 날이 넘어간다).
        private IEnumerator LoadNight(NightPath path, string bag, params string[] extraSections)
        {
            return path == NightPath.Forced
                ? LoadWild(true, FarmId, s_farmSpot, 1, Morning, bag, extraSections)
                : path == NightPath.Bed
                    ? LoadHome(true, s_wakeCell, bag, extraSections)
                    : LoadWild(true, FarmId, s_farmDoorSpot, 1, Morning, bag, extraSections);
        }

        // 밤을 넘기고 정산 판이 뜰 때까지 기다린다.
        private IEnumerator PassNight(NightPath path)
        {
            switch (path)
            {
                case NightPath.Bed:
                    StandFacing(s_wakeCell, s_bedCell - s_wakeCell);
                    Assert.IsTrue(Act(), "침대를 본 동작이 거절됐다");
                    yield return PlayModeTestHelpers.WaitUntil(() => SleepConfirm.IsOpen, "잠 확인 창이 열림");
                    PlayModeTestHelpers.Click(SleepConfirm, PrimaryButtonName);
                    break;
                case NightPath.Forced:
                    RequestSleep(true);
                    break;
                default:
                    Assert.IsTrue(Cycle.SkipAhead(path == NightPath.AwayOneDay ? 1 : LongAwayDays, true), "그동안의 흐름이 시작되지 않았다");
                    break;
            }

            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 판이 뜸");
        }

        private static string TakenRoom(bool isFirstCellTaken)
        {
            return isFirstCellTaken
                ? PlayModeTestHelpers.DecorJson(0, PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.ChairItemId, s_firstGiftCell.x, s_firstGiftCell.y))
                : PlayModeTestHelpers.DecorJson(0);
        }

        private static int CountOf(string part, string whole)
        {
            return whole.Split(new[] { part }, StringSplitOptions.None).Length - 1;
        }

        private static string GuideJson(string goalIds, string lineIds)
        {
            return "{\"_isOn\":true,\"_goalIds\":[" + goalIds + "],\"_lineIds\":[" + lineIds + "]}";
        }

        private static IEnumerator WaitForGoal(GuideGoalKind goal)
        {
            yield return PlayModeTestHelpers.WaitUntil(() => Guide.Shown.Goal == goal, "목표 " + goal);
        }

        private IEnumerator WaitForLine(string id)
        {
            string text = Text(TextKeys.GuideLine(id));
            yield return PlayModeTestHelpers.WaitUntil(
                () =>
                {
                    if (Notice.IsVisible && Notice.Text == text)
                    {
                        return true;
                    }

                    Notice.Advance(Tick);
                    return false;
                },
                "한 줄이 뜸: " + id);
        }

        private static bool IsWaiting(string id)
        {
            var field = typeof(GuideLines).GetField("_queue", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.IsNotNull(field);
            var queue = (GuideLineQueue)field.GetValue(Lines);
            for (int i = 0; i < Settings.LineCount; i++)
            {
                if (Settings.GetGuideLine(i).Id == id)
                {
                    return queue.IsWanted(i);
                }
            }

            Assert.Fail("표에 없는 줄이다: " + id);
            return false;
        }

        private static string Text(string key)
        {
            return GameText.Get(GameText.CurrentTable(), key);
        }
    }
}
