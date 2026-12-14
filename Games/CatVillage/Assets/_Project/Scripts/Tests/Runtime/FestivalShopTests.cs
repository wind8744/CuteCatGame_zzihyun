using System;
using System.Collections;
using System.Globalization;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.UI;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 축제 가게를 Game 씬에서 확인한다: 표가 줄고 그 축제의 가구가 가방에 들어온다. 표가 모자라면 "Not enough tickets", 가방이 차면 "Bag is full" 이고
    /// 그때는 표도 가방도 그대로다. 창이 닫혀 있거나 축제가 끝났으면 사지 못한다. 창을 띄운 채 날이 바뀌어도 예외 없이 지나간다.
    /// 시계는 멈춰 있고 부스 앞에서 시작한다. 가드를 밟는 테스트는 요청을 버스로 직접 낸다 (꺼진 버튼으로는 닿지 않는 길).
    /// </summary>
    public sealed class FestivalShopTests : SceneTestBase
    {
        private const string CarrotItemId = "Carrot";
        private const string CatnipItemId = "Catnip";
        private const string RadishItemId = "Radish";
        private const string CabbageItemId = "Cabbage";
        private const string TulipVaseItemId = "TulipVase";
        private const string FlowerArchItemId = "FlowerArch";
        private const string ShellChimeItemId = "ShellChime";
        private const string FishFlagItemId = "FishFlag";
        private const string LeafLampItemId = "LeafLamp";
        private const string SnowCatItemId = "SnowCat";
        private const int NoSelectedIndex = -1;

        private const string SummerTitle = "Fish Fair";
        private const string AutumnTitle = "Acorn Fair";
        private const string WinterTitle = "Snow Feast";
        private const string EmptyHint = "Nothing to enter";

        // 판을 비우는 긴 걸음과, 떠 있는 안내 하나를 넘기는 걸음 (초). 안내의 수명(1.5초)보다 길다.
        private const float ClearSeconds = 60f;
        private const float ExpireSeconds = 2f;

        // 가게의 줄과 값.
        private const int CheapRow = 0;
        private const int DearRow = 1;
        private const int PrizeRowCount = 2;
        private const int CheapCost = 8;
        private const int DearCost = 16;

        // 표.
        private const int PlentyOfTickets = 20;
        private const int TooFewTickets = 7;
        private const int MaxTickets = 99;
        private const int FirstTickets = 12;

        // 봄 가방의 수.
        private const int CarrotCount = 3;

        // 고른 채 둔 빈 칸.
        private const int EmptySelectedSlot = 4;

        // 여름 축제의 출품 칸의 수 (봄은 여섯이라 봄의 끝 칸이 여름의 목록 밖이다).
        private const int SummerEntryCount = 5;

        [UnityTest]
        public IEnumerator Buy_CheapPrize_SpendsEightAndAddsFurniture()
        {
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, ToolBag(), Tickets(PlentyOfTickets));
            yield return OpenFestival();
            ClearNotice();

            ClickPrize(CheapRow);

            AssertTickets(PlentyOfTickets - CheapCost);
            Assert.AreEqual(1, Bag.CountOf(TulipVaseItemId), "산 가구가 가방에 없다");
            Assert.IsTrue(Notice.IsVisible, "샀는데 안내가 뜨지 않았다");
            Assert.AreEqual(BoughtText, Notice.Text, "산 뒤의 안내");
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Buy_DearPrize_SpendsSixteen()
        {
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, ToolBag(), Tickets(PlentyOfTickets));
            yield return OpenFestival();

            ClickPrize(DearRow);

            AssertTickets(PlentyOfTickets - DearCost);
            Assert.AreEqual(1, Bag.CountOf(FlowerArchItemId), "산 가구가 가방에 없다");
            Assert.AreEqual(0, Bag.CountOf(TulipVaseItemId), "누르지 않은 줄의 가구가 들어왔다");

            // 남은 표 4 는 싼 것의 값보다도 적다.
            AssertPrizesEnabled(false, false, "비싼 것을 산 뒤");
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Buy_SamePrizeTwice_StacksInBag()
        {
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, ToolBag(), Tickets(PlentyOfTickets));
            yield return OpenFestival();

            ClickPrize(CheapRow);
            yield return null;
            ClickPrize(CheapRow);

            // 여러 번 살 수 있고 같은 가구는 한 칸에 쌓인다.
            AssertTickets(PlentyOfTickets - CheapCost - CheapCost);
            Assert.AreEqual(2, Bag.CountOf(TulipVaseItemId), "두 번 산 가구의 수");
            Assert.AreEqual(1, SlotsHolding(TulipVaseItemId), "같은 가구가 한 칸에 쌓이지 않았다");
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Open_WithTooFewTickets_DisablesBuyButtons()
        {
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, ToolBag(), Tickets(TooFewTickets));
            yield return OpenFestival();
            AssertPrizesEnabled(false, false, "표 7");
            yield return CloseFestival();

            // 값과 꼭 같은 표면 살 수 있다.
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, ToolBag(), Tickets(CheapCost));
            yield return OpenFestival();
            AssertPrizesEnabled(true, false, "표 8");
            yield return CloseFestival();

            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, ToolBag(), Tickets(DearCost));
            yield return OpenFestival();
            AssertPrizesEnabled(true, true, "표 16");
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Buy_RequestWithTooFewTickets_ShowsNotEnoughTickets()
        {
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, ToolBag(), Tickets(TooFewTickets));
            yield return OpenFestival();
            ClearNotice();
            string[] snapshot = SnapshotBag();

            // 꺼진 Buy 는 손으로는 눌리지 않는다. 버스로 직접 낸다.
            RequestPrize(CheapRow);

            Assert.IsTrue(Notice.IsVisible, "표가 모자란데 안내가 뜨지 않았다");
            Assert.AreEqual(NoTicketsText, Notice.Text, "표가 모자랄 때의 안내");
            AssertTickets(TooFewTickets);
            AssertBagUnchanged(snapshot, "표가 모자란 구매가 가방을 바꿨다");
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Buy_TwiceInOneFrameWithTicketsForOne_BuysOnce()
        {
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, ToolBag(), Tickets(CheapCost));
            yield return OpenFestival();
            ClearNotice();

            // 프레임을 넘기지 않는다. 둘째 요청은 첫 구매가 줄인 표를 본다.
            RequestPrize(CheapRow);
            RequestPrize(CheapRow);

            Assert.AreEqual(1, Bag.CountOf(TulipVaseItemId), "표 하나치로 가구를 둘 샀다");
            AssertTickets(0);
            Assert.IsTrue(Notice.IsVisible, "둘째 요청의 안내가 뜨지 않았다");
            Assert.AreEqual(NoTicketsText, Notice.Text, "마지막 안내");
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Buy_WithFullBag_ShowsBagIsFullAndKeepsTickets()
        {
            yield return LoadOpenFair(
                PlayModeTestHelpers.SpringFairDay, PlayModeTestHelpers.FullBagJson(NoSelectedIndex), Tickets(PlentyOfTickets));
            yield return OpenFestival();
            ClearNotice();
            string[] snapshot = SnapshotBag();
            Assert.IsTrue(FestivalWindow.IsPrizeEnabled(CheapRow), "전제: 표가 넉넉해 Buy 가 켜져 있다");

            ClickPrize(CheapRow);

            Assert.IsTrue(Notice.IsVisible, "가방이 찼는데 안내가 뜨지 않았다");
            Assert.AreEqual(BagFullNoticeText, Notice.Text, "가방이 찼을 때의 안내");
            AssertTickets(PlentyOfTickets);
            AssertBagUnchanged(snapshot, "가방이 찬 구매가 가방을 바꿨다");
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Buy_WithFullBagButSameStack_Succeeds()
        {
            // 열두 칸이 다 차 있고 그 하나가 같은 가구의 묶음이다.
            string bag = PlayModeTestHelpers.FullBagJson(NoSelectedIndex, PlayModeTestHelpers.SlotJson(TulipVaseItemId, 1));
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, bag, Tickets(PlentyOfTickets));
            for (int i = 0; i < Bag.SlotCount; i++)
            {
                Assert.Greater(Bag.GetCount(i), 0, "전제: 빈 칸이 없다: " + i.ToString(CultureInfo.InvariantCulture));
            }

            yield return OpenFestival();

            ClickPrize(CheapRow);

            Assert.AreEqual(2, Bag.CountOf(TulipVaseItemId), "같은 묶음에 쌓이지 않았다");
            Assert.AreEqual(1, SlotsHolding(TulipVaseItemId), "같은 가구가 다른 칸에 들어갔다");
            AssertTickets(PlentyOfTickets - CheapCost);
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Buy_WithEmptySelectedSlot_DropsSelection()
        {
            // 빈 칸 4 를 골라 둔 채다.
            string bag = PlayModeTestHelpers.InventoryJson(EmptySelectedSlot, PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, 1));
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, bag, Tickets(PlentyOfTickets));
            Assert.AreEqual(EmptySelectedSlot, Bag.SelectedIndex, "전제: 빈 칸을 골라 두었다");
            Assert.AreEqual(0, Bag.GetCount(EmptySelectedSlot), "전제: 고른 칸이 비어 있다");
            yield return OpenFestival();

            ClickPrize(CheapRow);

            // 고른 빈 칸에 가구가 들어와 다음 탭이 그것을 놓지 않게 선택을 푼다.
            Assert.AreEqual(NoSelectedIndex, Bag.SelectedIndex, "빈 칸의 선택이 풀리지 않았다");
            Assert.AreEqual(1, Bag.CountOf(TulipVaseItemId), "산 가구가 가방에 없다");
            AssertTickets(PlentyOfTickets - CheapCost);
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Buy_OutOfRangeRow_IsIgnored()
        {
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, ToolBag(), Tickets(PlentyOfTickets));
            yield return OpenFestival();
            ClearNotice();
            string[] snapshot = SnapshotBag();

            RequestPrize(-1);
            RequestPrize(PrizeRowCount);

            AssertTickets(PlentyOfTickets);
            AssertBagUnchanged(snapshot, "범위 밖의 줄의 구매가 가방을 바꿨다");
            Assert.IsFalse(Notice.IsVisible, "범위 밖의 줄의 구매에 안내가 떴다: " + Notice.Text);
            LogAssert.NoUnexpectedReceived();
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Buy_AfterForcedClose_ShowsFairIsOver()
        {
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, ToolBag(), Tickets(PlentyOfTickets));
            yield return OpenFestival();
            ClearNotice();
            string[] snapshot = SnapshotBag();

            // 실제 플레이에서는 창이 뜬 동안 시계가 멎는다. 시계를 닫는 시간으로 직접 넘긴다.
            Cycle.SetTime(PlayModeTestHelpers.SpringFairDay, PlayModeTestHelpers.FairCloseMinute);
            Assert.IsTrue(FestivalWindow.IsOpen, "전제: 시계를 넘겨도 창이 떠 있다");
            RequestPrize(CheapRow);

            Assert.IsTrue(Notice.IsVisible, "끝난 축제에서 샀는데 안내가 뜨지 않았다");
            Assert.AreEqual(FairOverText, Notice.Text, "끝난 축제에서 샀을 때의 안내");
            AssertTickets(PlentyOfTickets);
            AssertBagUnchanged(snapshot, "끝난 축제의 구매가 가방을 바꿨다");
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Buy_AfterEntering_UsesNewTickets()
        {
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, SpringBag(), null);
            yield return OpenFestival();
            AssertPrizesEnabled(false, false, "표 0");

            // Carrot 은 날 20 에 1등이다 (+12).
            ClickEntry(EntryOf(Season.Spring, CarrotItemId));
            ClickEnter();

            AssertTickets(FirstTickets);
            AssertPrizesEnabled(true, false, "출품해 표 12 를 받은 뒤");

            ClickPrize(CheapRow);

            AssertTickets(FirstTickets - CheapCost);
            Assert.AreEqual(1, Bag.CountOf(TulipVaseItemId), "받은 표로 산 가구가 가방에 없다");
            AssertPrizesEnabled(false, false, "싼 것을 산 뒤");
            Assert.IsTrue(FestivalWindow.IsShowingResults, "구매가 결과를 가렸다");
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Buy_InEachSeason_SellsThatSeasonsPair()
        {
            int[] days =
            {
                PlayModeTestHelpers.SummerFairDay, PlayModeTestHelpers.AutumnFairDay, PlayModeTestHelpers.WinterFairDay,
            };
            string[] titles = { SummerTitle, AutumnTitle, WinterTitle };
            string[] dearItemIds = { FishFlagItemId, LeafLampItemId, SnowCatItemId };
            yield return LoadOpenFair(days[0], ToolBag(), Tickets(MaxTickets));

            for (int i = 0; i < days.Length; i++)
            {
                // 창을 닫은 뒤에 날을 바꾼다.
                if (i > 0)
                {
                    Cycle.SetTime(days[i], PlayModeTestHelpers.FairOpenMinute);
                }

                yield return OpenFestival();
                Assert.AreEqual(titles[i], FestivalWindow.TitleText, "축제의 제목");

                ClickPrize(DearRow);

                Assert.AreEqual(1, Bag.CountOf(dearItemIds[i]), "그 축제의 비싼 가구: " + dearItemIds[i]);
                yield return CloseFestival();
            }

            // 다른 축제의 가구는 섞여 들어오지 않았다.
            for (int i = 0; i < dearItemIds.Length; i++)
            {
                Assert.AreEqual(1, Bag.CountOf(dearItemIds[i]), "축제 셋을 돈 뒤의 가구: " + dearItemIds[i]);
            }

            Assert.AreEqual(0, Bag.CountOf(FlowerArchItemId), "가지 않은 봄 축제의 가구가 들어왔다");
            Assert.AreEqual(MaxTickets - DearCost * days.Length, Festival.Tickets, "축제 셋에서 비싼 것을 하나씩 산 뒤의 표");
        }

        [UnityTest]
        public IEnumerator Buy_FestivalFurniture_ShowsNoNewEntryNotice()
        {
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, ToolBag(), Tickets(PlentyOfTickets));
            yield return OpenFestival();
            ClearNotice();

            ClickPrize(CheapRow);

            Assert.IsTrue(Notice.IsVisible, "샀는데 안내가 뜨지 않았다");
            Assert.AreEqual(BoughtText, Notice.Text, "산 뒤의 안내");

            // 축제 가구는 도감의 칸이 아니다. 기다리던 새 항목의 안내가 있으면 떠 있던 안내가 내려간 뒤 이어서 뜬다.
            Notice.Advance(ExpireSeconds);
            bool isNewEntryShown = Notice.IsVisible
                && Notice.Text.StartsWith(PlayModeTestHelpers.NewEntryPrefix, StringComparison.Ordinal);
            Assert.IsFalse(isNewEntryShown, "축제 가구에 새 항목의 안내가 떴다: " + Notice.Text);
            Assert.IsFalse(Notice.IsVisible, "산 뒤의 안내가 내려간 뒤 다른 안내가 이어졌다: " + Notice.Text);
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Buy_WhileWindowClosed_IsIgnored()
        {
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, ToolBag(), Tickets(PlentyOfTickets));
            ClearNotice();
            string[] snapshot = SnapshotBag();
            Assert.AreEqual(FestivalPhase.Open, Festival.Phase, "전제: 축제가 열려 있다");
            Assert.IsFalse(FestivalWindow.IsOpen, "전제: 창을 열지 않았다");

            RequestPrize(CheapRow);

            Assert.AreEqual(PlentyOfTickets, Festival.Tickets, "닫힌 창의 구매가 표를 썼다");
            AssertBagUnchanged(snapshot, "닫힌 창의 구매가 가방을 바꿨다");
            Assert.IsFalse(Notice.IsVisible, "닫힌 창의 구매에 안내가 떴다: " + Notice.Text);

            yield return OpenFestival();
            AssertTickets(PlentyOfTickets);
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator EnterAndBuy_AfterDayChangeWithStalePick_DropPickWithoutError()
        {
            // Cabbage 는 봄의 끝 칸이다. 여름의 목록은 다섯이라 그 번호가 밖이다.
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, BagOf(CabbageItemId), Tickets(PlentyOfTickets));
            int cabbageEntry = EntryOf(Season.Spring, CabbageItemId);
            Assert.AreEqual(SummerEntryCount, cabbageEntry, "전제: Cabbage 의 칸이 여름의 목록의 밖이다");
            Assert.AreEqual(
                SummerEntryCount, FestivalData.GetFestival(Season.Summer).EntryCount, "전제: 여름의 출품 목록은 다섯이다");
            yield return OpenFestival();
            ClickEntry(cabbageEntry);
            Assert.AreEqual(cabbageEntry, FestivalWindow.SelectedEntry, "전제: Cabbage 의 칸을 골랐다");
            string[] snapshot = SnapshotBag();

            // 첫 바퀴: 창을 띄운 채 여름 축제 날로 넘기고 출품한다. 낡은 고름을 버리지 않으면 목록 밖의 칸을 읽다가 던진다.
            Cycle.SetTime(PlayModeTestHelpers.SummerFairDay, PlayModeTestHelpers.FairOpenMinute);
            Assert.IsTrue(FestivalWindow.IsOpen, "전제: 날을 넘겨도 창이 떠 있다");
            Assert.AreEqual(FestivalPhase.Open, Festival.Phase, "전제: 날을 넘겨도 축제가 열려 있다");
            RequestEnter();

            AssertBagUnchanged(snapshot, "낡은 고름의 출품이 가방을 바꿨다");
            Assert.AreEqual(PlentyOfTickets, Festival.Tickets, "낡은 고름의 출품이 표를 바꿨다");
            Assert.IsFalse(Festival.HasEnteredToday, "낡은 고름의 출품이 적혔다");
            LogAssert.NoUnexpectedReceived();

            // 둘째 바퀴: 같은 준비에서 이번에는 산다. 창이 여름 축제로 다시 채워지고 낡은 고름이 버려진다.
            yield return CloseFestival();
            Cycle.SetTime(PlayModeTestHelpers.SpringFairDay, PlayModeTestHelpers.FairOpenMinute);
            yield return OpenFestival();
            ClickEntry(cabbageEntry);
            Assert.AreEqual(cabbageEntry, FestivalWindow.SelectedEntry, "전제: 다시 Cabbage 의 칸을 골랐다");
            Cycle.SetTime(PlayModeTestHelpers.SummerFairDay, PlayModeTestHelpers.FairOpenMinute);
            RequestPrize(CheapRow);

            Assert.AreEqual(1, Bag.CountOf(ShellChimeItemId), "여름 축제의 싼 가구가 가방에 없다");
            Assert.AreEqual(0, Bag.CountOf(TulipVaseItemId), "봄 축제의 가구가 들어왔다");
            AssertTickets(PlentyOfTickets - CheapCost);
            Assert.AreEqual(SummerTitle, FestivalWindow.TitleText, "다시 채운 창의 제목");
            Assert.AreEqual(SummerEntryCount, FestivalWindow.EntryCount, "다시 채운 창의 출품 칸의 수");
            Assert.AreEqual(FestivalPanel.NoSelection, FestivalWindow.SelectedEntry, "꺼진 여섯째 칸이 고른 칸으로 남았다");
            Assert.IsFalse(FestivalWindow.IsEnterEnabled, "낡은 고름에 Enter 가 켜져 있다");
            Assert.AreEqual(EmptyHint, FestivalWindow.HintText, "낼 것이 없는 여름 축제의 힌트");
            LogAssert.NoUnexpectedReceived();
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Buy_AfterDayChangeWithOutOfRangePick_ClearsSelection()
        {
            // 출품을 거치지 않고 곧바로 산다. 낡은 고름을 버리는 것이 창을 다시 채우는 쪽 하나뿐인 길이다.
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, BagOf(CabbageItemId), Tickets(PlentyOfTickets));
            int cabbageEntry = EntryOf(Season.Spring, CabbageItemId);
            Assert.AreEqual(
                cabbageEntry, FestivalData.GetFestival(Season.Summer).EntryCount, "전제: Cabbage 의 칸이 여름의 목록의 바로 밖이다");
            yield return OpenFestival();
            ClickEntry(cabbageEntry);
            Assert.AreEqual(cabbageEntry, FestivalWindow.SelectedEntry, "전제: Cabbage 의 칸을 골랐다");

            Cycle.SetTime(PlayModeTestHelpers.SummerFairDay, PlayModeTestHelpers.FairOpenMinute);
            AssertStillOpenOnSummerFair();
            RequestPrize(CheapRow);

            Assert.AreEqual(1, Bag.CountOf(ShellChimeItemId), "전제: 여름 축제의 싼 가구를 샀다 (창이 다시 채워졌다)");
            Assert.AreEqual(FestivalPanel.NoSelection, FestivalWindow.SelectedEntry, "목록 밖의 낡은 고름이 고른 칸으로 남았다");
            Assert.IsFalse(FestivalWindow.IsEnterEnabled, "목록 밖의 낡은 고름에 Enter 가 켜져 있다");
            LogAssert.NoUnexpectedReceived();
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Buy_AfterDayChangeWithPickOfMissingItem_ClearsSelection()
        {
            // Carrot 의 칸은 여름의 목록 안이다 (그 번호가 Carp). 번호는 맞지만 가방에 Carp 이 없다.
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, BagOf(CarrotItemId), Tickets(PlentyOfTickets));
            int carrotEntry = EntryOf(Season.Spring, CarrotItemId);
            Assert.AreEqual(
                carrotEntry, EntryOf(Season.Summer, PlayModeTestHelpers.CarpItemId), "전제: 봄의 Carrot 과 여름의 Carp 이 같은 칸이다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.CarpItemId), "전제: 가방에 Carp 이 없다");
            yield return OpenFestival();
            ClickEntry(carrotEntry);
            Assert.AreEqual(carrotEntry, FestivalWindow.SelectedEntry, "전제: Carrot 의 칸을 골랐다");

            Cycle.SetTime(PlayModeTestHelpers.SummerFairDay, PlayModeTestHelpers.FairOpenMinute);
            AssertStillOpenOnSummerFair();
            RequestPrize(CheapRow);

            Assert.AreEqual(1, Bag.CountOf(ShellChimeItemId), "전제: 여름 축제의 싼 가구를 샀다 (창이 다시 채워졌다)");
            Assert.AreEqual(FestivalPanel.NoSelection, FestivalWindow.SelectedEntry, "가방에 없는 것의 칸이 고른 칸으로 남았다");
            Assert.IsFalse(FestivalWindow.IsEnterEnabled, "가방에 없는 것을 고른 채 Enter 가 켜져 있다");
            Assert.AreEqual(EmptyHint, FestivalWindow.HintText, "낼 것이 없는 여름 축제의 힌트");
            LogAssert.NoUnexpectedReceived();
            yield return CloseFestival();
        }

        // 표만 든 "festival" 섹션 (출품한 적 없음).
        private static string Tickets(int tickets)
        {
            return PlayModeTestHelpers.FestivalJson(tickets, 0, 0);
        }

        // 도구뿐인 가방. 고른 칸이 없다.
        private static string ToolBag()
        {
            return PlayModeTestHelpers.InventoryJson(NoSelectedIndex, PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, 1));
        }

        // 도구와 그 물건 하나. 고른 칸이 없다.
        private static string BagOf(string itemId)
        {
            return PlayModeTestHelpers.InventoryJson(
                NoSelectedIndex, PlayModeTestHelpers.SlotJson(itemId, 1), PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, 1));
        }

        // 봄 가방: Carrot 3, Catnip 2, Radish 1, FishingRod 1 (M11 S6: 출품할 수 없는 도구 칸. 호미 대신 낚싯대). 고른 칸이 없다.
        private static string SpringBag()
        {
            return PlayModeTestHelpers.InventoryJson(
                NoSelectedIndex,
                PlayModeTestHelpers.SlotJson(CarrotItemId, CarrotCount),
                PlayModeTestHelpers.SlotJson(CatnipItemId, 2),
                PlayModeTestHelpers.SlotJson(RadishItemId, 1),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, 1));
        }

        // [정지] 로 그 축제 날의 여는 분에 부스 앞에서 띄운다.
        private IEnumerator LoadOpenFair(int day, string inventoryJson, string festivalJson)
        {
            yield return LoadFestivalAtBooth(true, day, PlayModeTestHelpers.FairOpenMinute, inventoryJson, festivalJson);
        }

        // 설정에서 그 계절의 축제의 출품 목록 가운데 그 물건의 칸. 없으면 실패한다.
        private int EntryOf(Season season, string itemId)
        {
            FestivalDefinition festival = FestivalData.GetFestival(season);
            Assert.IsNotNull(festival, "설정에 그 계절의 축제가 없다: " + season);
            for (int i = 0; i < festival.EntryCount; i++)
            {
                if (festival.GetEntry(i).Id == itemId)
                {
                    return i;
                }
            }

            Assert.Fail("그 축제의 출품 목록에 없다: " + season + " " + itemId);
            return FestivalPanel.NoSelection;
        }

        // 창을 띄운 채 여름 축제 날로 넘긴 뒤: 창이 그대로 떠 있고 축제가 열려 있고 아직 출품하지 않았다.
        private void AssertStillOpenOnSummerFair()
        {
            Assert.AreEqual(PlayModeTestHelpers.SummerFairDay, Cycle.Day, "전제: 여름 축제의 날이다");
            Assert.IsTrue(FestivalWindow.IsOpen, "전제: 날을 넘겨도 창이 떠 있다");
            Assert.AreEqual(FestivalPhase.Open, Festival.Phase, "전제: 날을 넘겨도 축제가 열려 있다");
            Assert.IsFalse(Festival.HasEnteredToday, "전제: 여름 축제에 아직 출품하지 않았다");
        }

        // 그 아이템이 든 칸의 수.
        private int SlotsHolding(string itemId)
        {
            int count = 0;
            for (int i = 0; i < Bag.SlotCount; i++)
            {
                if (Bag.GetItemId(i) == itemId && Bag.GetCount(i) > 0)
                {
                    count++;
                }
            }

            return count;
        }

        // 가게의 두 줄의 Buy 가 켜져 있는가.
        private void AssertPrizesEnabled(bool cheap, bool dear, string when)
        {
            Assert.AreEqual(cheap, FestivalWindow.IsPrizeEnabled(CheapRow), when + ": 싼 줄의 Buy");
            Assert.AreEqual(dear, FestivalWindow.IsPrizeEnabled(DearRow), when + ": 비싼 줄의 Buy");
        }

        // 주인의 표와 창의 머리의 글자가 같다.
        private void AssertTickets(int tickets)
        {
            Assert.AreEqual(tickets, Festival.Tickets, "가진 표");
            Assert.AreEqual(tickets.ToString(CultureInfo.InvariantCulture), FestivalWindow.TicketsText, "창의 표");
        }

        private void ClearNotice()
        {
            Notice.Advance(ClearSeconds);
            Assert.IsFalse(Notice.IsVisible, "전제: 안내가 떠 있지 않다");
        }
    }
}
