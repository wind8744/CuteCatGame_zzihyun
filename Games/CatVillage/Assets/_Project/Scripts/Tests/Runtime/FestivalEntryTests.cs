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
    /// 품평회의 출품을 Game 씬에서 확인한다: 고른 것 하나만 가방에서 줄고, 점수는 그 물건의 파는 값이고, 등수와 표는 날짜에서 나온 경쟁자의 점수로 정해진다.
    /// 하루에 한 번이고, 창이 닫혀 있거나 축제가 끝났거나 오늘 이미 출품했으면 아무것도 바뀌지 않는다.
    /// 시계는 멈춰 있고 부스 앞에서 시작한다. 가드를 밟는 테스트는 요청을 버스로 직접 낸다 (꺼진 버튼으로는 닿지 않는 길).
    /// </summary>
    public sealed class FestivalEntryTests : SceneTestBase
    {
        private const string CarrotItemId = "Carrot";
        private const string CatnipItemId = "Catnip";
        private const string RadishItemId = "Radish";
        private const int NoSelectedIndex = -1;

        // 판을 비우는 긴 걸음 (초).
        private const float ClearSeconds = 60f;

        // 등수의 표.
        private const int FirstTickets = 12;
        private const int SecondTickets = 9;
        private const int ThirdTickets = 7;
        private const int FourthTickets = 5;
        private const int ThirdRank = 3;
        private const string FirstReward = "+12";
        private const string SecondReward = "+9";
        private const string ThirdReward = "+7";
        private const string FourthReward = "+5";
        private const int ResultRowCount = 4;

        // 표의 상한과, 1등의 표를 더하면 상한을 넘는 수.
        private const int MaxTickets = 99;
        private const int NearMaxTickets = 95;

        // 봄 가방의 수와 칸.
        private const int CarrotCount = 3;
        private const int CatnipCount = 2;
        private const int RadishSlot = 2;
        private const int CarrotScore = 60;

        // 여름 축제에서 이미 메기를 낸 장부 (날 48, 9점).
        private const int CatfishScore = 9;

        [UnityTest]
        public IEnumerator Enter_CarrotOnSpringFair_TiesMochiAndTakesFirst()
        {
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, SpringBag(), null);
            yield return OpenFestival();

            Enter(Season.Spring, CarrotItemId);

            // 모찌와 같은 60점이다. 동점은 내 편이다.
            AssertResults("You 60", "Mochi 60", "Kkami 52", "Nabi 33");
            AssertReward(0, FirstReward);
            AssertTickets(FirstTickets);
            Assert.IsTrue(Festival.HasEnteredToday, "출품했는데 오늘 출품한 것으로 적히지 않았다");
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Enter_PublishesFestivalJudgedOnce_NotOnReopen()
        {
            // M10e S3: 등수가 나온 그 순간에 하나. 창을 다시 열어 결과가 다시 보여도, 같은 날 다시 눌러도 나지 않는다.
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, SpringBag(), null);
            yield return OpenFestival();
            using (var judged = new EventLog<FestivalJudged>())
            {
                Enter(Season.Spring, RadishItemId);

                Assert.AreEqual(1, judged.Count, "등수가 나온 수");
                Assert.AreEqual(ThirdRank, judged.Last.Rank, "무는 셋째다");
                Assert.AreEqual(ResultRowCount, judged.Last.EntrantCount, "겨룬 수");
                Assert.AreEqual(ThirdTickets, judged.Last.Tickets, "받은 표");

                ClickEnter();
                yield return CloseFestival();
                yield return OpenFestival();
                Assert.IsTrue(FestivalWindow.IsShowingResults, "전제: 다시 연 창에 결과가 보인다");
                Assert.AreEqual(1, judged.Count, "다시 열었는데 또 났다");
                yield return CloseFestival();
            }
        }

        [UnityTest]
        public IEnumerator Enter_RadishOnSpringFair_TakesThird()
        {
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, SpringBag(), null);
            yield return OpenFestival();

            Enter(Season.Spring, RadishItemId);

            AssertResults("Mochi 60", "Kkami 52", "You 35", "Nabi 33");
            AssertReward(2, ThirdReward);
            AssertTickets(ThirdTickets);
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Enter_CatnipOnSpringFair_TakesFourthWithFiveTickets()
        {
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, SpringBag(), null);
            yield return OpenFestival();

            Enter(Season.Spring, CatnipItemId);

            // 꼴찌도 참가의 표를 받는다.
            AssertResults("Mochi 60", "Kkami 52", "Nabi 33", "You 25");
            AssertReward(3, FourthReward);
            AssertTickets(FourthTickets);
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Enter_BerryOnAutumnFair_TakesSecond()
        {
            yield return LoadOpenFair(PlayModeTestHelpers.AutumnFairDay, BagOf(PlayModeTestHelpers.BerryItemId), null);
            yield return OpenFestival();

            Enter(Season.Autumn, PlayModeTestHelpers.BerryItemId);

            AssertResults("Nabi 16", "You 15", "Kkami 14", "Mochi 8");
            AssertReward(1, SecondReward);
            AssertTickets(SecondTickets);
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Enter_PuddingOnWinterFair_TakesFirst()
        {
            yield return LoadOpenFair(PlayModeTestHelpers.WinterFairDay, BagOf(PlayModeTestHelpers.PuddingItemId), null);
            yield return OpenFestival();

            Enter(Season.Winter, PlayModeTestHelpers.PuddingItemId);

            AssertResults("You 165", "Mochi 146", "Nabi 108", "Kkami 75");
            AssertReward(0, FirstReward);
            AssertTickets(FirstTickets);
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Enter_MinnowOnSummerFair_TiesMochiAndTakesThird()
        {
            yield return LoadOpenFair(PlayModeTestHelpers.SummerFairDay, BagOf(PlayModeTestHelpers.MinnowItemId), null);
            yield return OpenFestival();

            Enter(Season.Summer, PlayModeTestHelpers.MinnowItemId);

            // 모찌와 같은 3점이다. 동점은 내 편이라 모찌의 위다.
            AssertResults("Nabi 6", "Kkami 6", "You 3", "Mochi 3");
            AssertReward(2, ThirdReward);
            AssertTickets(ThirdTickets);
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Enter_MushroomOnSecondAutumnFair_LosesToNabi()
        {
            yield return LoadOpenFair(
                PlayModeTestHelpers.SecondAutumnFairDay, BagOf(PlayModeTestHelpers.MushroomItemId), null);
            yield return OpenFestival();

            Enter(Season.Autumn, PlayModeTestHelpers.MushroomItemId);

            // 가장 좋은 것으로도 지는 날이다 (경쟁자의 점수는 날마다 다르다).
            AssertResults("Nabi 19", "You 18", "Kkami 8", "Mochi 7");
            AssertReward(1, SecondReward);
            AssertTickets(SecondTickets);
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Enter_OneOfStack_ConsumesExactlyOne()
        {
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, SpringBag(), null);
            yield return OpenFestival();
            string[] before = SnapshotBag();
            Assert.AreEqual(CarrotItemId, Bag.GetItemId(0), "전제: 칸 0 에 Carrot");
            Assert.AreEqual(CarrotCount, Bag.GetCount(0), "전제: 칸 0 에 Carrot 셋");

            Enter(Season.Spring, CarrotItemId);

            Assert.AreEqual(CarrotCount - 1, Bag.GetCount(0), "출품한 칸에서 하나만 줄어야 한다");
            Assert.AreEqual(CarrotCount - 1, Bag.CountOf(CarrotItemId), "출품한 Carrot 이 하나만 줄어야 한다");

            // 줄어든 칸 0 을 뺀 나머지는 그대로다 (다른 칸과, 끝에 적힌 고른 칸).
            string[] after = SnapshotBag();
            Assert.AreEqual(before.Length, after.Length, "가방의 칸 수");
            for (int i = 1; i < before.Length; i++)
            {
                Assert.AreEqual(before[i], after[i], "출품이 Carrot 하나 말고 다른 것을 바꿨다: " + i.ToString(CultureInfo.InvariantCulture));
            }

            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Enter_LastOfSelectedSlot_KeepsSelectionOnEmptySlot()
        {
            // 핫바에서 Radish 하나뿐인 칸 2 를 골라 둔 채다.
            string bag = PlayModeTestHelpers.InventoryJson(
                RadishSlot,
                PlayModeTestHelpers.SlotJson(CarrotItemId, CarrotCount),
                PlayModeTestHelpers.SlotJson(CatnipItemId, CatnipCount),
                PlayModeTestHelpers.SlotJson(RadishItemId, 1),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, 1));
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, bag, null);
            Assert.AreEqual(RadishSlot, Bag.SelectedIndex, "전제: Radish 의 칸을 골라 두었다");
            yield return OpenFestival();

            Enter(Season.Spring, RadishItemId);

            Assert.AreEqual(0, Bag.GetCount(RadishSlot), "출품한 칸이 비지 않았다");
            Assert.AreEqual(0, Bag.CountOf(RadishItemId), "출품한 Radish 가 가방에 남아 있다");
            Assert.AreEqual(RadishSlot, Bag.SelectedIndex, "출품이 고른 칸을 바꿨다 (빈 칸에 남는다)");
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Enter_SplitStacks_TakesFromFirstSlot()
        {
            // Carrot 이 칸 0 에 2, 칸 5 에 4.
            const int firstSlot = 0;
            const int secondSlot = 5;
            const int firstCount = 2;
            const int secondCount = 4;
            string emptySlot = PlayModeTestHelpers.SlotJson(string.Empty, 0);
            string bag = PlayModeTestHelpers.InventoryJson(
                NoSelectedIndex,
                PlayModeTestHelpers.SlotJson(CarrotItemId, firstCount),
                emptySlot,
                emptySlot,
                emptySlot,
                emptySlot,
                PlayModeTestHelpers.SlotJson(CarrotItemId, secondCount));
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, bag, null);
            yield return OpenFestival();

            Enter(Season.Spring, CarrotItemId);

            Assert.AreEqual(firstCount - 1, Bag.GetCount(firstSlot), "앞의 칸에서 하나를 빼야 한다");
            Assert.AreEqual(secondCount, Bag.GetCount(secondSlot), "뒤의 칸이 바뀌었다");
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Enter_WithoutPick_IsIgnored()
        {
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, SpringBag(), null);
            yield return OpenFestival();
            ClearNotice();
            string[] snapshot = SnapshotBag();
            Assert.AreEqual(FestivalPanel.NoSelection, FestivalWindow.SelectedEntry, "전제: 고른 칸이 없다");

            // 꺼진 Enter 는 손으로는 눌리지 않는다. 버스로 직접 낸다.
            RequestEnter();

            AssertBagUnchanged(snapshot, "고르지 않은 출품이 가방을 바꿨다");
            Assert.AreEqual(0, Festival.Tickets, "고르지 않은 출품이 표를 주었다");
            Assert.IsFalse(Festival.HasEnteredToday, "고르지 않은 출품이 출품으로 적혔다");
            Assert.IsFalse(FestivalWindow.IsShowingResults, "고르지 않은 출품에 결과가 떴다");
            Assert.IsFalse(Notice.IsVisible, "고르지 않은 출품에 안내가 떴다: " + Notice.Text);
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Enter_TwiceInOneFrame_CountsOnce()
        {
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, SpringBag(), null);
            yield return OpenFestival();
            ClickEntry(EntryOf(Season.Spring, CarrotItemId));

            // 프레임을 넘기지 않는다.
            RequestEnter();
            RequestEnter();

            Assert.AreEqual(CarrotCount - 1, Bag.CountOf(CarrotItemId), "같은 프레임의 출품 둘에 Carrot 이 하나만 줄어야 한다");
            Assert.AreEqual(FirstTickets, Festival.Tickets, "같은 프레임의 출품 둘에 표를 두 번 받았다");
            AssertTickets(FirstTickets);
            AssertResults("You 60", "Mochi 60", "Kkami 52", "Nabi 33");
            LogAssert.NoUnexpectedReceived();
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Enter_NearTicketMax_ClampsAtNinetyNine()
        {
            yield return LoadOpenFair(
                PlayModeTestHelpers.SpringFairDay, SpringBag(), PlayModeTestHelpers.FestivalJson(NearMaxTickets, 0, 0));
            yield return OpenFestival();
            Assert.AreEqual(NearMaxTickets, Festival.Tickets, "전제: 심은 표");

            Enter(Season.Spring, CarrotItemId);

            // 표는 상한에서 잘리지만 줄에는 등수의 표 수가 그대로 보인다.
            AssertTickets(MaxTickets);
            AssertReward(0, FirstReward);
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Enter_AfterForcedClose_ShowsFairIsOverAndKeepsItem()
        {
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, SpringBag(), null);
            yield return OpenFestival();
            ClickEntry(EntryOf(Season.Spring, CarrotItemId));
            Assert.IsTrue(FestivalWindow.IsEnterEnabled, "전제: 칸을 골라 Enter 가 켜져 있다");
            ClearNotice();

            // 실제 플레이에서는 창이 뜬 동안 시계가 멎는다. 시계를 닫는 시간으로 직접 넘긴다.
            Cycle.SetTime(PlayModeTestHelpers.SpringFairDay, PlayModeTestHelpers.FairCloseMinute);
            Assert.IsTrue(FestivalWindow.IsOpen, "전제: 시계를 넘겨도 창이 떠 있다");
            RequestEnter();

            Assert.IsTrue(Notice.IsVisible, "끝난 축제에 출품했는데 안내가 뜨지 않았다");
            Assert.AreEqual(FairOverText, Notice.Text, "끝난 축제에 출품했을 때의 안내");
            Assert.AreEqual(CarrotCount, Bag.CountOf(CarrotItemId), "끝난 축제에 출품한 Carrot 이 줄었다");
            Assert.AreEqual(0, Festival.Tickets, "끝난 축제에서 표를 받았다");
            Assert.IsFalse(Festival.HasEnteredToday, "끝난 축제의 출품이 적혔다");
            Assert.IsFalse(FestivalWindow.IsShowingResults, "끝난 축제에 결과가 떴다");
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator PickAndEnter_WhileWindowClosed_AreIgnored()
        {
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, SpringBag(), null);
            ClearNotice();
            string[] snapshot = SnapshotBag();
            Assert.AreEqual(FestivalPhase.Open, Festival.Phase, "전제: 축제가 열려 있다");
            Assert.IsFalse(FestivalWindow.IsOpen, "전제: 창을 열지 않았다");

            RequestPick(EntryOf(Season.Spring, CarrotItemId));

            // 창을 열기 전에 본다. 닫힌 창을 주인이 채웠으면 이 값들이 바뀐다.
            Assert.AreEqual(FestivalPanel.NoSelection, FestivalWindow.SelectedEntry, "닫힌 창에 고른 칸이 생겼다");
            Assert.IsFalse(FestivalWindow.IsEnterEnabled, "닫힌 창의 Enter 가 켜졌다");
            Assert.AreEqual(0, FestivalWindow.EntryCount, "닫힌 창이 채워졌다");

            RequestEnter();

            AssertBagUnchanged(snapshot, "닫힌 창의 출품이 가방을 바꿨다");
            Assert.AreEqual(0, Festival.Tickets, "닫힌 창의 출품이 표를 주었다");
            Assert.IsFalse(Festival.HasEnteredToday, "닫힌 창의 출품이 적혔다");
            Assert.IsFalse(Notice.IsVisible, "닫힌 창의 요청에 안내가 떴다: " + Notice.Text);

            // 버려진 고름은 남지 않는다.
            yield return OpenFestival();
            Assert.AreEqual(FestivalPanel.NoSelection, FestivalWindow.SelectedEntry, "닫힌 창에서 한 고름이 남아 있다");
            Assert.IsFalse(FestivalWindow.IsShowingResults, "닫힌 창의 출품이 결과를 남겼다");
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Reopen_AfterEntering_ShowsSameResults()
        {
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, SpringBag(), null);
            yield return OpenFestival();
            Enter(Season.Spring, CarrotItemId);
            AssertResults("You 60", "Mochi 60", "Kkami 52", "Nabi 33");

            yield return CloseFestival();
            yield return OpenFestival();

            // 점수는 장부에서, 경쟁자는 날짜에서 다시 낸다.
            AssertResults("You 60", "Mochi 60", "Kkami 52", "Nabi 33");
            AssertReward(0, FirstReward);
            Assert.IsFalse(
                FestivalEntry(0).gameObject.activeInHierarchy, "결과가 보이는 동안 출품 칸이 켜져 있다");
            Assert.IsFalse(FestivalWindow.IsEnterEnabled, "결과가 보이는 동안 Enter 가 켜져 있다");
            AssertTickets(FirstTickets);
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Pick_AfterEntering_IsIgnored()
        {
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, SpringBag(), null);
            yield return OpenFestival();
            Enter(Season.Spring, CarrotItemId);
            string[] snapshot = SnapshotBag();

            // 결과가 보이는 동안의 칸과 Enter 는 손으로는 닿지 않는다. 버스로 직접 낸다.
            RequestPick(EntryOf(Season.Spring, CatnipItemId));
            RequestEnter();

            AssertResults("You 60", "Mochi 60", "Kkami 52", "Nabi 33");
            AssertBagUnchanged(snapshot, "출품한 뒤의 요청이 가방을 바꿨다");
            Assert.AreEqual(CatnipCount, Bag.CountOf(CatnipItemId), "하루에 두 번 출품됐다");
            Assert.AreEqual(FirstTickets, Festival.Tickets, "하루에 표를 두 번 받았다");
            AssertTickets(FirstTickets);
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Enter_OnNextYearSameFair_IsAllowedAgain()
        {
            // 지난해 봄 축제에서 Carrot 을 내 표 12장을 받은 장부.
            yield return LoadOpenFair(
                PlayModeTestHelpers.SecondSpringFairDay,
                SpringBag(),
                PlayModeTestHelpers.FestivalJson(FirstTickets, PlayModeTestHelpers.SpringFairDay, CarrotScore));
            Assert.IsFalse(Festival.HasEnteredToday, "지난해의 출품이 오늘의 것으로 읽혔다");
            yield return OpenFestival();
            Assert.IsFalse(FestivalWindow.IsShowingResults, "지난해의 결과가 올해의 창에 떴다");

            Enter(Season.Spring, CarrotItemId);

            AssertResults("You 60", "Mochi 48", "Kkami 48", "Nabi 43");
            AssertReward(0, FirstReward);
            AssertTickets(FirstTickets + FirstTickets);
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Pick_WhenLedgerAlreadyEnteredToday_KeepsEntriesShown()
        {
            yield return LoadWithSummerEntryOnSpringFair();
            int carrotEntry = EntryOf(Season.Spring, CarrotItemId);
            yield return OpenFestival();
            ClickEntry(carrotEntry);
            Assert.AreEqual(carrotEntry, FestivalWindow.SelectedEntry, "전제: Carrot 의 칸을 골랐다");

            // 날만 바꾼다. 단계는 열린 채이고, 장부는 그날 이미 출품했고, 창의 그림은 그대로다.
            Cycle.SetTime(PlayModeTestHelpers.SummerFairDay, PlayModeTestHelpers.FairOpenMinute);
            Assert.IsTrue(FestivalWindow.IsOpen, "전제: 날을 넘겨도 창이 떠 있다");
            Assert.AreEqual(FestivalPhase.Open, Festival.Phase, "전제: 날을 넘겨도 축제가 열려 있다");
            Assert.IsTrue(Festival.HasEnteredToday, "전제: 장부가 그날 이미 출품했다");

            RequestPick(EntryOf(Season.Summer, PlayModeTestHelpers.MinnowItemId));

            // 고르기가 받아들여졌으면 창이 다시 채워져 결과 쪽이 뜬다.
            Assert.IsFalse(FestivalWindow.IsShowingResults, "이미 출품한 날의 고르기가 받아들여졌다");
            Assert.AreEqual(carrotEntry, FestivalWindow.SelectedEntry, "이미 출품한 날의 고르기가 고른 칸을 바꿨다");
            LogAssert.NoUnexpectedReceived();
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Enter_WhenLedgerAlreadyEnteredToday_KeepsItem()
        {
            yield return LoadWithSummerEntryOnSpringFair();
            int carrotEntry = EntryOf(Season.Spring, CarrotItemId);
            Assert.AreEqual(
                carrotEntry, EntryOf(Season.Summer, PlayModeTestHelpers.CarpItemId), "전제: 여름의 같은 칸이 Carp 다 (고름이 살아남는다)");
            yield return OpenFestival();
            ClickEntry(carrotEntry);
            Assert.AreEqual(carrotEntry, FestivalWindow.SelectedEntry, "전제: Carrot 의 칸을 골랐다");
            Cycle.SetTime(PlayModeTestHelpers.SummerFairDay, PlayModeTestHelpers.FairOpenMinute);
            Assert.IsTrue(FestivalWindow.IsOpen, "전제: 날을 넘겨도 창이 떠 있다");
            Assert.AreEqual(FestivalPhase.Open, Festival.Phase, "전제: 날을 넘겨도 축제가 열려 있다");
            Assert.IsTrue(Festival.HasEnteredToday, "전제: 장부가 그날 이미 출품했다");
            string[] snapshot = SnapshotBag();

            RequestEnter();

            // 막지 않으면 Carp 를 뺀 뒤에 장부가 던져 물건만 사라진다.
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.CarpItemId), "이미 출품한 날의 출품이 Carp 를 가져갔다");
            Assert.AreEqual(1, Bag.CountOf(CarrotItemId), "이미 출품한 날의 출품이 Carrot 을 가져갔다");
            AssertBagUnchanged(snapshot, "이미 출품한 날의 출품이 가방을 바꿨다");
            Assert.AreEqual(0, Festival.Tickets, "이미 출품한 날의 출품이 표를 주었다");
            LogAssert.NoUnexpectedReceived();
            yield return CloseFestival();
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
                PlayModeTestHelpers.SlotJson(CatnipItemId, CatnipCount),
                PlayModeTestHelpers.SlotJson(RadishItemId, 1),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, 1));
        }

        // [정지] 로 그 축제 날의 여는 분에 부스 앞에서 띄운다.
        private IEnumerator LoadOpenFair(int day, string inventoryJson, string festivalJson)
        {
            yield return LoadFestivalAtBooth(true, day, PlayModeTestHelpers.FairOpenMinute, inventoryJson, festivalJson);
        }

        // 봄 축제 날에, 여름 축제 날(48)에 이미 출품한 장부와 Carrot·Carp·Minnow 하나씩으로 띄운다.
        // 창을 띄운 채 날만 48 로 넘기면 "오늘 이미 출품했다"의 가드 둘을 따로 밟을 수 있다.
        private IEnumerator LoadWithSummerEntryOnSpringFair()
        {
            string bag = PlayModeTestHelpers.InventoryJson(
                NoSelectedIndex,
                PlayModeTestHelpers.SlotJson(CarrotItemId, 1),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CarpItemId, 1),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MinnowItemId, 1));
            yield return LoadOpenFair(
                PlayModeTestHelpers.SpringFairDay,
                bag,
                PlayModeTestHelpers.FestivalJson(0, PlayModeTestHelpers.SummerFairDay, CatfishScore));
            Assert.IsFalse(Festival.HasEnteredToday, "전제: 봄 축제 날에는 아직 출품하지 않았다");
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

        // 창의 버튼으로 그 물건의 칸을 고르고 Enter 를 누른다. 고른 것과 결과가 뜬 것을 단언한다.
        private void Enter(Season season, string itemId)
        {
            int entry = EntryOf(season, itemId);
            ClickEntry(entry);
            Assert.AreEqual(entry, FestivalWindow.SelectedEntry, "칸이 골라지지 않았다: " + itemId);
            ClickEnter();
            Assert.IsTrue(FestivalWindow.IsShowingResults, "출품했는데 결과가 뜨지 않았다: " + itemId);
        }

        // 결과의 줄 넷이 위에서 아래로 이 글자다.
        private void AssertResults(string first, string second, string third, string fourth)
        {
            Assert.IsTrue(FestivalWindow.IsShowingResults, "결과가 떠 있지 않다");
            string[] expected = { first, second, third, fourth };
            for (int row = 0; row < expected.Length; row++)
            {
                Assert.AreEqual(expected[row], ResultLine(row), "결과의 줄: " + row.ToString(CultureInfo.InvariantCulture));
            }
        }

        // 보상은 그 줄(플레이어의 줄)에만 켜져 있고 글자가 이것이다.
        private void AssertReward(int playerRow, string reward)
        {
            for (int row = 0; row < ResultRowCount; row++)
            {
                Assert.AreEqual(
                    row == playerRow ? reward : null,
                    ResultReward(row),
                    "결과의 줄의 보상: " + row.ToString(CultureInfo.InvariantCulture));
            }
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
