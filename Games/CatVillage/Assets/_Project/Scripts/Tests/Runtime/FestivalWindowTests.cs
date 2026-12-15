using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.UI;
using NUnit.Framework;
using TMPro;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 축제 창의 내용과 고르기를 Game 씬에서 확인한다: 계절마다의 제목·출품 칸·가게, 가방에 있는 것만 켜지는 칸, 고르고 푸는 것,
    /// 받아들이지 않는 고름. 시계는 멈춰 있고 부스 앞에서 시작한다. Enter 와 Buy 가 하는 일은 FestivalEntryTests 와 FestivalShopTests 가 본다.
    /// </summary>
    public sealed class FestivalWindowTests : SceneTestBase
    {
        private const string CarrotItemId = "Carrot";
        private const string CatnipItemId = "Catnip";
        private const string RadishItemId = "Radish";
        private const string AcornBasketItemId = "AcornBasket";
        private const string LeafLampItemId = "LeafLamp";
        private const string IceLanternItemId = "IceLantern";
        private const string SnowCatItemId = "SnowCat";
        private const int NoSelectedIndex = -1;

        private const string IconChild = "Icon";
        private const string PointsChild = "Points";
        private const string CountChild = "Count";
        private const string CostChild = "Cost";
        private const string NameChild = "Name";

        private const string SpringTitle = "Sprout Fair";
        private const string SummerTitle = "Fish Fair";
        private const string AutumnTitle = "Acorn Fair";
        private const string WinterTitle = "Snow Feast";
        private const string TulipVaseName = "Tulip Vase";
        private const string FlowerArchName = "Flower Arch";
        private const string PickHint = "Pick an entry";
        private const string EmptyHint = "Nothing to enter";
        private const string NoTickets = "0";
        private const string CheapCost = "8";
        private const string DearCost = "16";

        // 판을 비우는 긴 걸음 (초).
        private const float ClearSeconds = 60f;

        private const int SpringEntryCount = 6;
        private const int SummerEntryCount = 5;
        private const int PrizeRowCount = 2;
        private const int CatnipEntry = 0;
        private const int RadishEntry = 1;
        private const int CarrotEntry = 2;
        private const int MissingEntry = 4;
        private const int PlentyOfTickets = 20;

        // 봄과 여름의 출품 칸의 점수 (물건의 파는 값).
        private readonly string[] _springPoints = { "25", "35", "60", "100", "130", "170" };
        private readonly string[] _summerPoints = { "3", "4", "7", "8", "9" };

        [UnityTest]
        public IEnumerator Open_InSpring_ShowsSproutFairWithSixEntries()
        {
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, SpringBag(), null);
            yield return OpenFestival();

            Assert.AreEqual(SpringTitle, FestivalWindow.TitleText, "봄 축제의 제목");
            Assert.AreEqual(SpringEntryCount, FestivalWindow.EntryCount, "봄 축제의 출품 칸의 수");
            for (int i = 0; i < _springPoints.Length; i++)
            {
                Assert.AreEqual(_springPoints[i], ChildLabel(FestivalEntry(i), PointsChild), "봄 축제의 칸의 점수: " + i);
            }

            Assert.AreEqual(NoTickets, FestivalWindow.TicketsText, "새 게임의 표");
            Assert.AreEqual(PrizeRowCount, FestivalWindow.PrizeCount, "가게의 줄의 수");
            Assert.AreEqual(CheapCost, ChildLabel(FestivalPrize(0), CostChild), "가게의 첫 줄의 값");
            Assert.AreEqual(DearCost, ChildLabel(FestivalPrize(1), CostChild), "가게의 둘째 줄의 값");
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Open_InSpring_ShowsPrizeNames()
        {
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, SpringBag(), null);
            yield return OpenFestival();

            // 이름은 도감과 같은 표기다 (id 의 낱말 사이에 빈칸).
            Assert.AreEqual(TulipVaseName, ChildLabel(FestivalPrize(0), NameChild), "가게의 첫 줄의 이름");
            Assert.AreEqual(FlowerArchName, ChildLabel(FestivalPrize(1), NameChild), "가게의 둘째 줄의 이름");
            Assert.IsTrue(FestivalPrize(0).Find(NameChild).gameObject.activeInHierarchy, "가게의 첫 줄의 이름이 꺼져 있다");
            Assert.IsTrue(FestivalPrize(1).Find(NameChild).gameObject.activeInHierarchy, "가게의 둘째 줄의 이름이 꺼져 있다");
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Open_InSummer_ShowsFishFairWithFiveEntries()
        {
            yield return LoadOpenFair(PlayModeTestHelpers.SummerFairDay, ToolBag(), null);
            yield return OpenFestival();

            Assert.AreEqual(SummerTitle, FestivalWindow.TitleText, "여름 축제의 제목");
            Assert.AreEqual(SummerEntryCount, FestivalWindow.EntryCount, "여름 축제의 출품 칸의 수");
            Assert.IsFalse(FestivalEntry(SummerEntryCount).gameObject.activeSelf, "여름 축제에 여섯째 칸이 켜져 있다");
            for (int i = 0; i < _summerPoints.Length; i++)
            {
                Assert.IsTrue(FestivalEntry(i).gameObject.activeSelf, "여름 축제의 칸이 꺼져 있다: " + i);
                Assert.AreEqual(_summerPoints[i], ChildLabel(FestivalEntry(i), PointsChild), "여름 축제의 칸의 점수: " + i);
            }

            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Open_InAutumnAndWinter_ShowsTheirTitlesAndPrizes()
        {
            yield return LoadOpenFair(PlayModeTestHelpers.AutumnFairDay, ToolBag(), null);
            yield return OpenFestival();

            Assert.AreEqual(AutumnTitle, FestivalWindow.TitleText, "가을 축제의 제목");
            AssertPrize(Season.Autumn, 0, AcornBasketItemId);
            AssertPrize(Season.Autumn, 1, LeafLampItemId);

            yield return CloseFestival();
            Cycle.SetTime(PlayModeTestHelpers.WinterFairDay, PlayModeTestHelpers.FairOpenMinute);
            yield return OpenFestival();

            Assert.AreEqual(WinterTitle, FestivalWindow.TitleText, "겨울 축제의 제목");
            AssertPrize(Season.Winter, 0, IceLanternItemId);
            AssertPrize(Season.Winter, 1, SnowCatItemId);
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Open_WithMixedBag_EnablesOnlyOwnedEntries()
        {
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, SpringBag(), null);
            yield return OpenFestival();

            Assert.IsTrue(FestivalWindow.IsEntryEnabled(CatnipEntry), "가방에 있는 Catnip 의 칸이 꺼져 있다");
            Assert.IsTrue(FestivalWindow.IsEntryEnabled(RadishEntry), "가방에 있는 Radish 의 칸이 꺼져 있다");
            Assert.IsTrue(FestivalWindow.IsEntryEnabled(CarrotEntry), "가방에 있는 Carrot 의 칸이 꺼져 있다");
            Assert.AreEqual("x2", ChildLabel(FestivalEntry(CatnipEntry), CountChild), "Catnip 의 개수");
            Assert.AreEqual("x1", ChildLabel(FestivalEntry(RadishEntry), CountChild), "Radish 의 개수");
            Assert.AreEqual("x3", ChildLabel(FestivalEntry(CarrotEntry), CountChild), "Carrot 의 개수");
            for (int i = CarrotEntry + 1; i < SpringEntryCount; i++)
            {
                Assert.IsFalse(FestivalWindow.IsEntryEnabled(i), "가방에 없는 물건의 칸이 켜져 있다: " + i);
                Assert.AreEqual("x0", ChildLabel(FestivalEntry(i), CountChild), "가방에 없는 물건의 개수: " + i);
            }

            Assert.AreEqual(PickHint, FestivalWindow.HintText, "고르기 전의 힌트");
            Assert.IsFalse(FestivalWindow.IsEnterEnabled, "고르기 전에 Enter 가 켜져 있다");
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Open_WithEmptyBag_ShowsNothingToEnter()
        {
            yield return LoadOpenFair(
                PlayModeTestHelpers.SpringFairDay, ToolBag(), PlayModeTestHelpers.FestivalJson(PlentyOfTickets, 0, 0));
            yield return OpenFestival();

            for (int i = 0; i < SpringEntryCount; i++)
            {
                Assert.IsFalse(FestivalWindow.IsEntryEnabled(i), "낼 것이 없는데 칸이 켜져 있다: " + i);
            }

            Assert.AreEqual(EmptyHint, FestivalWindow.HintText, "낼 것이 없을 때의 힌트");
            Assert.IsFalse(FestivalWindow.IsEnterEnabled, "낼 것이 없는데 Enter 가 켜져 있다");

            // 가게는 출품과 따로다. 표가 있으면 살 수 있다.
            Assert.IsTrue(FestivalWindow.IsPrizeEnabled(0), "표가 넉넉한데 첫 줄의 Buy 가 꺼져 있다");
            Assert.IsTrue(FestivalWindow.IsPrizeEnabled(1), "표가 넉넉한데 둘째 줄의 Buy 가 꺼져 있다");
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Open_WithSplitStacks_SumsCounts()
        {
            // Carrot 이 칸 0 에 2, 칸 5 에 4.
            string emptySlot = PlayModeTestHelpers.SlotJson(string.Empty, 0);
            string bag = PlayModeTestHelpers.InventoryJson(
                NoSelectedIndex,
                PlayModeTestHelpers.SlotJson(CarrotItemId, 2),
                emptySlot,
                emptySlot,
                emptySlot,
                emptySlot,
                PlayModeTestHelpers.SlotJson(CarrotItemId, 4));
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, bag, null);
            Assert.AreEqual(6, Bag.CountOf(CarrotItemId), "전제: Carrot 이 두 칸에 여섯이다");
            yield return OpenFestival();

            Assert.AreEqual("x6", ChildLabel(FestivalEntry(CarrotEntry), CountChild), "두 칸에 나뉜 Carrot 의 개수");
            Assert.IsTrue(FestivalWindow.IsEntryEnabled(CarrotEntry), "가방에 있는 Carrot 의 칸이 꺼져 있다");
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Pick_OwnedEntry_SelectsAndEnablesEnter()
        {
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, SpringBag(), null);
            yield return OpenFestival();

            ClickEntry(CarrotEntry);

            Assert.AreEqual(CarrotEntry, FestivalWindow.SelectedEntry, "고른 칸");
            Assert.AreEqual(string.Empty, FestivalWindow.HintText, "고른 뒤의 힌트");
            Assert.IsTrue(FestivalWindow.IsEnterEnabled, "골랐는데 Enter 가 꺼져 있다");

            ClickEntry(CatnipEntry);

            Assert.AreEqual(CatnipEntry, FestivalWindow.SelectedEntry, "옮겨 고른 칸");
            Assert.IsTrue(FestivalWindow.IsEnterEnabled, "옮겨 골랐는데 Enter 가 꺼져 있다");
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Pick_SameEntryAgain_ClearsSelection()
        {
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, SpringBag(), null);
            yield return OpenFestival();

            ClickEntry(CarrotEntry);
            Assert.AreEqual(CarrotEntry, FestivalWindow.SelectedEntry, "전제: 칸을 골랐다");
            ClickEntry(CarrotEntry);

            Assert.AreEqual(FestivalPanel.NoSelection, FestivalWindow.SelectedEntry, "같은 칸을 다시 눌렀는데 고름이 풀리지 않았다");
            Assert.AreEqual(PickHint, FestivalWindow.HintText, "고름을 푼 뒤의 힌트");
            Assert.IsFalse(FestivalWindow.IsEnterEnabled, "고름을 풀었는데 Enter 가 켜져 있다");
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Pick_MissingOrOutOfRangeEntry_IsIgnored()
        {
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, SpringBag(), null);
            yield return OpenFestival();
            Notice.Advance(ClearSeconds);
            Assert.IsFalse(Notice.IsVisible, "전제: 안내가 떠 있지 않다");
            ClickEntry(CarrotEntry);

            // 가방에 없는 물건의 칸, 범위 밖의 칸 둘.
            RequestPick(MissingEntry);
            RequestPick(-1);
            RequestPick(SpringEntryCount);

            Assert.AreEqual(CarrotEntry, FestivalWindow.SelectedEntry, "받아들이지 않는 고름에 고른 칸이 바뀌었다");
            Assert.IsTrue(FestivalWindow.IsEnterEnabled, "받아들이지 않는 고름에 Enter 가 꺼졌다");
            Assert.IsFalse(Notice.IsVisible, "받아들이지 않는 고름에 안내가 떴다: " + Notice.Text);
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Pick_AfterForcedClose_ShowsFairIsOver()
        {
            yield return LoadOpenFair(PlayModeTestHelpers.SpringFairDay, SpringBag(), null);
            yield return OpenFestival();
            Notice.Advance(ClearSeconds);
            Assert.IsFalse(Notice.IsVisible, "전제: 안내가 떠 있지 않다");

            // 실제 플레이에서는 창이 뜬 동안 시계가 멎는다. 시계를 닫는 시간으로 직접 넘긴다.
            Cycle.SetTime(PlayModeTestHelpers.SpringFairDay, PlayModeTestHelpers.FairCloseMinute);
            RequestPick(CarrotEntry);

            Assert.IsTrue(Notice.IsVisible, "끝난 축제에서 골랐는데 안내가 뜨지 않았다");
            Assert.AreEqual(FairOverText, Notice.Text, "끝난 축제에서 골랐을 때의 안내");
            Assert.AreEqual(FestivalPanel.NoSelection, FestivalWindow.SelectedEntry, "끝난 축제에서 칸이 골라졌다");

            // 창과 흐름은 그대로다.
            Assert.IsTrue(FestivalWindow.IsOpen, "시계를 넘겼는데 창이 닫혔다");
            Assert.IsTrue(Cycle.IsBusy, "시계를 넘겼는데 흐름이 풀렸다");
            yield return CloseFestival();
        }

        // 도구뿐인 가방. 고른 칸이 없다.
        private static string ToolBag()
        {
            return PlayModeTestHelpers.InventoryJson(NoSelectedIndex, PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, 1));
        }

        // 봄 가방: Carrot 3, Catnip 2, Radish 1, FishingRod 1 (M11 S6: 출품할 수 없는 도구 칸. 호미 대신 낚싯대). 고른 칸이 없다.
        private static string SpringBag()
        {
            return PlayModeTestHelpers.InventoryJson(
                NoSelectedIndex,
                PlayModeTestHelpers.SlotJson(CarrotItemId, 3),
                PlayModeTestHelpers.SlotJson(CatnipItemId, 2),
                PlayModeTestHelpers.SlotJson(RadishItemId, 1),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, 1));
        }

        private static string ChildLabel(Transform parent, string childName)
        {
            Transform child = parent.Find(childName);
            Assert.IsNotNull(child, parent.name + " 아래에 글자가 없다: " + childName);
            return child.GetComponent<TMP_Text>().text;
        }

        // [정지] 로 그 축제 날의 여는 분에 부스 앞에서 띄운다.
        private IEnumerator LoadOpenFair(int day, string inventoryJson, string festivalJson)
        {
            yield return LoadFestivalAtBooth(true, day, PlayModeTestHelpers.FairOpenMinute, inventoryJson, festivalJson);
        }

        // 가게의 그 줄의 그림이 설정의 그 가구의 아이콘이다.
        private void AssertPrize(Season season, int row, string itemId)
        {
            FestivalDefinition festival = FestivalData.GetFestival(season);
            Assert.IsNotNull(festival, "설정에 그 계절의 축제가 없다: " + season);
            ItemDefinition prize = festival.GetPrize(row);
            Assert.AreEqual(itemId, prize.Id, "설정의 가게의 가구: " + season + " " + row);
            Transform icon = FestivalPrize(row).Find(IconChild);
            Assert.IsNotNull(icon, "가게의 줄 아래에 그림이 없다: " + row);
            Assert.IsNotNull(prize.Icon, "가구에 아이콘이 없다: " + itemId);
            Assert.AreSame(prize.Icon, icon.GetComponent<Image>().sprite, "가게의 줄의 그림: " + season + " " + row);
            Assert.AreEqual(
                AlmanacPanel.FormatName(itemId), ChildLabel(FestivalPrize(row), NameChild), "가게의 줄의 이름: " + season + " " + row);
        }
    }
}
