using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using NUnit.Framework;
using TMPro;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 재화 표시, 가게 창, 다섯 줄짜리 정산 본문의 배치 실수를 화면을 보지 않고 잡는다. 전부 [정지] 다.
    /// UI_Hud 는 Screen Space Overlay 라 월드 좌표가 곧 화면 픽셀이다. 그래서 포함, 겹침, 위아래는 월드 모서리로 비교하고,
    /// 크기는 캔버스 단위인 로컬 rect 로 잰다 (HotbarLayoutTests 와 같은 방식이다).
    /// </summary>
    public sealed class EconomyLayoutTests : SceneTestBase
    {
        // UI_Hud 의 자식 가운데 바탕 클래스에 이름이 없는 것.
        private const string ClockName = "Clock";
        private const string ScreenFaderName = "ScreenFader";

        // 재화 표시, 가게 창, 안내, 정산 패널 아래의 이름.
        private const string IconName = "Icon";
        private const string LabelName = "Label";
        private const string PlateName = "Plate";
        private const string BlockerName = "Blocker";
        private const string TitleName = "Title";
        private const string PriceIconName = "PriceIcon";
        private const string PriceName = "Price";
        private const string BodyName = "Body";
        private const string HintName = "Hint";

        // 재화 글자가 보일 수 있는 가장 넓은 값 (재화의 상한)과, 줄의 값 글자를 넉넉히 잡은 세 자리.
        private const string WidestCoinsText = "999999";
        private const string WidestPriceText = "999";

        // 정산 본문이 가장 길 때: 강제 취침의 첫 줄과 수 줄 넷. 그동안 화면은 첫 줄과 수 줄 셋이다.
        private const string LongestSleepBody =
            "Dozed off. A neighbor carried you home.\nHarvested: 792\nCrops grew: 26\nShipped: 792\nEarned: 999999";
        private const string LongestAwayBody = "3 days passed.\nCrops grew: 26\nShipped: 792\nEarned: 999999";

        // 가게 창의 줄 수. 빌더가 만드는 수와 같다.
        private const int ShopRowCount = 3;

        // 봄에는 셋째 줄이 꺼져 있다. 세 줄이 다 쓰이는 가을에서 본다.
        private const int MorningMinute = 360;

        // 가게 창 아래에서 탭을 받는 것의 수: 가림막 하나, Close 버튼 하나, 줄마다의 Buy 버튼 셋.
        private const int ShopTapTargetCount = 8;

        // 월드 모서리를 비교할 때 봐주는 오차 (화면 픽셀).
        private const float LayoutTolerance = 0.5f;

        // 화면 위 가운데.
        private const float TopCenterX = 0.5f;
        private const float TopCenterY = 1f;

        // 재화 표시의 오른변과 캔버스의 오른변 사이에 남아야 하는 여백 (캔버스 너비에 대한 비율). 모서리에 붙지 않는다.
        private const float MinRightMarginRatio = 0.1f;

        // 버튼이 이보다 작으면 손가락으로 누르기 어렵다 (캔버스 단위. 빌더의 값은 Buy 240 x 110, 여러 개 180 x 110, Close 240 x 96 이다).
        private const float MinBuyButtonWidth = 240f;
        private const float MinBuyButtonHeight = 100f;
        private const float MinBuyManyButtonWidth = 160f;

        // 줄의 Buy 와 여러 개 버튼 사이에 남아야 하는 틈 (캔버스 단위). 하나를 누르려다 열 개를 사지 않는다.
        private const float MinBuyButtonsGap = 30f;
        private const float Half = 0.5f;
        private const float MinCloseButtonWidth = 200f;
        private const float MinCloseButtonHeight = 88f;

        // GetWorldCorners 가 채우는 순서: 왼쪽 아래, 왼쪽 위, 오른쪽 위, 오른쪽 아래.
        private const int CornerCount = 4;
        private const int BottomLeft = 0;
        private const int TopLeft = 1;
        private const int TopRight = 2;

        [UnityTest]
        public IEnumerator Hud_Coins_SitsRightOfClockAtSameHeight()
        {
            yield return LoadGameFrozen();
            RectTransform coins = FindHudChild(CoinsName);
            RectTransform clock = FindHudChild(ClockName);
            Assert.IsTrue(coins == CoinsDisplay.transform, "UI_Hud/" + CoinsName + " 이 재화 표시가 아니다");

            var topCenter = new Vector2(TopCenterX, TopCenterY);
            Assert.AreEqual(topCenter, coins.anchorMin, CoinsName + " 의 anchorMin");
            Assert.AreEqual(topCenter, coins.anchorMax, CoinsName + " 의 anchorMax");

            Canvas.ForceUpdateCanvases();
            var coinsCorners = new Vector3[CornerCount];
            var clockCorners = new Vector3[CornerCount];
            var canvasCorners = new Vector3[CornerCount];
            coins.GetWorldCorners(coinsCorners);
            clock.GetWorldCorners(clockCorners);
            FindHudCanvas().GetWorldCorners(canvasCorners);

            // 시계의 오른쪽 옆에 같은 높이로 놓인다.
            Assert.GreaterOrEqual(
                coinsCorners[BottomLeft].x, clockCorners[TopRight].x - LayoutTolerance, CoinsName + " 가 " + ClockName + " 와 겹친다");
            Assert.AreEqual(clockCorners[TopLeft].y, coinsCorners[TopLeft].y, LayoutTolerance, CoinsName + " 의 윗변이 " + ClockName + " 과 다르다");
            Assert.AreEqual(
                clockCorners[BottomLeft].y, coinsCorners[BottomLeft].y, LayoutTolerance, CoinsName + " 의 아랫변이 " + ClockName + " 과 다르다");

            // 캔버스 안이고 모서리에 붙지 않는다 (가로 화면의 둥근 모서리와 노치를 피한다).
            AssertRectsInsideCanvas(coins);
            float canvasWidth = canvasCorners[TopRight].x - canvasCorners[BottomLeft].x;
            Assert.Greater(
                canvasCorners[TopRight].x - coinsCorners[TopRight].x,
                canvasWidth * MinRightMarginRatio,
                CoinsName + " 가 캔버스의 오른쪽 모서리에 너무 가깝다");

            // 판, 동전 그림, 숫자 가운데 어느 것도 탭을 가리지 않는다. 꺼져 있는 것까지 본다.
            Graphic[] graphics = coins.GetComponentsInChildren<Graphic>(true);
            Assert.Greater(graphics.Length, 0, CoinsName + " 아래에 그려지는 것이 하나도 없다");
            for (int i = 0; i < graphics.Length; i++)
            {
                Assert.IsFalse(graphics[i].raycastTarget, CoinsName + " 의 " + graphics[i].name + " 이 탭을 가린다");
            }
        }

        [UnityTest]
        public IEnumerator Hud_CoinsLabel_FitsMaxCoins()
        {
            yield return LoadGameFrozen();
            RectTransform coins = FindHudChild(CoinsName);
            var icon = (RectTransform)FindChild(coins, IconName);
            TMP_Text label = FindText(coins, LabelName);
            Assert.AreEqual(
                PlayModeTestHelpers.MaxCoins.ToString(CultureInfo.InvariantCulture), WidestCoinsText, "전제: 가장 넓은 글자가 재화의 상한이다");
            string shownText = label.text;

            Canvas.ForceUpdateCanvases();
            AssertTextFits(label, WidestCoinsText, CoinsName + "/" + LabelName);

            // 동전 그림의 오른쪽에 숫자가 놓인다.
            var iconCorners = new Vector3[CornerCount];
            var labelCorners = new Vector3[CornerCount];
            icon.GetWorldCorners(iconCorners);
            label.rectTransform.GetWorldCorners(labelCorners);
            Assert.LessOrEqual(
                iconCorners[TopRight].x, labelCorners[BottomLeft].x + LayoutTolerance, IconName + " 과 " + LabelName + " 이 겹친다");

            label.text = shownText;
        }

        [UnityTest]
        public IEnumerator Hud_Children_KeepShopBetweenHotbarAndNotice()
        {
            yield return LoadGameFrozen();

            // 자식 순서가 그리는 순서다. 가게 창은 핫바 위에 그려져 탭을 가로채고, 가게에서 뜬 안내는 창 위에 그려진다.
            string[] drawOrder =
            {
                ClockName, CoinsName, HotbarName, ShopName, NoticeName, ScreenFaderName, SleepConfirmName, DaySummaryName,
            };
            int previousIndex = FindHudChild(drawOrder[0]).GetSiblingIndex();
            for (int i = 1; i < drawOrder.Length; i++)
            {
                int index = FindHudChild(drawOrder[i]).GetSiblingIndex();
                Assert.Less(previousIndex, index, drawOrder[i - 1] + " 는 " + drawOrder[i] + " 보다 먼저 그려져야 한다");
                previousIndex = index;
            }
        }

        [UnityTest]
        public IEnumerator Shop_Window_SitsBetweenNoticeAndClockInsideCanvas()
        {
            yield return LoadGameFrozen();
            Cycle.SetTime(PlayModeTestHelpers.FirstAutumnDay, MorningMinute);
            RectTransform clock = FindHudChild(ClockName);
            RectTransform notice = FindHudChild(NoticeName);
            Transform plate = FindChild(notice, PlateName);
            Transform content = FindChild(FindHudChild(ShopName), ShopContentName);
            var window = (RectTransform)FindChild(content, ShopWindowName);
            TMP_Text coinsLabel = FindText(window, CoinsName + "/" + LabelName);
            Assert.IsFalse(content.gameObject.activeSelf, "전제: 가게 창의 내용은 꺼진 채로 시작한다");
            Assert.IsFalse(plate.gameObject.activeSelf, "전제: 안내의 판은 꺼진 채로 시작한다");

            var prices = new TMP_Text[ShopRowCount];
            var shownPrices = new string[ShopRowCount];
            for (int i = 0; i < ShopRowCount; i++)
            {
                prices[i] = FindText(ShopRow(i), PriceName);
                shownPrices[i] = prices[i].text;
            }

            string shownCoins = coinsLabel.text;

            // 꺼져 있는 창과 안내의 판을 잠깐 켜서 보고 다시 끈다. 사이에 프레임을 넘기지 않는다.
            content.gameObject.SetActive(true);
            plate.gameObject.SetActive(true);
            try
            {
                Canvas.ForceUpdateCanvases();
                AssertRectsInsideCanvas(window);

                // 창은 안내의 위, 시계의 아래에 놓인다. 가게에서 뜬 안내와 시계가 창에 가려지지 않는다.
                var windowCorners = new Vector3[CornerCount];
                var noticeCorners = new Vector3[CornerCount];
                var clockCorners = new Vector3[CornerCount];
                window.GetWorldCorners(windowCorners);
                notice.GetWorldCorners(noticeCorners);
                clock.GetWorldCorners(clockCorners);
                Assert.GreaterOrEqual(
                    windowCorners[BottomLeft].y, noticeCorners[TopLeft].y - LayoutTolerance, ShopWindowName + " 가 " + NoticeName + " 와 겹친다");
                Assert.LessOrEqual(
                    windowCorners[TopLeft].y, clockCorners[BottomLeft].y + LayoutTolerance, ShopWindowName + " 가 " + ClockName + " 과 겹친다");

                // 가진 재화는 상한까지, 값은 세 자리까지 넘치지 않는다.
                AssertTextFits(coinsLabel, WidestCoinsText, ShopWindowName + "/" + CoinsName + "/" + LabelName);
                for (int i = 0; i < ShopRowCount; i++)
                {
                    AssertTextFits(prices[i], WidestPriceText, RowName(i) + "/" + PriceName);
                }
            }
            finally
            {
                coinsLabel.text = shownCoins;
                for (int i = 0; i < ShopRowCount; i++)
                {
                    prices[i].text = shownPrices[i];
                }

                plate.gameObject.SetActive(false);
                content.gameObject.SetActive(false);
            }
        }

        [UnityTest]
        public IEnumerator Shop_Rows_AreThreeWithIconPriceAndBuyButtonWithoutOverlap()
        {
            yield return LoadGameFrozen();
            Cycle.SetTime(PlayModeTestHelpers.FirstAutumnDay, MorningMinute);
            Transform content = FindChild(FindHudChild(ShopName), ShopContentName);
            var window = (RectTransform)FindChild(content, ShopWindowName);

            // 창의 자식은 제목, 가진 재화, Close 버튼, 그리고 줄 셋이다. 이 순서가 그리는 순서다.
            string[] headerNames = { TitleName, CoinsName, CloseButtonName };
            Assert.AreEqual(headerNames.Length + ShopRowCount, window.childCount, ShopWindowName + " 의 자식 수");
            for (int i = 0; i < headerNames.Length; i++)
            {
                Assert.AreEqual(
                    headerNames[i], window.GetChild(i).name, ShopWindowName + " 의 " + i.ToString(CultureInfo.InvariantCulture) + " 번째 자식");
            }

            // 꺼져 있는 창을 잠깐 켜서 보고 다시 끈다. 사이에 프레임을 넘기지 않는다.
            content.gameObject.SetActive(true);
            try
            {
                Canvas.ForceUpdateCanvases();
                var windowCorners = new Vector3[CornerCount];
                var rowCorners = new Vector3[CornerCount];
                var buyCorners = new Vector3[CornerCount];
                window.GetWorldCorners(windowCorners);
                var buyManyCorners = new Vector3[CornerCount];
                string[] rowChildNames = { IconName, PriceIconName, PriceName, BuyManyButtonName, BuyButtonName };
                float previousBottom = 0f;
                for (int i = 0; i < ShopRowCount; i++)
                {
                    int childIndex = headerNames.Length + i;
                    Transform child = window.GetChild(childIndex);
                    Assert.AreEqual(
                        RowName(i), child.name, ShopWindowName + " 의 " + childIndex.ToString(CultureInfo.InvariantCulture) + " 번째 자식");
                    Assert.IsTrue(child == ShopRow(i), child.name + " 이 바탕 클래스가 찾는 줄과 다르다");

                    // 줄마다 아이콘, 동전 그림, 값, 여러 개 버튼, Buy 버튼이 이 순서로 있다 (M11 R2: 여러 개가 왼쪽).
                    Assert.AreEqual(rowChildNames.Length, child.childCount, child.name + " 의 자식 수");
                    for (int j = 0; j < rowChildNames.Length; j++)
                    {
                        Assert.AreEqual(
                            rowChildNames[j], child.GetChild(j).name, child.name + " 의 " + j.ToString(CultureInfo.InvariantCulture) + " 번째 자식");
                    }

                    Assert.IsTrue(FindChild(child, IconName).TryGetComponent(out Image _), child.name + "/" + IconName + " 에 Image 가 없다");
                    FindText(child, PriceName);

                    // 포함과 겹침은 월드 모서리(화면 픽셀)로 본다. 줄은 위에서 아래로 놓인다.
                    var row = (RectTransform)child;
                    row.GetWorldCorners(rowCorners);
                    AssertCornersInside(rowCorners, windowCorners, child.name, ShopWindowName);
                    if (i > 0)
                    {
                        Assert.LessOrEqual(
                            rowCorners[TopLeft].y, previousBottom + LayoutTolerance, RowName(i - 1) + " 과 " + child.name + " 이 겹친다");
                    }

                    previousBottom = rowCorners[BottomLeft].y;

                    var buy = (RectTransform)FindChild(child, BuyButtonName);
                    Assert.IsTrue(buy.TryGetComponent(out Button _), child.name + "/" + BuyButtonName + " 에 Button 이 없다");
                    buy.GetWorldCorners(buyCorners);
                    AssertCornersInside(buyCorners, rowCorners, child.name + "/" + BuyButtonName, child.name);

                    // 크기는 로컬 rect(캔버스 단위)로 잰다.
                    Assert.GreaterOrEqual(buy.rect.width, MinBuyButtonWidth, child.name + "/" + BuyButtonName + " 의 폭이 너무 좁다");
                    Assert.GreaterOrEqual(buy.rect.height, MinBuyButtonHeight, child.name + "/" + BuyButtonName + " 의 높이가 너무 낮다");

                    // 버튼의 바탕은 줄의 판과 다른 그림이다 (UI 키트의 강조 버튼). 같으면 켜진 버튼의 모양이 보이지 않는다.
                    Assert.IsTrue(child.TryGetComponent(out Image rowPlate), child.name + " 에 Image 가 없다");
                    Assert.IsTrue(buy.TryGetComponent(out Image buyPlate), child.name + "/" + BuyButtonName + " 에 Image 가 없다");
                    Assert.AreNotEqual(
                        rowPlate.sprite, buyPlate.sprite, child.name + "/" + BuyButtonName + " 의 바탕이 줄의 판과 같다");

                    // 여러 개 버튼은 Buy 의 왼쪽에 틈을 두고 줄 안에 있다 (M11 R2: Close 의 아래에는 Buy 가 온다). 높이는 Buy 와 같고 폭은 누름 영역의 최소보다 넓다.
                    string buyManyPath = child.name + "/" + BuyManyButtonName;
                    var buyMany = (RectTransform)FindChild(child, BuyManyButtonName);
                    Assert.IsTrue(buyMany.TryGetComponent(out Button _), buyManyPath + " 에 Button 이 없다");
                    buyMany.GetWorldCorners(buyManyCorners);
                    AssertCornersInside(buyManyCorners, rowCorners, buyManyPath, child.name);
                    Assert.GreaterOrEqual(buyMany.rect.width, MinBuyManyButtonWidth, buyManyPath + " 의 폭이 너무 좁다");
                    Assert.GreaterOrEqual(buyMany.rect.height, MinBuyButtonHeight, buyManyPath + " 의 높이가 너무 낮다");
                    float gap = buy.anchoredPosition.x - (buy.rect.width * Half) - (buyMany.anchoredPosition.x + (buyMany.rect.width * Half));
                    Assert.GreaterOrEqual(gap, MinBuyButtonsGap, buyManyPath + " 이 " + BuyButtonName + " 에 너무 붙었다");
                    Assert.IsTrue(buyMany.TryGetComponent(out Image buyManyPlate), buyManyPath + " 에 Image 가 없다");
                    Assert.AreNotEqual(rowPlate.sprite, buyManyPlate.sprite, buyManyPath + " 의 바탕이 줄의 판과 같다");
                }

                var close = (RectTransform)FindChild(window, CloseButtonName);
                Assert.IsTrue(close.TryGetComponent(out Button _), CloseButtonName + " 에 Button 이 없다");
                Assert.GreaterOrEqual(close.rect.width, MinCloseButtonWidth, CloseButtonName + " 의 폭이 너무 좁다");
                Assert.GreaterOrEqual(close.rect.height, MinCloseButtonHeight, CloseButtonName + " 의 높이가 너무 낮다");
            }
            finally
            {
                content.gameObject.SetActive(false);
            }
        }

        [UnityTest]
        public IEnumerator Shop_ContentSavedInactive_OnlyBlockerAndButtonsReceiveTaps()
        {
            yield return LoadGameFrozen();
            RectTransform shop = FindHudChild(ShopName);
            Transform content = FindChild(shop, ShopContentName);
            var blocker = (RectTransform)FindChild(content, BlockerName);
            Assert.IsTrue(shop == Shop.transform, "UI_Hud/" + ShopName + " 이 가게 창이 아니다");

            // 루트는 늘 켜져 버스를 듣고, 창의 내용만 꺼진 채로 저장돼 있다.
            Assert.IsTrue(shop.gameObject.activeSelf, ShopName + " 은 켜져 있어야 한다 (닫혀 있어도 재화를 듣는다)");
            Assert.IsFalse(content.gameObject.activeSelf, ShopContentName + " 는 꺼진 채로 시작한다");

            // 가림막은 핫바와 월드 탭을 막고, Close 와 줄마다의 Buy 는 버튼이다.
            var tapTargets = new List<Graphic>();
            tapTargets.Add(RequireTapTarget(blocker));
            tapTargets.Add(RequireTapTarget(FindChild(content, ShopWindowName + "/" + CloseButtonName)));
            for (int i = 0; i < ShopRowCount; i++)
            {
                tapTargets.Add(RequireTapTarget(FindChild(ShopRow(i), BuyButtonName)));
                tapTargets.Add(RequireTapTarget(FindChild(ShopRow(i), BuyManyButtonName)));
            }

            // 그 밖의 것(창의 판, 줄의 판, 그림, 글자)은 탭을 가리지 않는다. 꺼져 있는 것까지 본다.
            Graphic[] graphics = shop.GetComponentsInChildren<Graphic>(true);
            int receivingCount = 0;
            for (int i = 0; i < graphics.Length; i++)
            {
                if (!graphics[i].raycastTarget)
                {
                    continue;
                }

                receivingCount++;
                Assert.IsTrue(
                    tapTargets.Contains(graphics[i]),
                    "가림막과 버튼이 아닌 것이 탭을 받는다: " + graphics[i].transform.parent.name + "/" + graphics[i].name);
            }

            Assert.AreEqual(ShopTapTargetCount, receivingCount, "탭을 받는 것은 가림막 하나, Close 하나, 줄마다의 Buy 와 여러 개 버튼 여섯뿐이다");

            // 꺼져 있는 창을 잠깐 켜서 보고 다시 끈다. 사이에 프레임을 넘기지 않는다.
            content.gameObject.SetActive(true);
            try
            {
                // 가림막은 화면 전체를 덮는다. 창 밖의 어디를 눌러도 월드로 새지 않는다.
                Canvas.ForceUpdateCanvases();
                var blockerCorners = new Vector3[CornerCount];
                var canvasCorners = new Vector3[CornerCount];
                blocker.GetWorldCorners(blockerCorners);
                FindHudCanvas().GetWorldCorners(canvasCorners);
                for (int i = 0; i < CornerCount; i++)
                {
                    string corner = BlockerName + " 의 " + i.ToString(CultureInfo.InvariantCulture) + " 번째 모서리가 캔버스와 다르다";
                    Assert.AreEqual(canvasCorners[i].x, blockerCorners[i].x, LayoutTolerance, corner + " (x)");
                    Assert.AreEqual(canvasCorners[i].y, blockerCorners[i].y, LayoutTolerance, corner + " (y)");
                }
            }
            finally
            {
                content.gameObject.SetActive(false);
            }
        }

        [UnityTest]
        public IEnumerator Summary_Body_FitsFiveLinesBetweenTitleAndHint()
        {
            yield return LoadGameFrozen();
            Transform panel = SummaryPanel.transform;
            TMP_Text title = FindText(panel, TitleName);
            TMP_Text body = FindText(panel, BodyName);
            var hint = (RectTransform)FindChild(panel, HintName);
            Assert.IsFalse(panel.gameObject.activeSelf, "전제: 정산 패널은 꺼진 채로 시작한다");
            string shownTitle = title.text;
            string shownBody = body.text;

            // 꺼져 있는 패널을 잠깐 켜서 보고 다시 끈다. 사이에 프레임을 넘기지 않는다.
            panel.gameObject.SetActive(true);
            try
            {
                Canvas.ForceUpdateCanvases();

                // 하루 정산의 가장 긴 본문: 첫 줄과 수 줄 넷. 어느 줄도 접히지 않고 세로로 넘치지 않는다.
                AssertTextFits(body, LongestSleepBody, DaySummaryName + "/" + BodyName);

                // 본문은 제목의 아래, 힌트의 위에 놓인다.
                var titleCorners = new Vector3[CornerCount];
                var bodyCorners = new Vector3[CornerCount];
                var hintCorners = new Vector3[CornerCount];
                title.rectTransform.GetWorldCorners(titleCorners);
                body.rectTransform.GetWorldCorners(bodyCorners);
                hint.GetWorldCorners(hintCorners);
                Assert.LessOrEqual(
                    bodyCorners[TopLeft].y, titleCorners[BottomLeft].y + LayoutTolerance, BodyName + " 가 " + TitleName + " 과 겹친다");
                Assert.GreaterOrEqual(
                    bodyCorners[BottomLeft].y, hintCorners[TopLeft].y - LayoutTolerance, BodyName + " 가 " + HintName + " 와 겹친다");
                AssertRectsInsideCanvas((RectTransform)panel);

                // 그동안 화면의 제목과 본문.
                AssertTextFits(title, AwayTitle, DaySummaryName + "/" + TitleName);
                AssertTextFits(body, LongestAwayBody, DaySummaryName + "/" + BodyName);
            }
            finally
            {
                title.text = shownTitle;
                body.text = shownBody;
                panel.gameObject.SetActive(false);
            }
        }

        private static string RowName(int row)
        {
            return ShopRowNamePrefix + row.ToString(CultureInfo.InvariantCulture);
        }

        private static RectTransform FindHudCanvas()
        {
            GameObject canvasObject = GameObject.Find(HudCanvasName);
            Assert.IsTrue(canvasObject != null, "게임 씬에 캔버스가 없다: " + HudCanvasName);
            Assert.IsTrue(canvasObject.TryGetComponent(out Canvas canvas), HudCanvasName + " 에 Canvas 가 없다");
            return (RectTransform)canvas.rootCanvas.transform;
        }

        // UI_Hud 의 자식을 이름으로 찾는다. 꺼져 있어도 찾는다.
        private static RectTransform FindHudChild(string childName)
        {
            return (RectTransform)FindChild(FindHudCanvas(), childName);
        }

        // 꺼져 있는 자식도 찾는다. childPath 는 "Window/CloseButton" 처럼 여러 단계여도 된다.
        private static Transform FindChild(Transform parent, string childPath)
        {
            Transform child = parent.Find(childPath);
            Assert.IsTrue(child != null, parent.name + " 아래에 없다: " + childPath);
            return child;
        }

        private static TMP_Text FindText(Transform parent, string childPath)
        {
            Transform child = FindChild(parent, childPath);
            Assert.IsTrue(child.TryGetComponent(out TMP_Text text), parent.name + "/" + childPath + " 에 글자가 없다");
            return text;
        }

        // 탭을 받아야 하는 것: 그 오브젝트에 Graphic 이 있고 raycastTarget 이 켜져 있어야 한다.
        private static Graphic RequireTapTarget(Transform target)
        {
            Assert.IsTrue(target.TryGetComponent(out Graphic graphic), target.name + " 에 Graphic 이 없다");
            Assert.IsTrue(graphic.raycastTarget, target.name + " 이 탭을 받지 않는다");
            return graphic;
        }

        // 글자를 넣고 다시 그려, 세로로 넘치지 않고 가장 긴 줄이 사각형의 폭에 들어가는지 본다 (줄바꿈이 켜져 있어도 줄이 접히지 않는다).
        // 켜져 있는 글자에만 쓴다. 넣은 글자는 부른 쪽이 되돌린다.
        private static void AssertTextFits(TMP_Text text, string shownText, string path)
        {
            text.text = shownText;
            text.ForceMeshUpdate();
            Assert.IsFalse(text.isTextOverflowing, path + " 이 세로로 넘친다: " + shownText);
            Assert.LessOrEqual(
                text.GetPreferredValues().x, text.rectTransform.rect.width + LayoutTolerance, path + " 이 가로로 넘친다: " + shownText);
        }

        // root 와 그 아래의 모든 RectTransform 의 네 모서리가 루트 캔버스 안이어야 한다. 꺼져 있는 것까지 본다.
        private static void AssertRectsInsideCanvas(RectTransform root)
        {
            RectTransform canvas = FindHudCanvas();
            var canvasCorners = new Vector3[CornerCount];
            var corners = new Vector3[CornerCount];
            canvas.GetWorldCorners(canvasCorners);

            RectTransform[] rects = root.GetComponentsInChildren<RectTransform>(true);
            Assert.Greater(rects.Length, 0, root.name + " 에 RectTransform 이 없다");
            for (int i = 0; i < rects.Length; i++)
            {
                rects[i].GetWorldCorners(corners);
                AssertCornersInside(corners, canvasCorners, rects[i].name, canvas.name);
            }
        }

        // inner 의 네 모서리가 outer 의 왼쪽 아래와 오른쪽 위 사이에 있어야 한다 (둘 다 돌지 않은 사각형이다).
        private static void AssertCornersInside(Vector3[] inner, Vector3[] outer, string innerName, string outerName)
        {
            string prefix = innerName + " 이 " + outerName + " 의 ";
            for (int i = 0; i < inner.Length; i++)
            {
                Assert.GreaterOrEqual(inner[i].x, outer[BottomLeft].x - LayoutTolerance, prefix + "왼쪽으로 나간다");
                Assert.LessOrEqual(inner[i].x, outer[TopRight].x + LayoutTolerance, prefix + "오른쪽으로 나간다");
                Assert.GreaterOrEqual(inner[i].y, outer[BottomLeft].y - LayoutTolerance, prefix + "아래로 나간다");
                Assert.LessOrEqual(inner[i].y, outer[TopRight].y + LayoutTolerance, prefix + "위로 나간다");
            }
        }
    }
}
