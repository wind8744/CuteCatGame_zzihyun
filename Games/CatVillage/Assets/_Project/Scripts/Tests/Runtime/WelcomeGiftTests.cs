using System;
using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using CatGames.Core;
using CatGames.Core.Events;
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
        private const int LastFurnishDay = 7;
        private const int Morning = 600;
        private const int LongAwayDays = 5;
        private const float HelpStep = 0.05f;
        private const float Tick = 0.02f;

        // 놓은 깔개를 지나 그 칸들에서 다 벗어난 거리 (칸).
        private const float WalkedPastCells = 1.8f;

        // 깬 뒤에 지켜보는 프레임의 수: 틈을 기다리지 않는 줄은 몇 프레임 안에 뜬다.
        private const int MorningFrames = 30;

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

            // 선물은 수 줄들에 섞이지 않고 받은 것의 그림 옆의 제 줄이다 (M10h S8).
            Assert.AreEqual(GiftLine, SummaryGift, "선물이 제 줄에 없다");
            Assert.AreEqual(0, CountOf(GiftLine, SummaryPanel.BodyText), "선물이 수 줄들에 섞였다");
            Assert.AreEqual(0, CountOf(GiftLine, SummaryWindow.LeadText), "선물이 첫 줄에 섞였다");
            Assert.IsNotNull(Bag.SelectedItem, "전제: 선물을 들고 있다");
            Assert.AreSame(Bag.SelectedItem.Icon, SummaryWindow.GiftIcon, "선물 줄의 그림이 받은 것의 그림이 아니다");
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
            Assert.IsNull(SummaryWindow.GiftIcon, "받지 못한 선물의 그림이 떴다");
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
            Assert.IsFalse(SummaryWindow.Window.Find("Gift").gameObject.activeSelf, "어제의 선물 줄이 다음 정산에 남았다");
            yield return DismissSummary();
            Assert.AreEqual(1, Bag.CountOf(RugId), "다음 날 또 왔다");
        }

        [UnityTest]
        public IEnumerator FirstMorning_DayStartedWithoutASummary_StillGivesTheRug()
        {
            // 정산 없이 날만 알리는 쪽 (시험, 뒤에 생길 흐름) 에서도 선물은 온다. 그 전에는 가방에 넣은 뒤 줄을 적다가 던졌다 (M10h S8).
            yield return LoadNight(NightPath.Bed, null);
            Services.Get<EventBus>().Publish(new DayStarted(GiftDay, null, false));
            Assert.AreEqual(1, Bag.CountOf(RugId), "정산이 없다고 선물이 오지 않았다");
            Assert.AreEqual(RugId, Bag.SelectedItem != null ? Bag.SelectedItem.Id : null, "선물이 골라져 있지 않다");
        }

        // ------------------------------------------------------------------ 깬 아침의 헛집기 (M10h S8)

        [UnityTest]
        public IEnumerator Waking_PieceInFront_EveryPath_IsNotOfferedUntilThePlayerSteersOrTurns(
            [Values] NightPath path, [Values(false, true)] bool isTurnedNotSteered)
        {
            // 배운 대로 깬 자리의 앞 칸에 놓은 깔개다. 다음 아침마다 큰 버튼이 "집기" 였다: 깨면 아래를 보는데 그 방향은 손이 고른 것이 아니다.
            yield return LoadLaterNight(path, PlayModeTestHelpers.StarterInventoryJson(PlayModeTestHelpers.RodSlot));
            yield return PassNight(path);
            yield return DismissSummary();
            Assert.AreEqual(s_wakeCell, PlayerCell, "전제: 침대 옆에서 깬다");
            AssertPiece(s_wakeFront, RugId);
            ActionPadButton button = Object.FindAnyObjectByType<ActionPadButton>();
            yield return null;
            Player.Steer(Vector2.zero);
            yield return null;

            // 버튼도 꺾쇠도 (같은 제안 하나를 쓴다) 앞 칸의 깔개가 아니다. 눌러도 집히지 않는다.
            ActionOffer offer = Player.PickOffer();
            Assert.AreNotEqual(ActionKind.Take, offer.Kind, "깨자마자 앞 칸의 가구를 집으라고 한다");
            Assert.AreNotEqual(ActionKind.Take, Player.Offer.Kind, "깬 아침의 꺾쇠가 앞 칸의 가구를 가리킨다");
            Assert.AreNotEqual(ActionKind.Take, button.ShownKind, "깬 아침의 버튼이 집기다");
            Act();
            if (SleepConfirm.IsOpen)
            {
                // 곁의 침대가 "자기" 를 묻는다 (있던 규칙). 답하지 않으면 하루는 넘어가지 않는다.
                PlayModeTestHelpers.Click(SleepConfirm, SecondaryButtonName);
                yield return PlayModeTestHelpers.WaitUntil(() => !SleepConfirm.IsOpen && Player.enabled, "잠 확인 창이 닫힘");
            }

            AssertPiece(s_wakeFront, RugId);
            Assert.AreEqual(0, Bag.CountOf(RugId), "깨자마자 누른 것이 앞 칸의 깔개를 집었다");

            // 스스로 그쪽을 다시 밀거나 (제자리여도) 돌아보면 고른 방향이다: 집기가 된다.
            if (isTurnedNotSteered)
            {
                Player.Face(Vector2Int.right);
                Player.Face(Vector2Int.down);
            }
            else
            {
                // 창이 닫힌 뒤에는 엄지를 한 번 떼어야 민 것이 먹는다 (있던 규칙).
                Player.Steer(Vector2.zero);
                Player.Steer(Vector2.down);
                Player.Steer(Vector2.zero);
            }

            yield return null;
            Player.Steer(Vector2.zero);
            Assert.AreEqual(s_wakeCell, PlayerCell, "전제: 한 프레임 밀어서는 칸을 떠나지 않는다");
            Assert.AreEqual(ActionKind.Take, Player.PickOffer().Kind, "스스로 본 앞 칸의 가구인데 집기가 아니다");
            Assert.AreEqual(s_wakeFront, Player.PickOffer().Cell);
            Assert.IsTrue(Act());
            AssertNoPiece(s_wakeFront);
            Assert.AreEqual(1, Bag.CountOf(RugId));
        }

        [UnityTest]
        public IEnumerator Waking_EmptyCellInFront_StillPlacesWithOnePress_AndMashingDoesNotTakeItBack([Values] NightPath path)
        {
            // 놓기는 그대로다: 둘째 날의 "한 번 눌러 놓기". 놓은 그 자리에서 이어 눌러도 (아직 스스로 움직이지 않았다) 도로 집히지 않는다.
            yield return LoadNight(path, null);
            yield return PassNight(path);
            yield return DismissSummary();
            yield return null;
            Player.Steer(Vector2.zero);
            int day = Cycle.Day;
            Assert.AreEqual(ActionKind.Place, Player.PickOffer().Kind, "깨자마자 놓기가 버튼에 없다");
            Assert.IsTrue(Act());
            AssertPiece(s_wakeFront, RugId);

            Assert.AreNotEqual(ActionKind.Take, Player.PickOffer().Kind, "놓자마자 같은 버튼이 집기가 됐다");
            Act();
            if (SleepConfirm.IsOpen)
            {
                PlayModeTestHelpers.Click(SleepConfirm, SecondaryButtonName);
                yield return PlayModeTestHelpers.WaitUntil(() => !SleepConfirm.IsOpen && Player.enabled, "잠 확인 창이 닫힘");
            }

            AssertPiece(s_wakeFront, RugId);
            Assert.AreEqual(0, Bag.CountOf(RugId), "연타가 놓은 깔개를 도로 집었다");
            Assert.AreEqual(day, Cycle.Day, "연타가 하루를 넘겼다");
        }

        [UnityTest]
        public IEnumerator Continue_FacingAPiece_IsNotOfferedUntilThePlayerTurns()
        {
            // 이어하면 저장된 칸에 오른쪽을 보고 선다 (방향은 저장하지 않는다). 그 방향도 손이 고른 것이 아니다.
            Vector2Int piece = s_firstGiftCell + Vector2Int.right;
            yield return LoadWild(
                true, HomeId, s_firstGiftCell, GiftDay, Morning, PlayModeTestHelpers.StarterInventoryJson(PlayModeTestHelpers.RodSlot),
                PlayModeTestHelpers.DecorSectionId, PlayModeTestHelpers.DecorJson(0, PlayModeTestHelpers.PieceJson(RugId, piece.x, piece.y)));
            AssertPiece(piece, RugId);
            yield return null;
            Player.Steer(Vector2.zero);
            Assert.AreNotEqual(ActionKind.Take, Player.PickOffer().Kind, "이어하자마자 앞 칸의 가구를 집으라고 한다");

            // 창을 열었다 닫는 것은 방향을 고른 것이 아니다. 돌아보면 고른 것이다.
            Player.enabled = false;
            Player.enabled = true;
            Player.Steer(Vector2.zero);
            Assert.AreNotEqual(ActionKind.Take, Player.PickOffer().Kind, "조작이 풀렸을 뿐인데 집기가 됐다");
            Player.Face(Vector2Int.right);
            Assert.AreEqual(ActionKind.Take, Player.PickOffer().Kind, "스스로 본 앞 칸의 가구인데 집기가 아니다");
        }

        // ------------------------------------------------------------------ 밤을 넘긴 한 줄 (M10h S8)

        [UnityTest]
        public IEnumerator RearrangeLine_UnreadWhenTheNightFalls_IsNotSaidInTheMorning_AndComesBackOnTheNextPlacing(
            [Values(NightPath.Bed, NightPath.Forced, NightPath.AwayOneDay)] NightPath path)
        {
            // 놓자마자 (한 줄을 읽기 전에) 잤다. 집에서 잠들면 지역이 바뀌지 않아 그 줄이 아침까지 줄을 서 있다가, 집기가 버튼에 없는 침대 옆에서 "다시 집을 수 있다" 고 했다.
            yield return LoadWild(
                true, HomeId, s_wakeCell, GiftDay, Morning,
                PlayModeTestHelpers.InventoryJson(0, PlayModeTestHelpers.SlotJson(RugId, 1), PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RugItemId, 1)),
                GuideSectionId, GuideJson(FirstDayIds + "," + FurnishId, "\"press\",\"walk\",\"map\",\"furniture\""));
            StandFacing(s_wakeCell, Vector2Int.down);
            Assert.IsTrue(Act());
            AssertPiece(s_wakeFront, RugId);
            Assert.IsTrue(IsWaiting(RearrangeId), "전제: 놓아서 줄을 섰다");

            yield return PassNight(path);
            yield return DismissSummary();
            Assert.IsFalse(IsWaiting(RearrangeId), "어제의 줄이 아침까지 줄을 서 있다");
            string line = Text(TextKeys.GuideLine(RearrangeId));
            for (int i = 0; i < MorningFrames; i++)
            {
                yield return null;
                Notice.Advance(Tick);
                Assert.IsFalse(Notice.IsVisible && Notice.Text == line, "어제 놓은 가구의 말이 깬 아침에 떴다");
            }

            // 읽지 못한 배움은 사라지지 않는다: 본 것으로 적지 않았으니 다음에 가구를 놓는 그 자리에서 뜬다.
            Assert.IsFalse(Guide.HasSeenLine(RearrangeId), "읽지 않은 줄을 본 것으로 적었다");
            SelectItem(PlayModeTestHelpers.RugItemId);
            Assert.IsTrue(UseCell(s_secondGiftCell));
            AssertPiece(s_secondGiftCell, PlayModeTestHelpers.RugItemId);
            yield return WaitForLine(RearrangeId);
            Notice.Advance(Settings.LineReadSeconds);
            Assert.IsTrue(Guide.HasSeenLine(RearrangeId));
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

            // 돌아봤다가 다시 그쪽을 보고 눌렀다 (깬 그대로는 집기가 나오지 않는다, M10h S8): 다시 집힌다.
            // 목표는 그대로 다음 것이고 도장도 다시 찍히지 않는다.
            goals.Clear();
            Player.Face(Vector2Int.right);
            Player.Face(Vector2Int.down);
            Assert.AreEqual(ActionKind.Take, Player.PickOffer().Kind, "전제: 놓은 것을 다시 집는 버튼이다");
            Assert.IsTrue(ActAndRefresh());
            AssertNoPiece(s_wakeFront);
            Assert.AreEqual(1, Bag.CountOf(RugId));
            yield return null;
            yield return null;
            Assert.AreEqual(next, Guide.Shown.Goal, "다시 집었더니 목표가 바뀌었다");
            foreach (GuideGoalChanged changed in goals.Events)
            {
                Assert.IsFalse(changed.IsPreviousReached, "다시 집었는데 도장이 찍혔다");
            }

            // 줄이 뜨기 전에 되집었다 (돌아보고 누른 것이 한 프레임 안이다). 든 동안에는 버튼이 "놓기" 라 "다시 집을 수 있다" 고 하지 않는다 (M10h S8d).
            Assert.IsTrue(IsWaiting(RearrangeId), "읽기 전에 되집혔는데 줄을 거뒀다");
            yield return AssertLineStaysDown(RearrangeId, "가구를 든 채 (버튼은 놓기) 다시 집을 수 있다고 한다");

            // 거둔 가구는 손에 들려 있다 (M10h S8). 다시 놓아 버튼이 "집기" 가 되면 그때 말한다.
            Assert.AreEqual(RugId, Bag.SelectedItem != null ? Bag.SelectedItem.Id : null, "집은 가구를 들고 있지 않다");
            Assert.IsTrue(UseCell(s_wakeFront));
            AssertPiece(s_wakeFront, RugId);
            yield return WaitForLine(RearrangeId);
            Assert.AreEqual(ActionKind.Take, Player.Offer.Kind, "줄이 떴는데 버튼이 집기가 아니다");
            Notice.Advance(Settings.LineReadSeconds);
            Assert.IsTrue(Guide.HasSeenLine(RearrangeId));
            Assert.IsTrue(Saver.SaveNow());
            StringAssert.Contains(FurnishId, PlayModeTestHelpers.ReadSection(SaveDirectory, GuideSectionId));

            // 읽은 뒤에는 집었다 또 놓아도 같은 말을 하지 않고, 이어해도 목표가 다시 나오지 않는다.
            Assert.IsTrue(UseCell(s_wakeFront));
            AssertNoPiece(s_wakeFront);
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
        public IEnumerator Furnish_NotPlaced_IsAskedEachMorningThroughTheSeventhDayAndThenPasses()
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

            // 7일째까지 날마다 다시 묻고 (M10h S8. 그 전에는 3일째까지였다), 8일째에는 조용히 지나간다.
            for (int day = GiftDay + 1; day <= LastFurnishDay; day++)
            {
                yield return Sleep();
                Assert.AreEqual(day, Cycle.Day);
                yield return WaitForGoal(GuideGoalKind.Furnish);
            }

            yield return Sleep();
            Assert.AreEqual(LastFurnishDay + 1, Cycle.Day);
            yield return PlayModeTestHelpers.WaitUntil(() => Guide.Shown.Goal != GuideGoalKind.None, "여드레째의 목표");
            yield return null;
            Assert.AreNotEqual(GuideGoalKind.Furnish, Guide.Shown.Goal, "이레째가 지났는데 남았다");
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
            // 놓은 것이 없는 채로 켠 사람이 가구를 놓는다. 줄을 읽기 전에 되집어도 기다리던 줄은 남고, 다시 놓으면 그 자리에서 뜬다.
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
            Assert.IsTrue(FaceCell(s_secondGiftCell));
            Assert.IsTrue(ActAndRefresh());
            AssertNoPiece(s_secondGiftCell);
            Assert.IsFalse(Guide.HasSeenLine(RearrangeId), "읽기 전에 되집혔는데 아는 것으로 쳤다");
            Assert.IsTrue(IsWaiting(RearrangeId), "읽기 전에 되집혔는데 줄을 거뒀다");

            // 든 동안에는 버튼이 "놓기" 다. 그 버튼 위에 "다시 집을 수 있다" 고 하지 않는다 (M10h S8d).
            yield return AssertLineStaysDown(RearrangeId, "가구를 든 채 (버튼은 놓기) 다시 집을 수 있다고 한다");
            Assert.IsTrue(UseCell(s_secondGiftCell));
            AssertPiece(s_secondGiftCell, RugId);
            yield return WaitForLine(RearrangeId);
            Assert.AreEqual(ActionKind.Take, Player.Offer.Kind, "줄이 떴는데 버튼이 집기가 아니다");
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

            // 이어한 자리의 방향 (오른쪽) 은 손이 고른 것이 아니다. 스스로 그쪽을 본 뒤에 놓는다: 놓자마자 버튼이 "집기" 다.
            StandFacing(s_firstGiftCell, Vector2Int.right);
            Assert.IsTrue(UseCell(s_secondGiftCell));
            for (int i = 0; i < 3; i++)
            {
                yield return null;
                Notice.Advance(Tick);
            }

            // 낮에 스스로 본 자리에서 놓았다: 놓자마자 버튼이 "집기" 라 줄도 바로 뜬다 (깬 자리에서 놓은 때와 다르다, M10h S8d).
            Assert.IsTrue(Notice.IsVisible, "놓았는데 앞 줄의 틈을 기다린다");
            Assert.AreEqual(Text(TextKeys.GuideLine(RearrangeId)), Notice.Text);
            Assert.AreEqual(ActionKind.Take, Player.Offer.Kind, "줄이 떴는데 버튼이 집기가 아니다");
            Assert.AreEqual(ActionKind.Take, Object.FindAnyObjectByType<ActionPadButton>().ShownKind, "줄이 떴는데 화면의 버튼이 집기가 아니다");
        }

        // ------------------------------------------------------------------ 줄과 버튼이 같은 말을 한다 (M10h S8d)

        [UnityTest]
        public IEnumerator RearrangeLine_PlacedOnWaking_IsSaidOnlyOnceTheButtonOffersTaking(
            [Values(NightPath.Bed, NightPath.Forced, NightPath.AwayOneDay)] NightPath path)
        {
            // 2일째 아침, 깬 자리에서 선물을 놓는다. 깬 방향은 손이 고른 것이 아니라 버튼은 "집기" 가 아니고 곁의 침대의 "자기" 다 (M10h S8).
            // 그 버튼 위에 "다시 집어서 옮길 수 있어요" 가 떴다: 줄이 시키는 일을 버튼이 하지 않는다.
            yield return LoadNight(path, null, GuideSectionId, GuideJson(FirstDayIds, "\"press\",\"walk\",\"map\""));
            yield return PassNight(path);
            yield return DismissSummary();
            ActionPadButton button = Object.FindAnyObjectByType<ActionPadButton>();
            yield return PlayModeTestHelpers.WaitUntil(() => button.ShownKind == ActionKind.Place, "놓기 버튼");
            Assert.IsTrue(ActAndRefresh());
            AssertPiece(s_wakeFront, RugId);
            Assert.IsTrue(IsWaiting(RearrangeId), "놓았는데 줄을 서지 않았다");

            // 놓은 직후: 줄은 없고 버튼은 "자기" 다.
            yield return AssertLineStaysDown(RearrangeId, "버튼이 집기가 아닌데 다시 집을 수 있다고 한다");
            Assert.AreEqual(ActionKind.Sleep, button.ShownKind, "깬 자리에서 놓은 뒤의 버튼");
            Assert.IsTrue(IsWaiting(RearrangeId), "말하지 못한 줄을 버렸다");

            // 다른 쪽을 돌아본 것만으로는 아니다: 그 가구가 앞 칸이 아니라 버튼이 집기가 아니다.
            Player.Face(Vector2Int.right);
            yield return AssertLineStaysDown(RearrangeId, "가구를 보지 않는데 다시 집을 수 있다고 한다");
            Assert.AreNotEqual(ActionKind.Take, button.ShownKind, "전제: 옆을 보면 집기가 아니다");

            // 그 가구를 향해 돌아선 순간: 버튼이 "집기" 가 되고 줄이 함께 뜬다.
            Player.Face(Vector2Int.down);
            yield return WaitForLine(RearrangeId);
            Assert.AreEqual(ActionKind.Take, button.ShownKind, "줄이 떴는데 버튼이 집기가 아니다");
            Assert.AreEqual(s_wakeFront, Player.Offer.Cell, "집기가 놓은 가구의 것이 아니다");
            Notice.Advance(Settings.LineReadSeconds);
            Assert.IsTrue(Guide.HasSeenLine(RearrangeId));
        }

        [UnityTest]
        public IEnumerator RearrangeLine_WalkingAwayPastThePiece_IsNotSaid_StandingBeforeItIs([Values(false, true)] bool isStraightDown)
        {
            // 깬 자리에서 놓고 스틱을 문 쪽 (오른쪽 아래) 이나 아래로 민다. 첫 걸음에는 앞 칸이 아직 그 깔개라 버튼이 잠깐 "집기" 다: 그 사이에 줄이 떠서 걸어 나가는 내내 남았다.
            yield return LoadNight(NightPath.Bed, null, GuideSectionId, GuideJson(FirstDayIds, "\"press\",\"walk\",\"map\""));
            yield return PassNight(NightPath.Bed);
            yield return DismissSummary();
            ActionPadButton button = Object.FindAnyObjectByType<ActionPadButton>();
            yield return PlayModeTestHelpers.WaitUntil(() => button.ShownKind == ActionKind.Place, "놓기 버튼");
            Assert.IsTrue(ActAndRefresh());
            AssertPiece(s_wakeFront, RugId);

            Vector2 start = Player.transform.position;
            bool hasPassedTake = false;

            // 여기부터는 걸어야 한다 ([정지] 로 켰다).
            Time.timeScale = 1f;
            HoldStick(isStraightDown ? Vector2.down : new Vector2(1f, -1f).normalized);
            yield return PlayModeTestHelpers.WaitUntil(
                () =>
                {
                    Notice.Advance(Tick);
                    hasPassedTake |= Player.Offer.Kind == ActionKind.Take;
                    Assert.IsFalse(IsGiven(RearrangeId), "지나가는 동안 다시 집을 수 있다고 한다");
                    return ((Vector2)Player.transform.position - start).magnitude > WalkedPastCells;
                },
                "깔개를 지나 걸어감");
            ReleaseStick();
            Assert.IsTrue(hasPassedTake, "전제: 첫 걸음에 버튼이 잠깐 집기였다");
            Assert.IsTrue(IsWaiting(RearrangeId), "지나간 것으로 줄을 버렸다");
            Assert.IsFalse(Guide.HasSeenLine(RearrangeId), "지나갔을 뿐인데 읽은 것으로 쳤다");

            // 그 앞에 멈춰 서면 뜬다.
            StandFacing(s_wakeCell, s_wakeFront - s_wakeCell);
            yield return WaitForLine(RearrangeId);
            Assert.AreEqual(ActionKind.Take, button.ShownKind, "줄이 떴는데 버튼이 집기가 아니다");
        }

        [UnityTest]
        public IEnumerator RearrangeLine_WaitingForTheButton_DoesNotHoldBackOtherLines()
        {
            // 급한 줄 (틈을 기다리지 않는다) 이 말할 수 없는 채로 서 있어도 뒤의 줄은 제때 나간다. 그리고 그 줄을 막 읽은 틈에도 급한 줄은 돌아선 순간에 뜬다.
            yield return LoadNight(NightPath.Bed, null, GuideSectionId, GuideJson(FirstDayIds, "\"press\",\"walk\",\"map\""));
            yield return PassNight(NightPath.Bed);
            yield return DismissSummary();
            ActionPadButton button = Object.FindAnyObjectByType<ActionPadButton>();
            yield return PlayModeTestHelpers.WaitUntil(() => button.ShownKind == ActionKind.Place, "놓기 버튼");
            Assert.IsTrue(ActAndRefresh());
            AssertPiece(s_wakeFront, RugId);
            yield return AssertLineStaysDown(RearrangeId, "버튼이 집기가 아닌데 다시 집을 수 있다고 한다");

            // 책장을 열었다 닫는다 (고양이는 그 자리, 그 방향이다). 책장의 줄이 뜨고 읽힌다.
            yield return OpenAlmanac();
            yield return CloseAlmanac();
            yield return WaitForLine("almanac");
            Notice.Advance(Settings.LineReadSeconds);
            Assert.IsTrue(Guide.HasSeenLine("almanac"), "말하지 못하는 줄이 뒤의 줄을 붙들었다");
            Notice.Advance(Settings.LineReadSeconds * 10f);
            Assert.IsFalse(Notice.IsVisible, "전제: 앞의 줄이 내려갔다");
            Assert.IsTrue(IsWaiting(RearrangeId), "말하지 못한 줄을 버렸다");
            Assert.AreNotEqual(ActionKind.Take, button.ShownKind, "전제: 창을 닫은 것은 방향을 고른 것이 아니다");

            // 앞 줄의 틈 (LineGapSeconds) 이 남아 있어도 돌아선 순간에 뜬다.
            Player.Face(Vector2Int.right);
            Player.Face(Vector2Int.down);
            for (int i = 0; i < 3; i++)
            {
                yield return null;
                Notice.Advance(Tick);
            }

            Assert.IsTrue(Notice.IsVisible, "돌아섰는데 앞 줄의 틈을 기다린다");
            Assert.AreEqual(Text(TextKeys.GuideLine(RearrangeId)), Notice.Text);
            Assert.AreEqual(ActionKind.Take, button.ShownKind, "줄이 떴는데 버튼이 집기가 아니다");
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

        // 깬 자리의 앞 칸에 깔개가 놓인 채로 그 길의 밤을 맞을 자리에서 둘째 날을 연다 (선물은 이미 받았다).
        private IEnumerator LoadLaterNight(NightPath path, string bag)
        {
            string room = PlayModeTestHelpers.DecorJson(0, PlayModeTestHelpers.PieceJson(RugId, s_wakeFront.x, s_wakeFront.y));
            return path == NightPath.Bed
                ? LoadWild(true, HomeId, s_wakeCell, GiftDay, Morning, bag, PlayModeTestHelpers.DecorSectionId, room)
                : LoadWild(
                    true, FarmId, path == NightPath.Forced ? s_farmSpot : s_farmDoorSpot, GiftDay, Morning, bag, PlayModeTestHelpers.DecorSectionId, room);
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

        // 동작 버튼을 한 번 누른 프레임과 같다: 게임에서는 누른 일을 하고 그 프레임의 끝에 제안을 다시 고른다 (PlayerController.Update).
        // 동기로만 누르면 (Act) 다음 프레임의 안내가 누르기 전의 제안을 본다: 집은 직후에도 "집기" 가 남아 있다.
        private bool ActAndRefresh()
        {
            bool isDone = Act();
            Player.PickOffer();
            return isDone;
        }

        // 그 줄이 한동안 뜨지 않는다. 틈을 기다리지 않는 줄은 뜰 것이면 몇 프레임 안에 뜬다.
        private IEnumerator AssertLineStaysDown(string id, string message)
        {
            string text = Text(TextKeys.GuideLine(id));
            for (int i = 0; i < MorningFrames; i++)
            {
                yield return null;
                Notice.Advance(Tick);
                Assert.IsFalse(Notice.IsVisible && Notice.Text == text, message);

                // 다른 안내가 판을 차지해 가려진 것과 가른다: 맡기지도 않아야 한다.
                Assert.IsFalse(IsGiven(id), message + " (맡겼다)");
            }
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
            return ReadQueue().IsWanted(RowOf(id));
        }

        // 그 줄을 판에 맡겼다 (다른 안내에 가려 아직 뜨지 못했어도).
        private static bool IsGiven(string id)
        {
            return ReadQueue().Given == RowOf(id);
        }

        private static GuideLineQueue ReadQueue()
        {
            var field = typeof(GuideLines).GetField("_queue", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.IsNotNull(field);
            return (GuideLineQueue)field.GetValue(Lines);
        }

        private static int RowOf(string id)
        {
            for (int i = 0; i < Settings.LineCount; i++)
            {
                if (Settings.GetGuideLine(i).Id == id)
                {
                    return i;
                }
            }

            Assert.Fail("표에 없는 줄이다: " + id);
            return GuideLineQueue.NoRow;
        }

        private static string Text(string key)
        {
            return GameText.Get(GameText.CurrentTable(), key);
        }
    }
}
