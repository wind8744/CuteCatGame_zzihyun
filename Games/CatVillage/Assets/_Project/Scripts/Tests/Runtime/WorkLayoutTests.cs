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
    /// 일꾼 창의 배치 실수를 화면을 보지 않고 잡는다. 전부 [정지] 다.
    /// UI_Hud 는 Screen Space Overlay 라 월드 좌표가 곧 화면 픽셀이다. 그래서 포함, 겹침, 위아래는 월드 모서리로 비교하고,
    /// 크기는 캔버스 단위인 로컬 rect 로 잰다 (KitchenLayoutTests 와 같은 방식이다).
    /// 꺼져 있는 글자는 재지지 않는다. 그래서 창을 흐름으로 열지 않고 창의 내용과 줄 넷과 상자의 묶음을 직접 켠 뒤에 재고 원래대로 되돌린다
    /// (일이 하나뿐일 때도 네 줄과 상자를 실제로 잰다). 일꾼의 줄과 공방의 줄이 더해져 열네 줄이 된 하루 정산의 본문도 같은 방식으로 잰다.
    /// </summary>
    public sealed class WorkLayoutTests : SceneTestBase
    {
        // UI_Hud 의 자식 가운데 바탕 클래스에 이름이 없는 것.
        private const string ClockName = "Clock";

        // 일꾼 창과 안내 아래의 이름.
        private const string ContentName = "Content";
        private const string WindowName = "Window";
        private const string BlockerName = "Blocker";
        private const string TitleName = "Title";
        private const string HintName = "Hint";
        private const string CrateName = "Crate";
        private const string RowNamePrefix = "Row";
        private const string JobName = "Job";
        private const string CoinName = "Coin";
        private const string WageName = "Wage";
        private const string CellNamePrefix = "Cell";
        private const string StatusName = "Status";
        private const string LabelName = "Label";
        private const string MaxPayName = "MaxPay";
        private const string MaxPayCoinName = "MaxPayCoin";
        private const string MaxPayAmountName = "MaxPayAmount";
        private const string FillButtonName = "FillButton";
        private const string PlateName = "Plate";
        private const string BodyName = "Body";

        // 일꾼 창의 줄 수와 한 줄의 버튼 수. 빌더가 만드는 수와 같다.
        private const int RowCount = 4;
        private const int ColumnCount = 3;

        // 일꾼 창 아래에서 탭을 받는 것의 수: 가림막 하나, Close 하나, Take 하나, 빈 자리 채우기 하나, 주민의 버튼 열둘.
        private const int WorkTapTargetCount = 16;

        // 씬에 저장된 글자 (화면에 그대로 나온다)와, 주인이 넣는 자리에 보일 수 있는 가장 넓은 글자.
        private const string TitleText = "Workers";
        private const string TakeText = "Take";
        private const string CloseText = "Close";
        private const string FillText = "Fill open jobs";
        private const string MaxPayText = "Max pay/day";
        private const string WidestHintText = "Friendship 5+";
        private const string WidestCrateText = "Box 80/80";
        private const string WidestWageText = "999";
        private const string WidestCellText = "Kkami";
        private const string DayOffText = "Day off";
        private const string WorkedText = "Worked";
        private const string NoCoinsText = "No coins";
        private const string NoBarnText = "No barn";
        private const string BoxFullText = "Box full";
        private const string NotBuiltText = "Not built";
        private const string NoRancherText = "Needs Animals";
        private const string NoOneFreeText = "No one free";
        private const string NoSuppliesText = "No supplies";

        // 받는 상자의 것을 가방에 넣었을 때의 안내 가운데 가장 넓은 것 (상자의 상한).
        private const string WidestGotText = "Got 80";

        // 하루 정산의 본문이 가장 길 때의 열네 줄: 강제 취침의 첫 줄, 수 줄 열둘 (일꾼의 줄 셋이 Earned 아래고 공방의 줄이 그 아래다), 계절이 바뀐 줄.
        private const string LongestSummaryBody =
            "Dozed off. A neighbor carried you home.\nHarvested: 792\nCrops grew: 26\nOut of season: 26\nForaged: 99\nFish caught: 99\n"
            + "Collected: 3\nShipped: 792\nEarned: 999999\nWorkers brought: 39\nWages: 390\nSkipped (no coins): 9\nWorkshop ready: 12\nSummer has come.";

        // 하루 정산의 가장 긴 제목.
        private const string LongestSummaryTitle = "Summer 28, Year 8929";

        // 가장 길쭉한 화면(19.5:9)의 캔버스 높이와 가장 좁은 화면(4:3)의 캔버스 폭, 시계의 위 여백과 높이 (캔버스 단위).
        // 창의 윗변이 그 화면의 시계 아래에 놓이고 창의 폭이 그 화면에 들어가는지를 로컬 값으로 고정한다.
        private const float TallestScreenCanvasHeight = 978.9f;
        private const float NarrowestScreenCanvasWidth = 1662.77f;
        private const float ClockTopMargin = 24f;
        private const float ClockHeight = 84f;

        // 주민의 버튼이 이보다 작으면 손가락으로 누르기 어렵다 (캔버스 단위. 빌더의 값은 230 x 100 이다).
        private const float MinCellWidth = 200f;
        private const float MinCellHeight = 96f;

        // 월드 모서리를 비교할 때 봐주는 오차 (화면 픽셀).
        private const float LayoutTolerance = 0.5f;

        // GetWorldCorners 가 채우는 순서: 왼쪽 아래, 왼쪽 위, 오른쪽 위, 오른쪽 아래.
        private const int CornerCount = 4;
        private const int BottomLeft = 0;
        private const int TopLeft = 1;
        private const int TopRight = 2;

        [UnityTest]
        public IEnumerator Hud_DrawOrder_WorkWindowIsAfterKitchenAndBeforeNotice()
        {
            yield return LoadGameFrozen();
            Assert.IsTrue(FindHudChild(WorkName) == WorkWindow.transform, "UI_Hud/" + WorkName + " 이 일꾼 창이 아니다");

            // 자식 순서가 그리는 순서다. 일꾼 창은 핫바 위에 그려져 탭을 가로채고, 창에서 뜬 안내는 창 위에 그려진다.
            string[] drawOrder = { KitchenName, WorkName, NoticeName, DialogueName };
            int previousIndex = FindHudChild(drawOrder[0]).GetSiblingIndex();
            for (int i = 1; i < drawOrder.Length; i++)
            {
                int index = FindHudChild(drawOrder[i]).GetSiblingIndex();
                Assert.Less(previousIndex, index, drawOrder[i - 1] + " 는 " + drawOrder[i] + " 보다 먼저 그려져야 한다");
                previousIndex = index;
            }
        }

        [UnityTest]
        public IEnumerator Window_AllRowsShown_IsInsideCanvasAndBelowClock()
        {
            yield return LoadGameFrozen();
            RectTransform clock = FindHudChild(ClockName);
            RectTransform notice = FindHudChild(NoticeName);
            var window = (RectTransform)FindChild(WorkWindow.transform, ContentName + "/" + WindowName);
            GameObject[] toggled = FindToggled();
            Assert.IsFalse(toggled[0].activeSelf, "전제: 일꾼 창의 내용은 꺼진 채로 시작한다");

            // 꺼져 있는 것을 잠깐 켜서 보고 되돌린다. 사이에 프레임을 넘기지 않는다.
            bool[] wasActive = ShowAll(toggled);
            try
            {
                AssertRectsInsideCanvas(window);

                // 창은 안내의 위, 시계의 아래에 놓인다. 맡긴 안내와 시계가 창에 가려지지 않는다.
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
                RestoreAll(toggled, wasActive);
            }

            // 이 실행의 화면비가 아닌 화면도 로컬 값으로 고정한다: 가장 길쭉한 화면에서 창의 윗변이 시계의 아랫변 아래고,
            // 가장 좁은 화면에서 창의 폭이 캔버스 안이다. 창은 아랫변에 앵커와 피벗이 있다.
            Assert.LessOrEqual(
                window.anchoredPosition.y + window.rect.height,
                TallestScreenCanvasHeight - ClockTopMargin - ClockHeight,
                WindowName + " 의 윗변이 길쭉한 화면의 시계와 겹친다");
            Assert.LessOrEqual(window.rect.width, NarrowestScreenCanvasWidth, WindowName + " 의 폭이 좁은 화면을 넘는다");
        }

        [UnityTest]
        public IEnumerator Window_Texts_FitTheirWidestStrings()
        {
            yield return LoadGameFrozen();
            Transform window = FindChild(WorkWindow.transform, ContentName + "/" + WindowName);
            string[] jobLabels = { "Water", "Animals", "Workshop", "Gather" };
            string[] statusTexts = 
            {
                NoCoinsText, BoxFullText, DayOffText, WorkedText, NoBarnText, NotBuiltText, NoRancherText, NoSuppliesText, NoOneFreeText,
            };

            var texts = new List<TMP_Text>();
            var widest = new List<string>();
            var paths = new List<string>();

            // 씬에 저장된 글자가 화면에 나오는 글자다 (제목, 버튼 셋, 줄의 이름 넷, 발치의 글자).
            AddSceneText(window, TitleName, TitleText, texts, widest, paths);
            AddSceneText(window, CrateName + "/" + TakeButtonName + "/" + LabelName, TakeText, texts, widest, paths);
            AddSceneText(window, CloseButtonName + "/" + LabelName, CloseText, texts, widest, paths);
            AddSceneText(window, FillButtonName + "/" + LabelName, FillText, texts, widest, paths);
            AddSceneText(window, MaxPayName, MaxPayText, texts, widest, paths);
            Assert.AreEqual(RowCount, jobLabels.Length, "준비: 줄의 이름의 수");
            for (int i = 0; i < RowCount; i++)
            {
                AddSceneText(window, RowName(i) + "/" + JobName, jobLabels[i], texts, widest, paths);
            }

            // 주인이 넣는 자리에는 보일 수 있는 가장 넓은 글자를 넣어 본다.
            AddText(window, HintName, WidestHintText, texts, widest, paths);
            AddText(window, CrateName + "/" + LabelName, WidestCrateText, texts, widest, paths);
            AddText(window, MaxPayAmountName, WidestWageText, texts, widest, paths);
            for (int i = 0; i < RowCount; i++)
            {
                AddText(window, RowName(i) + "/" + WageName, WidestWageText, texts, widest, paths);
                for (int c = 0; c < ColumnCount; c++)
                {
                    AddText(window, RowName(i) + "/" + CellName(c) + "/" + LabelName, WidestCellText, texts, widest, paths);
                }

                for (int s = 0; s < statusTexts.Length; s++)
                {
                    AddText(window, RowName(i) + "/" + StatusName, statusTexts[s], texts, widest, paths);
                }
            }

            var shown = new string[texts.Count];
            for (int i = 0; i < texts.Count; i++)
            {
                shown[i] = texts[i].text;
            }

            // 꺼져 있는 것을 잠깐 켜서 보고 되돌린다. 사이에 프레임을 넘기지 않는다.
            GameObject[] toggled = FindToggled();
            bool[] wasActive = ShowAll(toggled);
            try
            {
                for (int i = 0; i < texts.Count; i++)
                {
                    AssertTextFits(texts[i], widest[i], WorkName + "/" + paths[i]);
                }
            }
            finally
            {
                // 상태의 글자는 목록에 여러 번 있다. 전부 바꾸기 전에 적어 둔 씬의 글자라 어느 것으로 되돌려도 같다.
                for (int i = 0; i < texts.Count; i++)
                {
                    texts[i].text = shown[i];
                }

                RestoreAll(toggled, wasActive);
            }
        }

        [UnityTest]
        public IEnumerator Window_Cells_AreFingerSizedAndDoNotOverlap()
        {
            yield return LoadGameFrozen();
            var window = (RectTransform)FindChild(WorkWindow.transform, ContentName + "/" + WindowName);

            // 줄 넷, 머리줄의 다섯, 발치 줄의 넷.
            var names = new List<string>();
            for (int i = 0; i < RowCount; i++)
            {
                names.Add(RowName(i));
            }

            names.Add(TitleName);
            names.Add(HintName);
            names.Add(CrateName + "/" + LabelName);
            names.Add(CrateName + "/" + TakeButtonName);
            names.Add(CloseButtonName);
            names.Add(MaxPayName);
            names.Add(MaxPayCoinName);
            names.Add(MaxPayAmountName);
            names.Add(FillButtonName);

            // 줄 안의 일곱: 이름, 동전, 일당, 버튼 셋, 상태.
            var partNames = new List<string> { JobName, CoinName, WageName };
            for (int c = 0; c < ColumnCount; c++)
            {
                partNames.Add(CellName(c));
            }

            partNames.Add(StatusName);

            // 크기는 로컬 rect(캔버스 단위)로 잰다. 꺼져 있어도 같다.
            for (int i = 0; i < RowCount; i++)
            {
                for (int c = 0; c < ColumnCount; c++)
                {
                    string label = RowName(i) + "/" + CellName(c);
                    var cell = (RectTransform)FindChild(window, label);
                    Assert.IsTrue(cell.TryGetComponent(out Button _), label + " 에 Button 이 없다");
                    Assert.GreaterOrEqual(cell.rect.width, MinCellWidth, label + " 의 폭이 너무 좁다");
                    Assert.GreaterOrEqual(cell.rect.height, MinCellHeight, label + " 의 높이가 너무 낮다");
                }
            }

            // 꺼져 있는 것을 잠깐 켜서 보고 되돌린다. 사이에 프레임을 넘기지 않는다.
            GameObject[] toggled = FindToggled();
            bool[] wasActive = ShowAll(toggled);
            try
            {
                // 줄 넷과 머리줄의 제목, 호감도, 상자의 수, Take, Close 와 발치 줄의 넷이 창 안에 있고 서로 겹치지 않는다.
                var windowCorners = new Vector3[CornerCount];
                window.GetWorldCorners(windowCorners);
                Vector3[][] corners = CollectCorners(window, names, windowCorners, WindowName);
                AssertNoOverlap(corners, names, string.Empty);

                // 줄마다 이름, 동전, 일당, 버튼 셋, 상태가 그 줄의 판 안에 있고 서로 겹치지 않는다.
                for (int i = 0; i < RowCount; i++)
                {
                    Transform row = FindChild(window, RowName(i));
                    Vector3[][] partCorners = CollectCorners(row, partNames, corners[i], RowName(i));
                    AssertNoOverlap(partCorners, partNames, RowName(i) + " 의 ");
                }
            }
            finally
            {
                RestoreAll(toggled, wasActive);
            }
        }

        [UnityTest]
        public IEnumerator Window_TapTargets_AreBlockerButtonsOnly()
        {
            yield return LoadGameFrozen();
            Transform content = FindChild(WorkWindow.transform, ContentName);
            var blocker = (RectTransform)FindChild(content, BlockerName);
            Transform window = FindChild(content, WindowName);

            // 루트는 늘 켜져 있고, 창의 내용만 꺼진 채로 저장돼 있다.
            Assert.IsTrue(WorkWindow.gameObject.activeSelf, WorkName + " 은 켜져 있어야 한다");
            Assert.IsFalse(content.gameObject.activeSelf, ContentName + " 는 꺼진 채로 시작한다");

            // 가림막은 핫바와 월드 탭을 막고, Close 와 Take 와 빈 자리 채우기와 줄마다의 주민 셋은 버튼이다.
            var tapTargets = new List<Graphic>();
            tapTargets.Add(RequireTapTarget(blocker));
            tapTargets.Add(RequireTapTarget(FindChild(window, CloseButtonName)));
            tapTargets.Add(RequireTapTarget(FindChild(window, CrateName + "/" + TakeButtonName)));
            tapTargets.Add(RequireTapTarget(FindChild(window, FillButtonName)));
            for (int i = 0; i < RowCount; i++)
            {
                for (int c = 0; c < ColumnCount; c++)
                {
                    tapTargets.Add(RequireTapTarget(FindChild(window, RowName(i) + "/" + CellName(c))));
                }
            }

            // 그 밖의 것(창의 판, 줄의 판, 동전 그림, 글자)은 탭을 가리지 않는다. 꺼져 있는 것까지 본다.
            Graphic[] graphics = WorkWindow.GetComponentsInChildren<Graphic>(true);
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

            Assert.AreEqual(WorkTapTargetCount, receivingCount, "탭을 받는 것은 가림막 하나, Close 하나, Take 하나, 빈 자리 채우기 하나, 주민의 버튼 열둘뿐이다");

            // 꺼져 있는 창을 잠깐 켜서 보고 다시 끈다. 사이에 프레임을 넘기지 않는다.
            content.gameObject.SetActive(true);
            try
            {
                // 가림막은 화면 전체를 덮는다. 핫바에는 잠금이 없어 가림막이 덮어야만 창이 떠 있는 동안 눌리지 않는다.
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
        public IEnumerator Notice_WorkTexts_FitThePlate()
        {
            yield return LoadGameFrozen();
            Transform plate = FindChild(FindHudChild(NoticeName), PlateName);
            TMP_Text noticeLabel = FindText(plate, LabelName);
            Assert.IsFalse(plate.gameObject.activeSelf, "전제: 안내의 판은 꺼진 채로 시작한다");
            string shownNotice = noticeLabel.text;

            // 꺼져 있는 안내의 판을 잠깐 켜서 보고 다시 끈다. 사이에 프레임을 넘기지 않는다.
            plate.gameObject.SetActive(true);
            try
            {
                Canvas.ForceUpdateCanvases();
                AssertTextFits(noticeLabel, HiredText, NoticeName + "/" + LabelName);
                AssertTextFits(noticeLabel, WidestGotText, NoticeName + "/" + LabelName);
            }
            finally
            {
                noticeLabel.text = shownNotice;
                plate.gameObject.SetActive(false);
            }
        }

        [UnityTest]
        public IEnumerator Summary_Body_FitsThirteenLinesBetweenTitleAndHint()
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

                // 어느 줄도 접히지 않고 세로로 넘치지 않는다. 줄을 다 쌓은 높이가 상자의 높이 안이다.
                string bodyPath = DaySummaryName + "/" + BodyName;
                AssertTextFits(body, LongestSummaryBody, bodyPath);
                Assert.LessOrEqual(
                    body.preferredHeight, body.rectTransform.rect.height + LayoutTolerance, bodyPath + " 의 줄이 상자보다 높다");

                // 가장 긴 제목이 제목의 상자에 들어가고, 그것을 넣은 패널이 캔버스 안이다.
                AssertTextFits(title, LongestSummaryTitle, DaySummaryName + "/" + TitleName);
                Canvas.ForceUpdateCanvases();
                AssertRectsInsideCanvas((RectTransform)panel);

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
            return RowNamePrefix + row.ToString(CultureInfo.InvariantCulture);
        }

        private static string CellName(int column)
        {
            return CellNamePrefix + column.ToString(CultureInfo.InvariantCulture);
        }

        // 켰다 꺼지는 것들: 창의 내용(첫 자리), 줄 넷, 상자의 묶음. 일이 하나뿐일 때는 주인이 나머지 줄과 상자를 꺼 둔다.
        private GameObject[] FindToggled()
        {
            Transform content = FindChild(WorkWindow.transform, ContentName);
            Transform window = FindChild(content, WindowName);
            var toggled = new List<GameObject> { content.gameObject };
            for (int i = 0; i < RowCount; i++)
            {
                toggled.Add(FindChild(window, RowName(i)).gameObject);
            }

            toggled.Add(FindChild(window, CrateName).gameObject);
            return toggled.ToArray();
        }

        // 전부 켜고 배치를 다시 계산한다. 켜기 전의 모습을 돌려준다 (RestoreAll 에 넘긴다).
        private static bool[] ShowAll(GameObject[] toggled)
        {
            var wasActive = new bool[toggled.Length];
            for (int i = 0; i < toggled.Length; i++)
            {
                wasActive[i] = toggled[i].activeSelf;
                toggled[i].SetActive(true);
            }

            Canvas.ForceUpdateCanvases();
            return wasActive;
        }

        private static void RestoreAll(GameObject[] toggled, bool[] wasActive)
        {
            for (int i = 0; i < toggled.Length; i++)
            {
                toggled[i].SetActive(wasActive[i]);
            }
        }

        // 씬에 저장된 글자를 그대로 재는 자리: 그 글자가 기대와 같은지 먼저 본다.
        private static void AddSceneText(
            Transform window, string path, string expected, List<TMP_Text> texts, List<string> widest, List<string> paths)
        {
            Assert.AreEqual(expected, FindText(window, path).text, path + " 의 글자");
            AddText(window, path, expected, texts, widest, paths);
        }

        private static void AddText(
            Transform window, string path, string shownText, List<TMP_Text> texts, List<string> widest, List<string> paths)
        {
            texts.Add(FindText(window, path));
            widest.Add(shownText);
            paths.Add(path);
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

        // 글자를 넣고 다시 그려, 세로로 넘치지 않고 가장 긴 줄이 사각형의 폭에 들어가는지 본다.
        // 켜져 있는 글자에만 쓴다. 넣은 글자는 부른 쪽이 되돌린다.
        private static void AssertTextFits(TMP_Text text, string shownText, string path)
        {
            Assert.IsTrue(text.gameObject.activeInHierarchy, path + " 이 꺼져 있어 잴 수 없다");
            text.text = shownText;
            text.ForceMeshUpdate();
            Assert.IsFalse(text.isTextOverflowing, path + " 이 세로로 넘친다: " + shownText);
            Assert.LessOrEqual(
                text.GetPreferredValues().x, text.rectTransform.rect.width + LayoutTolerance, path + " 이 가로로 넘친다: " + shownText);
        }

        // parent 아래의 이름들의 네 모서리를 모은다. 하나하나가 outer 안에 있어야 한다.
        private static Vector3[][] CollectCorners(Transform parent, List<string> names, Vector3[] outer, string outerName)
        {
            var corners = new Vector3[names.Count][];
            for (int i = 0; i < names.Count; i++)
            {
                corners[i] = new Vector3[CornerCount];
                ((RectTransform)FindChild(parent, names[i])).GetWorldCorners(corners[i]);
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
    }
}
