using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.UI;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;
using TMPro;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 축제 창과 HUD 의 깃발, 축제의 안내의 배치 실수를 화면을 보지 않고 잡는다. 전부 [정지] 다.
    /// UI_Hud 는 Screen Space Overlay 라 월드 좌표가 곧 화면 픽셀이다. 그래서 포함과 겹침은 월드 모서리로 비교하고,
    /// 크기는 캔버스 단위인 로컬 rect 로 잰다 (AlmanacLayoutTests 와 같은 방식이다).
    /// 창의 내용은 꺼진 채로 저장돼 있다. 닫힌 창을 재는 테스트는 잠깐 켜서 재고 다시 끈다.
    /// </summary>
    public sealed class FestivalLayoutTests : SceneTestBase
    {
        private const string ClockName = "Clock";
        private const string CookingSectionId = "cooking";

        // 축제 창 아래의 이름.
        private const string ContentName = "Content";
        private const string WindowName = "Window";
        private const string TitleName = "Title";
        private const string TicketsName = "Tickets";
        private const string EntryRootName = "EntryRoot";
        private const string ResultRootName = "ResultRoot";
        private const string HintName = "Hint";
        private const string FooterName = "Footer";
        private const string IconName = "Icon";
        private const string PointsName = "Points";
        private const string CountName = "Count";
        private const string RankName = "Rank";
        private const string NameName = "Name";
        private const string ScoreName = "Score";
        private const string RewardName = "Reward";
        private const string CostIconName = "CostIcon";
        private const string CostName = "Cost";
        private const string LabelName = "Label";

        // 안내 아래의 판과, 판의 양쪽 여백의 합 (px). 글자의 폭의 한계는 판의 폭에서 이것을 뺀 528 이다.
        private const string PlateName = "Plate";
        private const float PlatePadding = 32f;

        // 창의 칸과 줄의 수. 빌더가 만드는 수와 같다.
        private const int EntryCapacity = 6;
        private const int ResultCapacity = 4;
        private const int PrizeCapacity = 2;

        // 칸이 이보다 낮으면 손가락으로 누르기 어렵다. Buy 는 가구 창의 버튼과 같은 크기 이상이어야 한다 (캔버스 단위).
        private const float MinEntryHeight = 96f;
        private const float MinBuyWidth = 200f;
        private const float MinBuyHeight = 110f;

        // 제목의 왼변은 첫 출품 칸의 왼변에서 이만큼까지 안쪽이다 (캔버스 단위). 가게의 가구는 계절마다 둘, 모두 여덟이다.
        private const float MaxTitleInset = 32f;
        private const int FestivalFurnitureCount = 8;

        // 가장 길쭉한 화면(19.5:9)의 캔버스 높이와 가장 좁은 화면(4:3)의 캔버스 폭, 시계의 위 여백과 높이 (캔버스 단위).
        private const float TallestScreenCanvasHeight = 978.9f;
        private const float NarrowestScreenCanvasWidth = 1662.77f;
        private const float ClockTopMargin = 24f;
        private const float ClockHeight = 84f;

        // 월드 모서리를 비교할 때 봐주는 오차 (화면 픽셀).
        private const float LayoutTolerance = 0.5f;

        // GetWorldCorners 가 채우는 순서: 왼쪽 아래, 왼쪽 위, 오른쪽 위, 오른쪽 아래.
        private const int CornerCount = 4;
        private const int BottomLeft = 0;
        private const int TopLeft = 1;
        private const int TopRight = 2;
        private const int BottomRight = 3;

        // 상자에 넣어 보는 가장 넓은 글자.
        private const string PickHintText = "Pick an entry";
        private const string EmptyHintText = "Nothing to enter";
        private const string WidestTickets = "99";
        private const string WidestScore = "360";
        private const string WidestCount = "x99";
        private const string WidestReward = "+12";
        private const string WidestName = "Kkami";
        private const string FooterText = "Today only";
        private const string EnterText = "Enter";
        private const string BuyText = "Buy";
        private const string CloseText = "Close";

        // 안내의 글자. 가장 넓은 것은 겨울의 전날 안내다.
        private const string NextSpringText = "Next fair: Spring 20";
        private const string NextSummerText = "Next fair: Summer 20";
        private const string NextAutumnText = "Next fair: Autumn 20";
        private const string NextWinterText = "Next fair: Winter 20";
        // 영어 글꼴에 따라 다르다: LiberationSans 면 "Snow Feast tomorrow", Jua(UI 키트 시안 B) 면 이것이다.
        private const string WidestNoticeText = "Sprout Fair tomorrow";
        private const int FairDayOfSeason = 20;
        private const int CheapCost = 8;

        // 판을 비우는 긴 걸음과 기다리는 안내를 띄우는 걸음 (초).
        private const float ClearSeconds = 60f;
        private const float Tick = 0.01f;

        // 보이는 ASCII 의 범위.
        private const char FirstPrintableAscii = ' ';
        private const char LastPrintableAscii = '~';

        // 봄 가방: Carrot 3, Catnip 2, Radish 1, FishingRod 1 (M11 S6: 출품할 수 없는 도구 칸. 호미 대신 낚싯대). 봄 축제의 출품 목록에서 Carrot 은 칸 2 다.
        private const string CarrotItemId = "Carrot";
        private const string CatnipItemId = "Catnip";
        private const string RadishItemId = "Radish";
        private const int NoSelectedIndex = -1;
        private const int CarrotCount = 3;
        private const int CatnipCount = 2;
        private const int CarrotEntry = 2;

        [UnityTest]
        public IEnumerator Window_AtCurrentAspect_FitsInsideCanvasAboveNotice()
        {
            yield return LoadGameFrozen();
            RectTransform notice = FindHudChild(NoticeName);
            Transform content = FindChild(FestivalWindow.transform, ContentName);
            var window = (RectTransform)FindChild(content, WindowName);
            var furniture = (RectTransform)FindChild(FurnitureWindow.transform, ContentName + "/" + WindowName);
            Assert.IsTrue(FindHudChild(FestivalName) == FestivalWindow.transform, "UI_Hud/" + FestivalName + " 이 축제 창이 아니다");
            Assert.IsFalse(content.gameObject.activeSelf, "전제: 축제 창의 내용은 꺼진 채로 시작한다");

            // 꺼져 있는 창을 잠깐 켜서 보고 다시 끈다. 사이에 프레임을 넘기지 않는다. 꺼져 있는 결과의 줄까지 본다.
            content.gameObject.SetActive(true);
            try
            {
                Canvas.ForceUpdateCanvases();
                AssertRectsInsideCanvas(window);

                // 창은 안내의 위에 놓인다. 축제의 안내가 창에 가려지지 않는다.
                var windowCorners = new Vector3[CornerCount];
                var noticeCorners = new Vector3[CornerCount];
                window.GetWorldCorners(windowCorners);
                notice.GetWorldCorners(noticeCorners);
                Assert.GreaterOrEqual(
                    windowCorners[BottomLeft].y, noticeCorners[TopRight].y - LayoutTolerance, WindowName + " 가 " + NoticeName + " 와 겹친다");
            }
            finally
            {
                content.gameObject.SetActive(false);
            }

            // 가구 창과 같은 자리, 같은 크기다.
            Assert.AreEqual(furniture.anchorMin, window.anchorMin, "창의 앵커(최소)가 가구 창과 다르다");
            Assert.AreEqual(furniture.anchorMax, window.anchorMax, "창의 앵커(최대)가 가구 창과 다르다");
            Assert.AreEqual(furniture.pivot, window.pivot, "창의 피벗이 가구 창과 다르다");
            Assert.AreEqual(furniture.anchoredPosition, window.anchoredPosition, "창의 자리가 가구 창과 다르다");
            Assert.AreEqual(furniture.sizeDelta, window.sizeDelta, "창의 크기가 가구 창과 다르다");

            // 이 실행의 화면비가 아닌 화면도 로컬 값으로 고정한다: 가장 길쭉한 화면에서 창의 윗변이 시계의 아랫변 아래고,
            // 가장 좁은 화면에서 창의 폭이 캔버스 안이다. 창은 아랫변에 앵커와 피벗이 있다.
            Assert.LessOrEqual(
                window.anchoredPosition.y + window.rect.height,
                TallestScreenCanvasHeight - ClockTopMargin - ClockHeight,
                WindowName + " 의 윗변이 길쭉한 화면의 시계와 겹친다");
            Assert.LessOrEqual(window.rect.width, NarrowestScreenCanvasWidth, WindowName + " 의 폭이 좁은 화면을 넘는다");
        }

        [UnityTest]
        public IEnumerator Window_EntryCells_DoNotOverlapAndFitLeftHalf()
        {
            yield return LoadGameFrozen();
            Transform content = FindChild(FestivalWindow.transform, ContentName);
            var window = (RectTransform)FindChild(content, WindowName);
            Transform entryRoot = FindChild(window, EntryRootName);
            Assert.AreEqual(EntryCapacity, FestivalWindow.EntryCapacity, "창의 출품 칸의 수");
            Assert.IsTrue(entryRoot.gameObject.activeSelf, "전제: 출품 쪽은 켜진 채로 저장돼 있다");

            List<string> entryNames = Names(FestivalEntryNamePrefix, EntryCapacity);
            var partNames = new List<string> { IconName, PointsName, CountName };

            // 꺼져 있는 창을 잠깐 켜서 보고 다시 끈다. 사이에 프레임을 넘기지 않는다.
            content.gameObject.SetActive(true);
            try
            {
                Canvas.ForceUpdateCanvases();
                var windowCorners = new Vector3[CornerCount];
                window.GetWorldCorners(windowCorners);
                float middle = MiddleX(windowCorners);
                Vector3[] title = Corners(window, TitleName);
                Vector3[] close = Corners(window, CloseButtonName);

                // 여섯 칸은 창 안, 왼쪽 절반 안이고 서로도 머리와도 겹치지 않는다.
                Vector3[][] entries = CollectCorners(entryRoot, entryNames, windowCorners, WindowName);
                AssertNoOverlap(entries, entryNames, string.Empty);
                float lowestEntryBottom = entries[0][BottomLeft].y;
                for (int i = 0; i < entries.Length; i++)
                {
                    Assert.LessOrEqual(
                        entries[i][TopRight].x, middle + LayoutTolerance, entryNames[i] + " 이 창의 오른쪽 절반으로 넘어간다");
                    Assert.IsFalse(Overlaps(entries[i], title), entryNames[i] + " 이 " + TitleName + " 과 겹친다");
                    Assert.IsFalse(Overlaps(entries[i], close), entryNames[i] + " 이 " + CloseButtonName + " 과 겹친다");
                    lowestEntryBottom = Mathf.Min(lowestEntryBottom, entries[i][BottomLeft].y);

                    // 그림과 두 글자는 칸 안에 있다.
                    CollectCorners(FindChild(entryRoot, entryNames[i]), partNames, entries[i], entryNames[i]);
                }

                // 힌트와 Enter 는 칸의 아래, 왼쪽 절반 안이고 서로 겹치지 않는다.
                var bottomNames = new List<string> { HintName, EnterButtonName };
                Vector3[][] bottom = CollectCorners(entryRoot, bottomNames, windowCorners, WindowName);
                AssertNoOverlap(bottom, bottomNames, string.Empty);
                for (int i = 0; i < bottom.Length; i++)
                {
                    Assert.LessOrEqual(
                        bottom[i][TopRight].x, middle + LayoutTolerance, bottomNames[i] + " 이 창의 오른쪽 절반으로 넘어간다");
                    Assert.LessOrEqual(
                        bottom[i][TopRight].y, lowestEntryBottom + LayoutTolerance, bottomNames[i] + " 이 출품 칸의 아래에 있지 않다");
                }
            }
            finally
            {
                content.gameObject.SetActive(false);
            }

            // 크기는 로컬 rect(캔버스 단위)로 잰다. 꺼져 있어도 같다.
            for (int i = 0; i < entryNames.Count; i++)
            {
                var entry = (RectTransform)FindChild(entryRoot, entryNames[i]);
                Assert.IsTrue(entry.TryGetComponent(out Button _), entryNames[i] + " 에 Button 이 없다");
                Assert.GreaterOrEqual(entry.rect.height, MinEntryHeight, entryNames[i] + " 의 높이가 너무 낮다");
            }
        }

        [UnityTest]
        public IEnumerator Window_ResultRows_FitLeftHalfBelowHeader()
        {
            yield return LoadFestivalAtBooth(
                true, PlayModeTestHelpers.SpringFairDay, PlayModeTestHelpers.FairOpenMinute, SpringBag(), null);
            yield return OpenFestival();
            EnterCarrot();

            Transform content = FindChild(FestivalWindow.transform, ContentName);
            var window = (RectTransform)FindChild(content, WindowName);
            Transform resultRoot = FindChild(window, ResultRootName);
            Assert.AreEqual(ResultCapacity, FestivalWindow.ResultCapacity, "창의 결과 줄의 수");
            Assert.IsTrue(resultRoot.gameObject.activeInHierarchy, "출품했는데 결과의 줄들이 꺼져 있다");

            List<string> rowNames = Names(FestivalResultNamePrefix, ResultCapacity);
            var partNames = new List<string> { RankName, NameName, ScoreName, RewardName };
            var rewardPartNames = new List<string> { IconName, LabelName };

            Canvas.ForceUpdateCanvases();
            var windowCorners = new Vector3[CornerCount];
            window.GetWorldCorners(windowCorners);
            float middle = MiddleX(windowCorners);
            Vector3[] title = Corners(window, TitleName);
            Vector3[] close = Corners(window, CloseButtonName);
            float headerBottom = Mathf.Min(title[BottomLeft].y, close[BottomLeft].y);

            // 네 줄은 창 안(아랫변 포함), 왼쪽 절반 안, 머리의 아래고 서로 겹치지 않는다.
            Vector3[][] rows = CollectCorners(resultRoot, rowNames, windowCorners, WindowName);
            AssertNoOverlap(rows, rowNames, string.Empty);
            int rewardRows = 0;
            for (int i = 0; i < rows.Length; i++)
            {
                Assert.LessOrEqual(rows[i][TopRight].x, middle + LayoutTolerance, rowNames[i] + " 이 창의 오른쪽 절반으로 넘어간다");
                Assert.LessOrEqual(rows[i][TopRight].y, headerBottom + LayoutTolerance, rowNames[i] + " 이 머리의 아래에 있지 않다");

                // 등수, 이름, 점수, 보상은 줄 안에 있고 서로 겹치지 않는다. 보상은 꺼져 있는 줄에서도 자리를 잰다.
                Transform row = FindChild(resultRoot, rowNames[i]);
                Vector3[][] parts = CollectCorners(row, partNames, rows[i], rowNames[i]);
                AssertNoOverlap(parts, partNames, rowNames[i] + " 의 ");

                // 표의 그림과 "+12" 는 보상의 틀 안에 있다.
                Transform reward = FindChild(row, RewardName);
                CollectCorners(reward, rewardPartNames, parts[partNames.Count - 1], rowNames[i] + "/" + RewardName);
                if (reward.gameObject.activeSelf)
                {
                    rewardRows++;
                }
            }

            Assert.AreEqual(1, rewardRows, "보상이 켜진 줄은 플레이어의 줄 하나여야 한다");
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Window_PrizeRows_FitRightHalf()
        {
            yield return LoadGameFrozen();
            Transform content = FindChild(FestivalWindow.transform, ContentName);
            var window = (RectTransform)FindChild(content, WindowName);
            Transform entryRoot = FindChild(window, EntryRootName);
            Transform resultRoot = FindChild(window, ResultRootName);
            Assert.AreEqual(PrizeCapacity, FestivalWindow.PrizeCapacity, "창의 가게 줄의 수");

            // 오른쪽: 가게의 줄 둘과 발 글자. 이 순서가 rightNames 의 순서다.
            List<string> rightNames = Names(FestivalPrizeNamePrefix, PrizeCapacity);
            rightNames.Add(FooterName);

            // 왼쪽: 출품 칸 여섯, 힌트, Enter 와 결과의 줄 넷.
            List<string> entrySideNames = Names(FestivalEntryNamePrefix, EntryCapacity);
            entrySideNames.Add(HintName);
            entrySideNames.Add(EnterButtonName);
            List<string> resultNames = Names(FestivalResultNamePrefix, ResultCapacity);
            var partNames = new List<string> { IconName, NameName, CostIconName, CostName, BuyButtonName };

            // 꺼져 있는 창을 잠깐 켜서 보고 다시 끈다. 사이에 프레임을 넘기지 않는다. 꺼져 있는 결과의 줄도 자리를 잰다.
            content.gameObject.SetActive(true);
            try
            {
                Canvas.ForceUpdateCanvases();
                var windowCorners = new Vector3[CornerCount];
                window.GetWorldCorners(windowCorners);
                float middle = MiddleX(windowCorners);
                Vector3[] title = Corners(window, TitleName);
                Vector3[] close = Corners(window, CloseButtonName);
                float headerBottom = Mathf.Min(title[BottomLeft].y, close[BottomLeft].y);

                Vector3[][] right = CollectCorners(window, rightNames, windowCorners, WindowName);
                Vector3[][] entrySide = CollectCorners(entryRoot, entrySideNames, windowCorners, WindowName);
                Vector3[][] results = CollectCorners(resultRoot, resultNames, windowCorners, WindowName);
                AssertNoOverlap(right, rightNames, string.Empty);
                for (int i = 0; i < right.Length; i++)
                {
                    Assert.GreaterOrEqual(
                        right[i][BottomLeft].x, middle - LayoutTolerance, rightNames[i] + " 이 창의 왼쪽 절반으로 넘어간다");
                    Assert.LessOrEqual(right[i][TopRight].y, headerBottom + LayoutTolerance, rightNames[i] + " 이 머리의 아래에 있지 않다");
                    for (int other = 0; other < entrySide.Length; other++)
                    {
                        Assert.IsFalse(Overlaps(right[i], entrySide[other]), rightNames[i] + " 이 " + entrySideNames[other] + " 과 겹친다");
                    }

                    for (int other = 0; other < results.Length; other++)
                    {
                        Assert.IsFalse(Overlaps(right[i], results[other]), rightNames[i] + " 이 " + resultNames[other] + " 과 겹친다");
                    }
                }

                // 줄 안: 그림, 이름, 표의 그림, 값, Buy 가 줄 안에 있고 서로 겹치지 않는다.
                for (int i = 0; i < PrizeCapacity; i++)
                {
                    Vector3[][] parts = CollectCorners(FindChild(window, rightNames[i]), partNames, right[i], rightNames[i]);
                    AssertNoOverlap(parts, partNames, rightNames[i] + " 의 ");
                }
            }
            finally
            {
                content.gameObject.SetActive(false);
            }

            // 크기는 로컬 rect(캔버스 단위)로 잰다. 꺼져 있어도 같다.
            for (int i = 0; i < PrizeCapacity; i++)
            {
                var buy = (RectTransform)FindChild(FestivalPrize(i), BuyButtonName);
                Assert.IsTrue(buy.TryGetComponent(out Button _), rightNames[i] + " 의 " + BuyButtonName + " 에 Button 이 없다");
                Assert.GreaterOrEqual(buy.rect.width, MinBuyWidth, rightNames[i] + " 의 " + BuyButtonName + " 의 폭이 너무 좁다");
                Assert.GreaterOrEqual(buy.rect.height, MinBuyHeight, rightNames[i] + " 의 " + BuyButtonName + " 의 높이가 너무 낮다");
            }
        }

        [UnityTest]
        public IEnumerator Title_EveryFestivalName_IsLeftAlignedAndFits()
        {
            yield return LoadGameFrozen();
            Transform content = FindChild(FestivalWindow.transform, ContentName);
            Transform window = FindChild(content, WindowName);
            TMP_Text title = FindText(window, TitleName);
            Season[] seasons = { Season.Spring, Season.Summer, Season.Autumn, Season.Winter };

            // 가운데로 두면 이름의 길이마다 시작하는 자리가 달라진다. 줄을 바꾸거나 줄이지도 않는다.
            Assert.AreEqual(HorizontalAlignmentOptions.Left, title.horizontalAlignment, TitleName + " 이 왼쪽으로 붙지 않았다");
            Assert.AreEqual(TextWrappingModes.NoWrap, title.textWrappingMode, TitleName + " 이 줄을 바꾼다");
            Assert.AreEqual(TextOverflowModes.Overflow, title.overflowMode, TitleName + " 이 넘치는 글자를 줄인다");

            content.gameObject.SetActive(true);
            try
            {
                Canvas.ForceUpdateCanvases();
                for (int i = 0; i < seasons.Length; i++)
                {
                    FestivalDefinition festival = FestivalData.GetFestival(seasons[i]);
                    Assert.IsNotNull(festival, "설정에 그 계절의 축제가 없다: " + seasons[i]);
                    AssertTextFits(window, TitleName, festival.Title);
                }

                // 제목의 왼변은 첫 출품 칸의 왼변에서 조금 안쪽이다.
                Vector3[] titleCorners = Corners(window, TitleName);
                Vector3[] entryCorners = Corners(FindChild(window, EntryRootName), FestivalEntryNamePrefix + Text(0));
                float scale = window.lossyScale.x;
                Assert.GreaterOrEqual(
                    titleCorners[BottomLeft].x, entryCorners[BottomLeft].x - LayoutTolerance, TitleName + " 의 왼변이 출품 칸의 왼변보다 바깥이다");
                Assert.LessOrEqual(
                    titleCorners[BottomLeft].x,
                    entryCorners[BottomLeft].x + MaxTitleInset * scale + LayoutTolerance,
                    TitleName + " 의 왼변이 출품 칸의 왼변에서 너무 멀다");
            }
            finally
            {
                content.gameObject.SetActive(false);
            }
        }

        [UnityTest]
        public IEnumerator PrizeName_EveryFestivalFurniture_FitsNameBoxOnOneLine()
        {
            yield return LoadGameFrozen();
            Transform content = FindChild(FestivalWindow.transform, ContentName);
            Season[] seasons = { Season.Spring, Season.Summer, Season.Autumn, Season.Winter };

            content.gameObject.SetActive(true);
            try
            {
                Canvas.ForceUpdateCanvases();
                int measured = 0;
                string widestName = null;
                float widestWidth = 0f;
                float limit = 0f;
                for (int i = 0; i < seasons.Length; i++)
                {
                    FestivalDefinition festival = FestivalData.GetFestival(seasons[i]);
                    Assert.IsNotNull(festival, "설정에 그 계절의 축제가 없다: " + seasons[i]);
                    Assert.LessOrEqual(festival.PrizeCount, PrizeCapacity, "가게의 가구가 창의 줄보다 많다: " + seasons[i]);
                    for (int row = 0; row < festival.PrizeCount; row++)
                    {
                        // 주인이 넣는 것과 같은 글자다. 줄을 바꾸거나 줄이지 않고 한 줄로 이름 칸에 들어가야 한다.
                        string shown = AlmanacPanel.FormatName(festival.GetPrize(row).Id);
                        Assert.IsNotEmpty(shown, "가게의 가구에 이름이 없다: " + seasons[i] + " " + Text(row));
                        Transform prize = FestivalPrize(row);
                        TMP_Text label = FindText(prize, NameName);
                        Assert.AreEqual(TextWrappingModes.NoWrap, label.textWrappingMode, NameName + " 이 줄을 바꾼다");
                        Assert.AreEqual(TextOverflowModes.Overflow, label.overflowMode, NameName + " 이 넘치는 글자를 줄인다");
                        Assert.IsFalse(label.enableAutoSizing, NameName + " 의 글자 크기가 저절로 바뀐다");
                        AssertTextFits(prize, NameName, shown);

                        label.text = shown;
                        float width = label.GetPreferredValues().x;
                        label.text = string.Empty;
                        limit = label.rectTransform.rect.width;
                        if (width > widestWidth)
                        {
                            widestWidth = width;
                            widestName = shown;
                        }

                        measured++;
                    }
                }

                Assert.AreEqual(FestivalFurnitureCount, measured, "잰 축제 가구의 수");
                TestContext.WriteLine(
                    "FestivalLayoutTests 가장 넓은 가구 이름: \"" + widestName + "\" "
                    + widestWidth.ToString("F2", CultureInfo.InvariantCulture)
                    + " (한도 " + limit.ToString("F2", CultureInfo.InvariantCulture) + ")");
            }
            finally
            {
                content.gameObject.SetActive(false);
            }
        }

        [UnityTest]
        public IEnumerator PrizeName_InOpenWindow_DoesNotOverlapCostOrBuy()
        {
            yield return LoadFestivalAtBooth(
                true, PlayModeTestHelpers.SpringFairDay, PlayModeTestHelpers.FairOpenMinute, SpringBag(), null);
            yield return OpenFestival();
            Canvas.ForceUpdateCanvases();

            var otherNames = new List<string> { IconName, CostIconName, CostName, BuyButtonName };
            var bounds = new Vector3[CornerCount];
            for (int row = 0; row < FestivalWindow.PrizeCount; row++)
            {
                Transform prize = FestivalPrize(row);
                TMP_Text label = FindText(prize, NameName);
                Assert.IsTrue(label.gameObject.activeInHierarchy, "가게의 줄의 이름이 보이지 않는다: " + Text(row));
                Assert.IsNotEmpty(label.text, "열린 창의 가게의 줄에 이름이 없다: " + Text(row));

                // 상자가 아니라 그려진 글자의 테두리로 본다 (상자를 넘친 글자도 잡는다).
                label.ForceMeshUpdate();
                TextBoundsCorners(label, bounds);
                Vector3[] rowCorners = Corners(prize.parent, prize.name);
                AssertCornersInside(bounds, rowCorners, prize.name + "/" + NameName + " 의 글자", prize.name);
                for (int i = 0; i < otherNames.Count; i++)
                {
                    Assert.IsFalse(
                        Overlaps(bounds, Corners(prize, otherNames[i])),
                        prize.name + " 의 이름의 글자가 " + otherNames[i] + " 과 겹친다: " + label.text);
                }

                // 이름은 값의 윗줄이고 Buy 의 왼쪽이다.
                Assert.GreaterOrEqual(
                    bounds[BottomLeft].y, Corners(prize, CostName)[TopRight].y - LayoutTolerance, prize.name + " 의 이름이 값의 위에 있지 않다");
                Assert.LessOrEqual(
                    bounds[TopRight].x, Corners(prize, BuyButtonName)[BottomLeft].x + LayoutTolerance, prize.name + " 의 이름이 Buy 의 왼쪽에 있지 않다");
            }

            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Window_Texts_FitTheirBoxes()
        {
            yield return LoadGameFrozen();
            Transform content = FindChild(FestivalWindow.transform, ContentName);
            Transform window = FindChild(content, WindowName);
            Transform entryRoot = FindChild(window, EntryRootName);
            Transform resultRoot = FindChild(window, ResultRootName);
            var rewards = new Transform[ResultCapacity];
            for (int i = 0; i < ResultCapacity; i++)
            {
                rewards[i] = FindChild(FestivalResult(i), RewardName);
                Assert.IsFalse(rewards[i].gameObject.activeSelf, "전제: 보상은 꺼진 채로 저장돼 있다");
            }

            Assert.IsFalse(resultRoot.gameObject.activeSelf, "전제: 결과의 줄들은 꺼진 채로 저장돼 있다");
            string[] titles = { "Sprout Fair", "Fish Fair", "Acorn Fair", "Snow Feast" };
            Season[] seasons = { Season.Spring, Season.Summer, Season.Autumn, Season.Winter };

            // 꺼져 있는 것은 글자를 다시 그리지 못한다. 창, 결과의 줄들, 보상을 잠깐 켜서 재고 다시 끈다. 사이에 프레임을 넘기지 않는다.
            content.gameObject.SetActive(true);
            resultRoot.gameObject.SetActive(true);
            for (int i = 0; i < rewards.Length; i++)
            {
                rewards[i].gameObject.SetActive(true);
            }

            try
            {
                Canvas.ForceUpdateCanvases();

                // 머리: 제목 넷(설정의 이름과 같다)과 가장 많은 표.
                for (int i = 0; i < seasons.Length; i++)
                {
                    FestivalDefinition festival = FestivalData.GetFestival(seasons[i]);
                    Assert.IsNotNull(festival, "설정에 그 계절의 축제가 없다: " + seasons[i]);
                    Assert.AreEqual(titles[i], festival.Title, "설정의 축제 이름: " + seasons[i]);
                    AssertTextFits(window, TitleName, titles[i]);
                }

                AssertTextFits(window, TicketsName, WidestTickets);
                AssertTextFits(window, CloseButtonName + "/" + LabelName, CloseText);

                // 출품 쪽: 칸마다 가장 넓은 점수와 개수, 힌트 둘, Enter.
                for (int i = 0; i < EntryCapacity; i++)
                {
                    Transform entry = FestivalEntry(i);
                    AssertTextFits(entry, PointsName, WidestScore);
                    AssertTextFits(entry, CountName, WidestCount);
                }

                AssertTextFits(entryRoot, HintName, PickHintText);
                AssertTextFits(entryRoot, HintName, EmptyHintText);
                AssertSavedTextFits(entryRoot, EnterButtonName + "/" + LabelName, EnterText);

                // 결과 쪽: 줄마다 등수(씬에 저장된 글자), 가장 넓은 이름과 점수와 보상.
                for (int i = 0; i < ResultCapacity; i++)
                {
                    Transform row = FestivalResult(i);
                    TMP_Text rank = FindText(row, RankName);
                    AssertTextFits(row, RankName, rank.text);
                    AssertTextFits(row, NameName, WidestName);
                    AssertTextFits(row, ScoreName, WidestScore);
                    AssertTextFits(row, RewardName + "/" + LabelName, WidestReward);
                }

                // 가게 쪽: 줄마다 가장 넓은 값과 Buy, 그리고 발 글자.
                for (int i = 0; i < PrizeCapacity; i++)
                {
                    Transform prize = FestivalPrize(i);
                    AssertTextFits(prize, CostName, WidestTickets);
                    AssertSavedTextFits(prize, BuyButtonName + "/" + LabelName, BuyText);
                }

                AssertSavedTextFits(window, FooterName, FooterText);
            }
            finally
            {
                for (int i = 0; i < rewards.Length; i++)
                {
                    rewards[i].gameObject.SetActive(false);
                }

                resultRoot.gameObject.SetActive(false);
                content.gameObject.SetActive(false);
            }
        }

        [UnityTest]
        public IEnumerator Hud_Flag_SitsLeftOfFedWithoutOverlap()
        {
            // 축제가 열린 시간에, 오늘 요리를 먹은 저장으로 띄운다. 깃발과 먹은 표시가 함께 켜진다.
            yield return LoadFestivalAtBooth(
                true,
                PlayModeTestHelpers.SpringFairDay,
                PlayModeTestHelpers.FairOpenMinute,
                null,
                null,
                CookingSectionId,
                PlayModeTestHelpers.CookingJson(PlayModeTestHelpers.SpringFairDay));
            Assert.IsTrue(FedDisplay.IsShown, "전제: 오늘 먹은 저장인데 먹은 표시가 꺼져 있다");
            Assert.IsTrue(FestivalFlag.IsShown, "열린 축제인데 깃발이 꺼져 있다");

            RectTransform flag = FindHudChild(FestivalFlagName);
            RectTransform fed = FindHudChild(FedName);
            Assert.IsTrue(flag == FestivalFlag.transform, "UI_Hud/" + FestivalFlagName + " 이 축제의 깃발이 아니다");
            Assert.IsTrue(fed == FedDisplay.transform, "UI_Hud/" + FedName + " 이 먹은 표시가 아니다");

            Canvas.ForceUpdateCanvases();
            var flagCorners = new Vector3[CornerCount];
            var fedCorners = new Vector3[CornerCount];
            var canvasCorners = new Vector3[CornerCount];
            flag.GetWorldCorners(flagCorners);
            fed.GetWorldCorners(fedCorners);
            FindHudCanvas().GetWorldCorners(canvasCorners);

            // 캔버스 안이고 먹은 표시의 왼쪽 옆, 같은 높이다.
            AssertCornersInside(flagCorners, canvasCorners, FestivalFlagName, HudCanvasName);
            Assert.Less(flagCorners[TopRight].x, fedCorners[BottomLeft].x, FestivalFlagName + " 이 " + FedName + " 의 왼쪽에 있지 않다");
            Assert.AreEqual(
                fedCorners[TopLeft].y, flagCorners[TopLeft].y, LayoutTolerance, FestivalFlagName + " 의 윗변이 " + FedName + " 과 다르다");
            Assert.AreEqual(
                fedCorners[BottomLeft].y, flagCorners[BottomLeft].y, LayoutTolerance, FestivalFlagName + " 의 아랫변이 " + FedName + " 과 다르다");

            // 윗줄의 다른 판들, 핫바와 겹치지 않는다.
            string[] others = { FedName, WeatherName, ClockName, CoinsName, HotbarName };
            var otherCorners = new Vector3[CornerCount];
            for (int i = 0; i < others.Length; i++)
            {
                FindHudChild(others[i]).GetWorldCorners(otherCorners);
                Assert.IsFalse(Overlaps(flagCorners, otherCorners), FestivalFlagName + " 이 " + others[i] + " 과 겹친다");
            }
        }

        [UnityTest]
        public IEnumerator Notices_FestivalTexts_FitNoticePlate()
        {
            yield return LoadGameFrozen();
            Transform plate = FindChild(Notice.transform, PlateName);
            TMP_Text label = FindText(plate, LabelName);
            float limit = ((RectTransform)plate).rect.width - PlatePadding;
            EventBus bus = Services.Get<EventBus>();

            // 안내 여섯 종류. 다음 축제와 전날 안내는 계절 넷을 다 낸다. 값은 주인이 싣는 것과 같다.
            Season[] seasons = { Season.Spring, Season.Summer, Season.Autumn, Season.Winter };
            string[] nextTexts = { NextSpringText, NextSummerText, NextAutumnText, NextWinterText };
            var notices = new List<FestivalNotice>();
            var expected = new List<string>();
            for (int i = 0; i < seasons.Length; i++)
            {
                notices.Add(new FestivalNotice(FestivalNoticeKind.Next, seasons[i], FairDayOfSeason));
                expected.Add(nextTexts[i]);
            }

            notices.Add(new FestivalNotice(FestivalNoticeKind.OpensAt, Season.Spring, PlayModeTestHelpers.FairOpenMinute));
            expected.Add(FairOpensText);
            notices.Add(new FestivalNotice(FestivalNoticeKind.Over, Season.Spring, 0));
            expected.Add(FairOverText);
            notices.Add(new FestivalNotice(FestivalNoticeKind.Bought, Season.Spring, CheapCost));
            expected.Add(BoughtText);
            notices.Add(new FestivalNotice(FestivalNoticeKind.NoTickets, Season.Spring, CheapCost));
            expected.Add(NoTicketsText);
            for (int i = 0; i < seasons.Length; i++)
            {
                notices.Add(new FestivalNotice(FestivalNoticeKind.Eve, seasons[i], FairDayOfSeason));
                expected.Add(FairTomorrowText(seasons[i]));
            }

            string widestText = null;
            float widestWidth = 0f;
            for (int i = 0; i < notices.Count; i++)
            {
                // 판은 글자를 덮어쓸 뿐이다. 비우지 않으면 아무것도 내지 않은 안내도 앞의 글자로 통과한다.
                Notice.Advance(ClearSeconds);
                Assert.IsFalse(Notice.IsVisible, "전제: 안내가 떠 있지 않다. 다음: " + expected[i]);

                bus.Publish(notices[i]);
                if (notices[i].Kind == FestivalNoticeKind.Eve)
                {
                    // 전날 안내는 온 자리에서 뜨지 않는다. 판이 빈 것을 본 뒤에 띄운다.
                    Assert.IsFalse(Notice.IsVisible, "전날 안내가 온 자리에서 떴다: " + expected[i]);
                    Notice.Advance(Tick);
                    Assert.IsTrue(Notice.IsVisible, "전날 안내가 뜨지 않았다: " + expected[i]);
                    StringAssert.EndsWith(FairTomorrowSuffix, Notice.Text, "전날 안내의 글자의 끝");
                }

                Assert.IsTrue(Notice.IsVisible, "안내가 떠 있지 않다. 기대: " + expected[i]);
                Assert.AreEqual(expected[i], Notice.Text, "안내의 글자");
                Assert.AreEqual(Notice.Text, label.text, "전제: 안내가 보이는 글자가 이 글자다");
                label.ForceMeshUpdate();
                Assert.IsFalse(label.isTextOverflowing, NoticeName + " 의 글자가 세로로 넘친다: " + expected[i]);
                float width = label.GetPreferredValues().x;
                Assert.LessOrEqual(width, limit, "안내의 글자가 판을 넘친다: " + expected[i]);
                if (width > widestWidth)
                {
                    widestWidth = width;
                    widestText = expected[i];
                }
            }

            TestContext.WriteLine(
                "FestivalLayoutTests 7 가장 넓은 글자: \"" + widestText + "\" "
                + widestWidth.ToString("F2", CultureInfo.InvariantCulture)
                + " (한도 " + limit.ToString("F2", CultureInfo.InvariantCulture) + ")");
            Assert.AreEqual(WidestNoticeText, widestText, "가장 넓은 축제의 안내");
        }

        [UnityTest]
        public IEnumerator Game_FestivalTexts_AreAscii()
        {
            yield return LoadFestivalAtBooth(
                true, PlayModeTestHelpers.SpringFairDay, PlayModeTestHelpers.FairOpenMinute, SpringBag(), null);
            yield return OpenFestival();

            // 출품 전: 주인이 채운 제목, 표, 칸, 힌트, 가게.
            Assert.IsFalse(FestivalWindow.IsShowingResults, "전제: 출품 전에는 출품 칸이 보인다");
            AssertFestivalTextsAreAscii("출품 전");

            // 출품 뒤: 결과의 줄의 이름과 점수와 보상.
            EnterCarrot();
            AssertFestivalTextsAreAscii("출품 뒤");
            yield return CloseFestival();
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

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        // 접두어 뒤에 0 부터 번호를 붙인 이름들.
        private static List<string> Names(string prefix, int count)
        {
            var names = new List<string>();
            for (int i = 0; i < count; i++)
            {
                names.Add(prefix + Text(i));
            }

            return names;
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

        // 꺼져 있는 자식도 찾는다.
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

        // 그 자식의 네 모서리 (GetWorldCorners 의 순서).
        private static Vector3[] Corners(Transform parent, string childPath)
        {
            var corners = new Vector3[CornerCount];
            ((RectTransform)FindChild(parent, childPath)).GetWorldCorners(corners);
            return corners;
        }

        // 그려진 글자의 테두리의 네 모서리를 월드 좌표로 채운다 (GetWorldCorners 의 순서).
        private static void TextBoundsCorners(TMP_Text text, Vector3[] corners)
        {
            Bounds bounds = text.textBounds;
            Transform transform = text.transform;
            corners[BottomLeft] = transform.TransformPoint(new Vector3(bounds.min.x, bounds.min.y, 0f));
            corners[TopLeft] = transform.TransformPoint(new Vector3(bounds.min.x, bounds.max.y, 0f));
            corners[TopRight] = transform.TransformPoint(new Vector3(bounds.max.x, bounds.max.y, 0f));
            corners[BottomRight] = transform.TransformPoint(new Vector3(bounds.max.x, bounds.min.y, 0f));
        }

        // 사각형의 가로의 한가운데.
        private static float MiddleX(Vector3[] corners)
        {
            return (corners[BottomLeft].x + corners[TopRight].x) * 0.5f;
        }

        // 켜져 있는 글자에 shownText 를 넣고 다시 그려, 세로로 넘치지 않고 가장 긴 줄이 상자의 폭에 들어가는지 본 뒤 글자를 되돌린다.
        private static void AssertTextFits(Transform parent, string childPath, string shownText)
        {
            TMP_Text text = FindText(parent, childPath);
            string path = parent.name + "/" + childPath;
            Assert.IsTrue(text.gameObject.activeInHierarchy, path + " 이 꺼져 있어 글자를 잴 수 없다");
            string saved = text.text;
            text.text = shownText;
            text.ForceMeshUpdate();
            Assert.IsFalse(text.isTextOverflowing, path + " 이 세로로 넘친다: " + shownText);
            Assert.LessOrEqual(
                text.GetPreferredValues().x, text.rectTransform.rect.width + LayoutTolerance, path + " 이 가로로 넘친다: " + shownText);
            text.text = saved;
        }

        // 씬에 저장된 글자가 기대한 것이고 상자에 들어가는지 본다 (주인이 바꾸지 않는 글자).
        private static void AssertSavedTextFits(Transform parent, string childPath, string expectedText)
        {
            Assert.AreEqual(expectedText, FindText(parent, childPath).text, parent.name + "/" + childPath + " 에 저장된 글자");
            AssertTextFits(parent, childPath, expectedText);
        }

        // parent 아래의 이름들의 네 모서리를 모은다. 하나하나가 outer 안에 있어야 한다.
        private static Vector3[][] CollectCorners(Transform parent, List<string> names, Vector3[] outer, string outerName)
        {
            var corners = new Vector3[names.Count][];
            for (int i = 0; i < names.Count; i++)
            {
                corners[i] = Corners(parent, names[i]);
                AssertCornersInside(corners[i], outer, names[i], outerName);
            }

            return corners;
        }

        private static void AssertNoOverlap(Vector3[][] corners, List<string> names, string prefix)
        {
            for (int i = 0; i < names.Count; i++)
            {
                for (int other = i + 1; other < names.Count; other++)
                {
                    Assert.IsFalse(Overlaps(corners[i], corners[other]), prefix + names[i] + " 과 " + names[other] + " 이 겹친다");
                }
            }
        }

        // 두 사각형이 오차보다 넓게 겹치면 true (둘 다 돌지 않은 사각형이다).
        private static bool Overlaps(Vector3[] first, Vector3[] second)
        {
            return first[BottomLeft].x < second[TopRight].x - LayoutTolerance
                && second[BottomLeft].x < first[TopRight].x - LayoutTolerance
                && first[BottomLeft].y < second[TopRight].y - LayoutTolerance
                && second[BottomLeft].y < first[TopRight].y - LayoutTolerance;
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

        // 창의 버튼으로 Carrot 의 칸을 고르고 Enter 를 누른다. 결과가 뜬 것을 단언한다.
        private void EnterCarrot()
        {
            ClickEntry(CarrotEntry);
            Assert.AreEqual(CarrotEntry, FestivalWindow.SelectedEntry, "Carrot 의 칸이 골라지지 않았다");
            ClickEnter();
            Assert.IsTrue(FestivalWindow.IsShowingResults, "출품했는데 결과가 뜨지 않았다");
        }

        // UI_Festival 아래의 모든 글자가 영어·숫자·기호다. 꺼져 있는 글자까지 본다 (기본 TMP 폰트에는 한글 글리프가 없다).
        private void AssertFestivalTextsAreAscii(string when)
        {
            TMP_Text[] texts = FestivalWindow.GetComponentsInChildren<TMP_Text>(true);
            Assert.Greater(texts.Length, 0, FestivalName + " 아래에 글자가 하나도 없다");
            for (int i = 0; i < texts.Length; i++)
            {
                foreach (char c in texts[i].text)
                {
                    bool isAscii = c >= FirstPrintableAscii && c <= LastPrintableAscii;
                    Assert.IsTrue(isAscii, when + ": " + texts[i].name + " 에 영어·숫자가 아닌 글자가 있다: " + texts[i].text);
                }
            }
        }
    }
}
