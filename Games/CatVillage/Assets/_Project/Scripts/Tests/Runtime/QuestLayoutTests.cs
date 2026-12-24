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
    /// 게시판 창과 열 줄짜리 정산 본문의 배치 실수를 화면을 보지 않고 잡는다. 전부 [정지] 다.
    /// UI_Hud 는 Screen Space Overlay 라 월드 좌표가 곧 화면 픽셀이다. 그래서 포함, 겹침, 위아래는 월드 모서리로 비교하고,
    /// 크기는 캔버스 단위인 로컬 rect 로 잰다 (EconomyLayoutTests 와 같은 방식이다).
    /// 꺼져 있는 글자는 줄 수가 0 으로 나오므로, 창과 패널을 켠 뒤에 넘침과 폭과 높이로 본다.
    /// </summary>
    public sealed class QuestLayoutTests : SceneTestBase
    {
        // UI_Hud 의 자식 가운데 바탕 클래스에 이름이 없는 것.
        private const string ClockName = "Clock";
        private const string ScreenFaderName = "ScreenFader";

        // 게시판 창, 안내, 정산 패널 아래의 이름.
        private const string ContentName = "Content";
        private const string WindowName = "Window";
        private const string BlockerName = "Blocker";
        private const string TitleName = "Title";
        private const string RowNamePrefix = "Row";
        private const string CoinsRowName = "Coins";
        private const string CountName = "Count";
        private const string StatusName = "Status";
        private const string LabelName = "Label";
        private const string PlateName = "Plate";
        private const string BodyName = "Body";
        private const string HintName = "Hint";

        // 게시판 창의 아이템 줄 수. 빌더가 만드는 수와 같다.
        private const int RowCount = 4;

        // 게시판 창 아래에서 탭을 받는 것의 수: 가림막 하나, Close 버튼 하나, Deliver 버튼 하나.
        private const int BoardTapTargetCount = 3;

        // 줄과 재화의 줄, 완수 표시, 두 버튼에 보일 수 있는 가장 넓은 글자.
        private const string WidestRowText = "99 / 99";
        private const string WidestCoinsText = "500 / 500";
        private const string StatusText = "Restored!";
        private const string DeliverText = "Deliver";
        private const string CloseText = "Close";

        // 정산 본문이 가장 길 때의 열 줄: 강제 취침의 첫 줄, 수 줄 여덟, 계절이 바뀐 줄. 완수한 날에는 Collected 대신 Barn restored! 가 온다.
        private const string LongestBodyHead =
            "Dozed off. A neighbor carried you home.\nHarvested: 792\nCrops grew: 26\nOut of season: 26\nForaged: 99\nFish caught: 99\n";
        private const string LongestBodyTail = "\nShipped: 792\nEarned: 999999\nSummer has come.";
        private const string CollectedLine = "Collected: 3";

        // 버튼이 이보다 작으면 손가락으로 누르기 어렵다 (캔버스 단위. 빌더의 값은 Deliver 440 x 110, Close 240 x 96 이다).
        private const float MinDeliverButtonWidth = 400f;
        private const float MinDeliverButtonHeight = 100f;
        private const float MinCloseButtonWidth = 200f;
        private const float MinCloseButtonHeight = 88f;

        // 월드 모서리를 비교할 때 봐주는 오차 (화면 픽셀).
        private const float LayoutTolerance = 0.5f;

        // GetWorldCorners 가 채우는 순서: 왼쪽 아래, 왼쪽 위, 오른쪽 위, 오른쪽 아래.
        private const int CornerCount = 4;
        private const int BottomLeft = 0;
        private const int TopLeft = 1;
        private const int TopRight = 2;

        [UnityTest]
        public IEnumerator Hud_Children_KeepBoardBetweenShopAndNotice()
        {
            yield return LoadGameFrozen();
            Assert.IsTrue(FindHudChild(QuestBoardName) == Board.transform, "UI_Hud/" + QuestBoardName + " 이 게시판 창이 아니다");

            // 자식 순서가 그리는 순서다. 게시판 창은 핫바 위에 그려져 탭을 가로채고, 납품의 안내는 창 위에 그려진다.
            string[] drawOrder = { HotbarName, ShopName, QuestBoardName, NoticeName, DialogueName, ScreenFaderName };
            int previousIndex = FindHudChild(drawOrder[0]).GetSiblingIndex();
            for (int i = 1; i < drawOrder.Length; i++)
            {
                int index = FindHudChild(drawOrder[i]).GetSiblingIndex();
                Assert.Less(previousIndex, index, drawOrder[i - 1] + " 는 " + drawOrder[i] + " 보다 먼저 그려져야 한다");
                previousIndex = index;
            }
        }

        [UnityTest]
        public IEnumerator Board_Window_SitsBetweenNoticeAndClockInsideCanvas()
        {
            yield return LoadGameFrozen();
            RectTransform clock = FindHudChild(ClockName);
            RectTransform notice = FindHudChild(NoticeName);
            Transform content = FindChild(Board.transform, ContentName);
            var window = (RectTransform)FindChild(content, WindowName);
            Assert.IsFalse(content.gameObject.activeSelf, "전제: 게시판 창의 내용은 꺼진 채로 시작한다");

            // 꺼져 있는 창을 잠깐 켜서 보고 다시 끈다. 사이에 프레임을 넘기지 않는다.
            content.gameObject.SetActive(true);
            try
            {
                Canvas.ForceUpdateCanvases();
                AssertRectsInsideCanvas(window);

                // 창은 안내의 위, 시계의 아래에 놓인다. 납품의 안내와 시계가 창에 가려지지 않는다.
                var windowCorners = new Vector3[CornerCount];
                var noticeCorners = new Vector3[CornerCount];
                var clockCorners = new Vector3[CornerCount];
                window.GetWorldCorners(windowCorners);
                notice.GetWorldCorners(noticeCorners);
                clock.GetWorldCorners(clockCorners);
                Assert.GreaterOrEqual(
                    windowCorners[BottomLeft].y, noticeCorners[TopLeft].y - LayoutTolerance, WindowName + " 가 " + NoticeName + " 와 겹친다");
                Assert.LessOrEqual(
                    windowCorners[TopLeft].y, clockCorners[BottomLeft].y + LayoutTolerance, WindowName + " 가 " + ClockName + " 과 겹친다");
            }
            finally
            {
                content.gameObject.SetActive(false);
            }
        }

        [UnityTest]
        public IEnumerator Board_RowsCoinsAndButtons_DoNotOverlap()
        {
            yield return LoadGameFrozen();
            Transform content = FindChild(Board.transform, ContentName);
            var window = (RectTransform)FindChild(content, WindowName);
            var names = new List<string>();
            for (int i = 0; i < RowCount; i++)
            {
                names.Add(RowName(i));
            }

            names.Add(CoinsRowName);
            names.Add(DeliverButtonName);
            names.Add(CloseButtonName);
            names.Add(TitleName);

            // 꺼져 있는 창을 잠깐 켜서 보고 다시 끈다. 사이에 프레임을 넘기지 않는다.
            content.gameObject.SetActive(true);
            try
            {
                Canvas.ForceUpdateCanvases();
                var windowCorners = new Vector3[CornerCount];
                window.GetWorldCorners(windowCorners);
                var corners = new Vector3[names.Count][];
                for (int i = 0; i < names.Count; i++)
                {
                    corners[i] = new Vector3[CornerCount];
                    ((RectTransform)FindChild(window, names[i])).GetWorldCorners(corners[i]);
                    AssertCornersInside(corners[i], windowCorners, names[i], WindowName);
                }

                for (int i = 0; i < names.Count; i++)
                {
                    for (int other = i + 1; other < names.Count; other++)
                    {
                        Assert.IsFalse(Overlaps(corners[i], corners[other]), names[i] + " 과 " + names[other] + " 이 겹친다");
                    }
                }

                // 완수 표시는 Deliver 와 같은 자리다 (둘은 함께 켜지지 않는다).
                var statusCorners = new Vector3[CornerCount];
                var deliverCorners = new Vector3[CornerCount];
                ((RectTransform)FindChild(window, StatusName)).GetWorldCorners(statusCorners);
                ((RectTransform)FindChild(window, DeliverButtonName)).GetWorldCorners(deliverCorners);
                for (int i = 0; i < CornerCount; i++)
                {
                    string corner = StatusName + " 의 " + i.ToString(CultureInfo.InvariantCulture) + " 번째 모서리가 " + DeliverButtonName + " 과 다르다";
                    Assert.AreEqual(deliverCorners[i].x, statusCorners[i].x, LayoutTolerance, corner + " (x)");
                    Assert.AreEqual(deliverCorners[i].y, statusCorners[i].y, LayoutTolerance, corner + " (y)");
                }
            }
            finally
            {
                content.gameObject.SetActive(false);
            }
        }

        [UnityTest]
        public IEnumerator Board_WidestTexts_Fit()
        {
            yield return LoadGameFrozen();
            Transform content = FindChild(Board.transform, ContentName);
            Transform window = FindChild(content, WindowName);
            Transform status = FindChild(window, StatusName);
            Assert.IsFalse(status.gameObject.activeSelf, "전제: 완수 표시는 꺼진 채로 시작한다");

            var texts = new List<TMP_Text>();
            var widest = new List<string>();
            var paths = new List<string>();
            for (int i = 0; i < RowCount; i++)
            {
                texts.Add(FindText(window, RowName(i) + "/" + CountName));
                widest.Add(WidestRowText);
                paths.Add(RowName(i) + "/" + CountName);
            }

            texts.Add(FindText(window, CoinsRowName + "/" + CountName));
            widest.Add(WidestCoinsText);
            paths.Add(CoinsRowName + "/" + CountName);
            texts.Add(FindText(window, StatusName));
            widest.Add(StatusText);
            paths.Add(StatusName);
            texts.Add(FindText(window, DeliverButtonName + "/" + LabelName));
            widest.Add(DeliverText);
            paths.Add(DeliverButtonName + "/" + LabelName);
            texts.Add(FindText(window, CloseButtonName + "/" + LabelName));
            widest.Add(CloseText);
            paths.Add(CloseButtonName + "/" + LabelName);

            var shown = new string[texts.Count];
            for (int i = 0; i < texts.Count; i++)
            {
                shown[i] = texts[i].text;
            }

            // 씬에 저장된 글자가 화면에 나오는 글자다.
            Assert.AreEqual(StatusText, shown[RowCount + 1], StatusName + " 의 글자");
            Assert.AreEqual(DeliverText, shown[RowCount + 2], DeliverButtonName + " 의 글자");
            Assert.AreEqual(CloseText, shown[RowCount + 3], CloseButtonName + " 의 글자");

            // 꺼져 있는 창과 완수 표시를 잠깐 켜서 보고 다시 끈다. 사이에 프레임을 넘기지 않는다.
            content.gameObject.SetActive(true);
            status.gameObject.SetActive(true);
            try
            {
                Canvas.ForceUpdateCanvases();
                for (int i = 0; i < texts.Count; i++)
                {
                    AssertTextFits(texts[i], widest[i], QuestBoardName + "/" + paths[i]);
                }
            }
            finally
            {
                for (int i = 0; i < texts.Count; i++)
                {
                    texts[i].text = shown[i];
                }

                status.gameObject.SetActive(false);
                content.gameObject.SetActive(false);
            }
        }

        [UnityTest]
        public IEnumerator Board_ContentSavedInactive_OnlyBlockerAndButtonsReceiveTaps()
        {
            yield return LoadGameFrozen();
            Transform content = FindChild(Board.transform, ContentName);
            var blocker = (RectTransform)FindChild(content, BlockerName);

            // 루트는 늘 켜져 있고, 창의 내용만 꺼진 채로 저장돼 있다.
            Assert.IsTrue(Board.gameObject.activeSelf, QuestBoardName + " 은 켜져 있어야 한다");
            Assert.IsFalse(content.gameObject.activeSelf, ContentName + " 는 꺼진 채로 시작한다");

            // 가림막은 핫바와 월드 탭을 막고, Close 와 Deliver 는 버튼이다.
            var tapTargets = new List<Graphic>();
            tapTargets.Add(RequireTapTarget(blocker));
            tapTargets.Add(RequireTapTarget(BoardChild(CloseButtonName).transform));
            tapTargets.Add(RequireTapTarget(BoardChild(DeliverButtonName).transform));

            // 그 밖의 것(창의 판, 줄의 판, 그림, 글자)은 탭을 가리지 않는다. 꺼져 있는 것까지 본다.
            Graphic[] graphics = Board.GetComponentsInChildren<Graphic>(true);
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

            Assert.AreEqual(BoardTapTargetCount, receivingCount, "탭을 받는 것은 가림막 하나, Close 하나, Deliver 하나뿐이다");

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
        public IEnumerator Board_Buttons_AreLargeEnoughToTap()
        {
            yield return LoadGameFrozen();

            // 크기는 로컬 rect(캔버스 단위)로 잰다. 꺼져 있어도 같다.
            var deliver = (RectTransform)BoardChild(DeliverButtonName).transform;
            Assert.IsTrue(deliver.TryGetComponent(out Button _), DeliverButtonName + " 에 Button 이 없다");
            Assert.GreaterOrEqual(deliver.rect.width, MinDeliverButtonWidth, DeliverButtonName + " 의 폭이 너무 좁다");
            Assert.GreaterOrEqual(deliver.rect.height, MinDeliverButtonHeight, DeliverButtonName + " 의 높이가 너무 낮다");

            var close = (RectTransform)BoardChild(CloseButtonName).transform;
            Assert.IsTrue(close.TryGetComponent(out Button _), CloseButtonName + " 에 Button 이 없다");
            Assert.GreaterOrEqual(close.rect.width, MinCloseButtonWidth, CloseButtonName + " 의 폭이 너무 좁다");
            Assert.GreaterOrEqual(close.rect.height, MinCloseButtonHeight, CloseButtonName + " 의 높이가 너무 낮다");
        }

        [UnityTest]
        public IEnumerator Summary_Body_FitsTenLinesBetweenTitleAndHint()
        {
            yield return LoadGameFrozen();
            Transform panel = SummaryPanel.transform;
            TMP_Text title = FindText(panel, TitleName);
            TMP_Text body = FindText(panel, BodyName);
            var hint = (RectTransform)FindChild(panel, HintName);
            Transform plate = FindChild(FindHudChild(NoticeName), PlateName);
            TMP_Text noticeLabel = FindText(plate, LabelName);
            Assert.IsFalse(panel.gameObject.activeSelf, "전제: 정산 패널은 꺼진 채로 시작한다");
            Assert.IsFalse(plate.gameObject.activeSelf, "전제: 안내의 판은 꺼진 채로 시작한다");
            string shownBody = body.text;
            string shownNotice = noticeLabel.text;

            // 꺼져 있는 패널과 안내의 판을 잠깐 켜서 보고 다시 끈다. 사이에 프레임을 넘기지 않는다.
            panel.gameObject.SetActive(true);
            plate.gameObject.SetActive(true);
            try
            {
                Canvas.ForceUpdateCanvases();

                // 하루 정산의 가장 긴 본문 열 줄. 어느 줄도 접히지 않고 세로로 넘치지 않는다. 완수한 날의 열 줄도 같다.
                AssertBodyFits(body, LongestBodyHead + CollectedLine + LongestBodyTail);
                AssertBodyFits(body, LongestBodyHead + BarnRestoredText + LongestBodyTail);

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

                // 납품의 안내 가운데 긴 것들이 안내의 판에 들어간다.
                AssertTextFits(noticeLabel, NothingToDeliverText, NoticeName + "/" + LabelName);
                AssertTextFits(noticeLabel, CoinsLastText, NoticeName + "/" + LabelName);
                AssertTextFits(noticeLabel, BarnRestoredText, NoticeName + "/" + LabelName);
            }
            finally
            {
                body.text = shownBody;
                noticeLabel.text = shownNotice;
                plate.gameObject.SetActive(false);
                panel.gameObject.SetActive(false);
            }
        }

        private static string RowName(int row)
        {
            return RowNamePrefix + row.ToString(CultureInfo.InvariantCulture);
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

        // 정산 본문의 여러 줄: 줄이 접히지 않고, 줄을 다 쌓은 높이가 상자의 높이 안이다.
        private static void AssertBodyFits(TMP_Text body, string shownText)
        {
            string path = DaySummaryName + "/" + BodyName;
            AssertTextFits(body, shownText, path);
            Assert.LessOrEqual(
                body.preferredHeight, body.rectTransform.rect.height + LayoutTolerance, path + " 의 줄이 상자보다 높다: " + shownText);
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
    }
}
