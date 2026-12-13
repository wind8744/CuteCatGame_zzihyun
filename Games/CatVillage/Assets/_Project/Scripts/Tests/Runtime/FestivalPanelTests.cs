using System.Collections;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.UI;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;
using TMPro;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 축제 창의 세터를 Game 씬의 닫힌 창에 직접 불러 확인한다: 칸과 줄의 켜짐, 글자, 색, 출품 쪽과 결과 쪽의 바꿈, 닫힌 창의 버튼.
    /// 주인은 창이 닫혀 있는 동안 창을 건드리지 않으므로 넣은 값이 그대로 남는다. 씬의 창으로 보아 빌더의 배선도 같이 지킨다.
    /// 칸·줄의 글자와 색은 그 아래의 자식을 이름으로 찾아 읽는다.
    /// </summary>
    public sealed class FestivalPanelTests : SceneTestBase
    {
        private const string EntryRootPath = "Content/Window/EntryRoot";
        private const string IconChild = "Icon";
        private const string PointsChild = "Points";
        private const string CountChild = "Count";
        private const string CostChild = "Cost";
        private const string NameChild = "Name";
        private const string EnterButtonPath = "Content/Window/EntryRoot/EnterButton";

        private const string PlayerName = "You";
        private const string RivalName = "Mochi";
        private const string WinterTitle = "Snow Feast";
        private const string LampName = "Leaf Lamp";
        private const string GermanCulture = "de-DE";
        private const string EntriesMissingPattern = "\\[Festival\\] EntriesMissing";
        private const string PrizesMissingPattern = "\\[Festival\\] PrizesMissing";

        private const int EntryCapacity = 6;
        private const int PrizeCapacity = 2;
        private const int CarrotPoints = 60;
        private const int LampCost = 8;
        private const int FirstReward = 12;
        private const int ManyTickets = 99;
        private const int FarOutOfRange = 99;
        private const float MissingIconAlpha = 0.35f;
        private const float ColorTolerance = 0.01f;

        // 빌더가 창에 넣는 판의 곱하는 색 (UI 키트, M10b S5): 판은 그림 그대로(흰색), 플레이어의 줄은 따뜻한 노랑(UiStyle.HighlightTint),
        // 고른 칸은 강조색에 가깝게 (UiStyle.SelectedTint = 민트 / 보조 버튼의 바탕).
        private readonly Color _plateColor = Color.white;
        private readonly Color _selectedColor = new Color(1f, 0.92f, 0.66f, 1f);
        private readonly Color _pickedColor = new Color(150f / 255f, 214f / 252f, 186f / 244f, 1f);

        private int _pickCount;
        private int _enterCount;
        private int _buyCount;

        [UnityTest]
        public IEnumerator SetEntryCount_WithinCapacity_ActivatesThatMany()
        {
            yield return LoadGameFrozen();

            FestivalWindow.SetEntryCount(5);
            Assert.AreEqual(5, FestivalWindow.EntryCount, "켠 칸의 수");
            AssertActiveEntries(5);

            FestivalWindow.SetEntryCount(EntryCapacity);
            Assert.AreEqual(EntryCapacity, FestivalWindow.EntryCount, "켠 칸의 수");
            AssertActiveEntries(EntryCapacity);

            FestivalWindow.SetEntryCount(0);
            Assert.AreEqual(0, FestivalWindow.EntryCount, "켠 칸의 수");
            AssertActiveEntries(0);
        }

        [UnityTest]
        public IEnumerator SetEntryCount_OverCapacity_ClampsAndLogsError()
        {
            yield return LoadGameFrozen();
            Assert.AreEqual(EntryCapacity, FestivalWindow.EntryCapacity, "전제: 창의 칸은 여섯이다");

            LogAssert.Expect(LogType.Error, new Regex(EntriesMissingPattern));
            FestivalWindow.SetEntryCount(EntryCapacity + 1);
            Assert.AreEqual(EntryCapacity, FestivalWindow.EntryCount, "칸보다 많이 켜라고 하면 칸 수까지만 켠다");
            AssertActiveEntries(EntryCapacity);

            // 0 보다 작은 수는 0 이다. 로그는 없다 (있으면 테스트가 실패한다).
            FestivalWindow.SetEntryCount(-1);
            Assert.AreEqual(0, FestivalWindow.EntryCount, "음수는 0 이다");
            AssertActiveEntries(0);
        }

        [UnityTest]
        public IEnumerator SetEntry_WithCount_EnablesButtonAndWritesTexts()
        {
            yield return LoadGameFrozen();
            FestivalWindow.SetEntryCount(EntryCapacity);

            FestivalWindow.SetEntry(2, FestivalData.TicketIcon, CarrotPoints, 3);

            Assert.IsTrue(FestivalWindow.IsEntryEnabled(2), "가진 것이 있는 칸이 꺼져 있다");
            Assert.AreEqual("60", EntryText(2, PointsChild), "칸의 점수");
            Assert.AreEqual("x3", EntryText(2, CountChild), "칸의 개수");
            Assert.AreSame(FestivalData.TicketIcon, EntryIcon(2).sprite, "칸의 그림");
            AssertColor(Color.white, EntryIcon(2).color, "가진 것이 있는 칸의 그림의 색");
        }

        [UnityTest]
        public IEnumerator SetEntry_WithZeroCount_DisablesAndDimsIcon()
        {
            yield return LoadGameFrozen();
            FestivalWindow.SetEntryCount(EntryCapacity);

            FestivalWindow.SetEntry(2, FestivalData.TicketIcon, CarrotPoints, 0);

            Assert.IsFalse(FestivalWindow.IsEntryEnabled(2), "가진 것이 없는 칸이 켜져 있다");
            Assert.AreEqual("x0", EntryText(2, CountChild), "가진 것이 없는 칸의 개수");
            Assert.AreEqual(MissingIconAlpha, EntryIcon(2).color.a, ColorTolerance, "가진 것이 없는 칸의 그림의 알파");

            FestivalWindow.SetEntry(2, FestivalData.TicketIcon, CarrotPoints, 1);

            Assert.IsTrue(FestivalWindow.IsEntryEnabled(2), "하나를 가진 칸이 꺼져 있다");
            Assert.AreEqual("x1", EntryText(2, CountChild), "하나를 가진 칸의 개수");
            AssertColor(Color.white, EntryIcon(2).color, "하나를 가진 칸의 그림의 색");
        }

        [UnityTest]
        public IEnumerator SetEntry_OutOfRange_ChangesNothing()
        {
            yield return LoadGameFrozen();
            FestivalWindow.SetEntryCount(EntryCapacity);
            for (int i = 0; i < EntryCapacity; i++)
            {
                FestivalWindow.SetEntry(i, FestivalData.TicketIcon, i + 1, i);
            }

            Assert.DoesNotThrow(() => FestivalWindow.SetEntry(-1, null, CarrotPoints, 3), "범위 밖의 칸(-1)에 던졌다");
            Assert.DoesNotThrow(() => FestivalWindow.SetEntry(EntryCapacity, null, CarrotPoints, 3), "범위 밖의 칸(6)에 던졌다");

            for (int i = 0; i < EntryCapacity; i++)
            {
                Assert.AreEqual(
                    (i + 1).ToString(CultureInfo.InvariantCulture), EntryText(i, PointsChild), "범위 밖의 칸을 넣었는데 점수가 바뀌었다: " + i);
                Assert.AreEqual(
                    "x" + i.ToString(CultureInfo.InvariantCulture), EntryText(i, CountChild), "범위 밖의 칸을 넣었는데 개수가 바뀌었다: " + i);
                Assert.AreSame(FestivalData.TicketIcon, EntryIcon(i).sprite, "범위 밖의 칸을 넣었는데 그림이 바뀌었다: " + i);
            }
        }

        [UnityTest]
        public IEnumerator SetSelectedEntry_OnCell_TintsOnlyThatPlate()
        {
            yield return LoadGameFrozen();

            FestivalWindow.SetSelectedEntry(2);
            Assert.AreEqual(2, FestivalWindow.SelectedEntry, "고른 칸");
            AssertOnlyPlateTinted(2);

            // 앞에 고른 칸은 판의 색으로 돌아온다.
            FestivalWindow.SetSelectedEntry(4);
            Assert.AreEqual(4, FestivalWindow.SelectedEntry, "옮겨 고른 칸");
            AssertOnlyPlateTinted(4);
        }

        [UnityTest]
        public IEnumerator SetSelectedEntry_NoSelection_ClearsAllPlates()
        {
            yield return LoadGameFrozen();

            FestivalWindow.SetSelectedEntry(2);
            FestivalWindow.SetSelectedEntry(FestivalPanel.NoSelection);
            Assert.AreEqual(FestivalPanel.NoSelection, FestivalWindow.SelectedEntry, "고른 칸을 비웠다");
            AssertOnlyPlateTinted(FestivalPanel.NoSelection);

            // 범위 밖의 칸도 고른 칸이 없는 것이다.
            FestivalWindow.SetSelectedEntry(2);
            FestivalWindow.SetSelectedEntry(FarOutOfRange);
            Assert.AreEqual(FestivalPanel.NoSelection, FestivalWindow.SelectedEntry, "범위 밖의 칸을 골랐다");
            AssertOnlyPlateTinted(FestivalPanel.NoSelection);
        }

        [UnityTest]
        public IEnumerator SetSelectedEntry_OnCell_DiffersFromBuyColor()
        {
            yield return LoadGameFrozen();
            Button buy = BuyButton(0);

            FestivalWindow.SetSelectedEntry(2);

            // 고른 칸이 Buy·Enter 와 같은 그림이면 칸이 누르는 버튼처럼 보인다.
            Image picked = FestivalEntry(2).GetComponent<Image>();
            AssertColor(_pickedColor, picked.color, "고른 칸의 판의 색");
            Assert.AreNotEqual(((Image)buy.targetGraphic).sprite, picked.sprite, "고른 칸의 그림이 Buy 의 바탕과 같다");
            Assert.Greater(ColorDistance(picked.color, _plateColor), ColorTolerance, "고른 칸의 색이 판의 색과 같다");
        }

        [UnityTest]
        public IEnumerator EnterButton_AsBuilt_MatchesBuyColors()
        {
            yield return LoadGameFrozen();
            Transform enterTransform = FestivalWindow.transform.Find(EnterButtonPath);
            Assert.IsNotNull(enterTransform, "창 아래에 Enter 가 없다: " + EnterButtonPath);
            Button enter = enterTransform.GetComponent<Button>();
            Button buy = BuyButton(0);

            // 바탕 그림(켜짐)과 상태별 그림(눌림·꺼짐)이 Buy 와 같고, 꺼진 그림은 켜진 그림과 다르다 (§9 163).
            AssertColor(buy.targetGraphic.color, enter.targetGraphic.color, "Enter 의 바탕색이 Buy 와 다르다");
            Assert.AreEqual(((Image)buy.targetGraphic).sprite, ((Image)enter.targetGraphic).sprite, "Enter 의 바탕 그림이 Buy 와 다르다");
            Assert.AreEqual(buy.transition, enter.transition, "Enter 의 전환 방식이 Buy 와 다르다");
            Assert.AreEqual(Selectable.Transition.SpriteSwap, enter.transition, "Enter 의 전환이 그림 바꾸기가 아니다");
            Assert.AreEqual(buy.spriteState, enter.spriteState, "Enter 의 상태별 그림이 Buy 와 다르다");
            Assert.AreNotEqual(
                ((Image)enter.targetGraphic).sprite, enter.spriteState.disabledSprite, "Enter 의 꺼진 그림이 켜진 그림과 같다");
        }

        [UnityTest]
        public IEnumerator ShowResults_AfterShowEntries_SwapsRoots()
        {
            yield return LoadGameFrozen();
            GameObject entryRoot = FestivalWindow.transform.Find(EntryRootPath).gameObject;
            FestivalWindow.SetEnterEnabled(true);
            FestivalWindow.ShowEntries();
            Assert.IsFalse(FestivalWindow.IsShowingResults, "전제: 출품 쪽이 보인다");
            Assert.IsTrue(entryRoot.activeSelf, "전제: 출품 쪽이 켜져 있다");
            Assert.IsTrue(FestivalWindow.IsEnterEnabled, "전제: Enter 가 켜져 있다");

            FestivalWindow.ShowResults();

            Assert.IsTrue(FestivalWindow.IsShowingResults, "결과 쪽이 보이지 않는다");
            Assert.IsFalse(entryRoot.activeSelf, "결과 쪽이 보이는데 출품 쪽이 켜져 있다");
            Assert.IsFalse(FestivalWindow.IsEnterEnabled, "결과 쪽이 보이는데 Enter 가 켜진 것으로 읽힌다");

            FestivalWindow.ShowEntries();

            Assert.IsFalse(FestivalWindow.IsShowingResults, "출품 쪽으로 돌아오지 않았다");
            Assert.IsTrue(entryRoot.activeSelf, "출품 쪽이 다시 켜지지 않았다");
            Assert.IsTrue(FestivalWindow.IsEnterEnabled, "출품 쪽으로 돌아왔는데 Enter 가 꺼져 있다");
        }

        [UnityTest]
        public IEnumerator SetResult_ForPlayer_ShowsRewardAndTint()
        {
            yield return LoadGameFrozen();

            FestivalWindow.SetResult(0, PlayerName, CarrotPoints, true, FirstReward);

            Assert.AreEqual("You 60", ResultLine(0), "플레이어의 줄의 이름과 점수");
            Assert.AreEqual("+12", ResultReward(0), "플레이어의 줄의 보상");
            AssertColor(_selectedColor, ResultPlate(0).color, "플레이어의 줄의 판의 색");
        }

        [UnityTest]
        public IEnumerator SetResult_ForRival_HidesReward()
        {
            yield return LoadGameFrozen();
            FestivalWindow.SetResult(0, PlayerName, CarrotPoints, true, FirstReward);
            Assert.IsNotNull(ResultReward(0), "전제: 플레이어의 줄에 보상이 보인다");

            // 같은 줄에 경쟁자를 넣는다.
            FestivalWindow.SetResult(0, RivalName, CarrotPoints, false, 0);

            Assert.AreEqual("Mochi 60", ResultLine(0), "경쟁자의 줄의 이름과 점수");
            Assert.IsNull(ResultReward(0), "경쟁자의 줄에 보상이 보인다");
            AssertColor(_plateColor, ResultPlate(0).color, "경쟁자의 줄의 판의 색");
        }

        [UnityTest]
        public IEnumerator SetPrizeCount_OverCapacity_ClampsAndLogsError()
        {
            yield return LoadGameFrozen();
            Assert.AreEqual(PrizeCapacity, FestivalWindow.PrizeCapacity, "전제: 가게의 줄은 둘이다");

            LogAssert.Expect(LogType.Error, new Regex(PrizesMissingPattern));
            FestivalWindow.SetPrizeCount(PrizeCapacity + 1);
            Assert.AreEqual(PrizeCapacity, FestivalWindow.PrizeCount, "줄보다 많이 켜라고 하면 줄 수까지만 켠다");
            Assert.IsTrue(FestivalPrize(0).gameObject.activeSelf, "첫 줄이 꺼져 있다");
            Assert.IsTrue(FestivalPrize(1).gameObject.activeSelf, "둘째 줄이 꺼져 있다");

            FestivalWindow.SetPrizeCount(1);
            Assert.AreEqual(1, FestivalWindow.PrizeCount, "켠 줄의 수");
            Assert.IsTrue(FestivalPrize(0).gameObject.activeSelf, "첫 줄이 꺼졌다");
            Assert.IsFalse(FestivalPrize(1).gameObject.activeSelf, "둘째 줄이 꺼지지 않았다");
        }

        [UnityTest]
        public IEnumerator SetPrize_CannotBuy_DisablesButton()
        {
            yield return LoadGameFrozen();
            FestivalWindow.SetPrizeCount(PrizeCapacity);

            FestivalWindow.SetPrize(0, FestivalData.TicketIcon, LampName, LampCost, false);

            Assert.IsFalse(FestivalWindow.IsPrizeEnabled(0), "살 수 없는 줄이 켜져 있다");
            Assert.AreEqual("8", ChildLabel(FestivalPrize(0), CostChild), "줄의 값");

            FestivalWindow.SetPrize(0, FestivalData.TicketIcon, LampName, LampCost, true);

            Assert.IsTrue(FestivalWindow.IsPrizeEnabled(0), "살 수 있는 줄이 꺼져 있다");
        }

        [UnityTest]
        public IEnumerator SetPrize_WithName_WritesName()
        {
            yield return LoadGameFrozen();
            FestivalWindow.SetPrizeCount(PrizeCapacity);

            FestivalWindow.SetPrize(0, FestivalData.TicketIcon, LampName, LampCost, true);

            Assert.AreEqual(LampName, ChildLabel(FestivalPrize(0), NameChild), "줄의 이름");
            Assert.AreEqual(string.Empty, ChildLabel(FestivalPrize(1), NameChild), "넣지 않은 줄의 이름");

            // 이름이 없으면 빈 글자다.
            FestivalWindow.SetPrize(0, FestivalData.TicketIcon, null, LampCost, true);

            Assert.AreEqual(string.Empty, ChildLabel(FestivalPrize(0), NameChild), "null 을 넣은 줄의 이름");
        }

        [UnityTest]
        public IEnumerator SetTicketsAndTitle_WithValues_WriteInvariantText()
        {
            yield return LoadGameFrozen();
            CultureInfo saved = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = new CultureInfo(GermanCulture);
            try
            {
                FestivalWindow.SetTickets(ManyTickets);
                FestivalWindow.SetTitle(WinterTitle);

                Assert.AreEqual("99", FestivalWindow.TicketsText, "표의 글자");
                Assert.AreEqual(WinterTitle, FestivalWindow.TitleText, "제목의 글자");
            }
            finally
            {
                CultureInfo.CurrentCulture = saved;
            }
        }

        [UnityTest]
        public IEnumerator Buttons_WhileClosed_PublishNothing()
        {
            yield return LoadGameFrozen();
            EventBus bus = Services.Get<EventBus>();
            _pickCount = 0;
            _enterCount = 0;
            _buyCount = 0;
            bus.Subscribe<FestivalPickRequested>(OnPickCounted);
            bus.Subscribe<FestivalEnterRequested>(OnEnterCounted);
            bus.Subscribe<FestivalBuyRequested>(OnBuyCounted);
            try
            {
                // 창을 띄우지 않는다.
                FestivalWindow.SetEntryCount(EntryCapacity);
                FestivalWindow.SetPrizeCount(PrizeCapacity);

                ClickEntry(0);
                ClickEnter();
                ClickPrize(0);

                Assert.AreEqual(0, _pickCount, "닫힌 창의 칸이 요청을 냈다");
                Assert.AreEqual(0, _enterCount, "닫힌 창의 Enter 가 요청을 냈다");
                Assert.AreEqual(0, _buyCount, "닫힌 창의 Buy 가 요청을 냈다");
                Assert.IsFalse(FestivalWindow.IsOpen, "버튼을 눌렀는데 창이 떴다");
            }
            finally
            {
                // 버스는 테스트 사이에 살아남는다. 구독을 남기지 않는다.
                bus.Unsubscribe<FestivalPickRequested>(OnPickCounted);
                bus.Unsubscribe<FestivalEnterRequested>(OnEnterCounted);
                bus.Unsubscribe<FestivalBuyRequested>(OnBuyCounted);
            }
        }

        private static string ChildLabel(Transform parent, string childName)
        {
            Transform child = parent.Find(childName);
            Assert.IsNotNull(child, parent.name + " 아래에 글자가 없다: " + childName);
            return child.GetComponent<TMP_Text>().text;
        }

        private static void AssertColor(Color expected, Color actual, string what)
        {
            Assert.AreEqual(expected.r, actual.r, ColorTolerance, what + " (R)");
            Assert.AreEqual(expected.g, actual.g, ColorTolerance, what + " (G)");
            Assert.AreEqual(expected.b, actual.b, ColorTolerance, what + " (B)");
            Assert.AreEqual(expected.a, actual.a, ColorTolerance, what + " (A)");
        }

        // 두 색의 성분 가운데 가장 크게 다른 것의 차.
        private static float ColorDistance(Color a, Color b)
        {
            return Mathf.Max(
                Mathf.Max(Mathf.Abs(a.r - b.r), Mathf.Abs(a.g - b.g)),
                Mathf.Max(Mathf.Abs(a.b - b.b), Mathf.Abs(a.a - b.a)));
        }

        private string EntryText(int index, string childName)
        {
            return ChildLabel(FestivalEntry(index), childName);
        }

        private Image EntryIcon(int index)
        {
            Transform icon = FestivalEntry(index).Find(IconChild);
            Assert.IsNotNull(icon, "칸 아래에 그림이 없다: " + index);
            return icon.GetComponent<Image>();
        }

        private Button BuyButton(int row)
        {
            Transform buy = FestivalPrize(row).Find(BuyButtonName);
            Assert.IsNotNull(buy, "가게의 줄 아래에 Buy 가 없다: " + row);
            return buy.GetComponent<Button>();
        }

        private Image ResultPlate(int row)
        {
            return FestivalResult(row).GetComponent<Image>();
        }

        // 앞의 count 칸만 켜져 있다.
        private void AssertActiveEntries(int count)
        {
            for (int i = 0; i < EntryCapacity; i++)
            {
                Assert.AreEqual(i < count, FestivalEntry(i).gameObject.activeSelf, "칸의 켜짐: " + i + " (켠 수 " + count + ")");
            }
        }

        // 그 칸의 판만 고른 칸의 색이고 나머지는 판의 색이다. NoSelection 이면 전부 판의 색이다.
        private void AssertOnlyPlateTinted(int selected)
        {
            for (int i = 0; i < EntryCapacity; i++)
            {
                Color expected = i == selected ? _pickedColor : _plateColor;
                AssertColor(expected, FestivalEntry(i).GetComponent<Image>().color, "칸의 판의 색: " + i + " (고른 칸 " + selected + ")");
            }
        }

        private void OnPickCounted(FestivalPickRequested message)
        {
            _pickCount++;
        }

        private void OnEnterCounted(FestivalEnterRequested message)
        {
            _enterCount++;
        }

        private void OnBuyCounted(FestivalBuyRequested message)
        {
            _buyCount++;
        }
    }
}
