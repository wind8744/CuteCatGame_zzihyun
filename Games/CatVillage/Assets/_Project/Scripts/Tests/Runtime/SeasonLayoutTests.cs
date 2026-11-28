using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using NUnit.Framework;
using TMPro;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 계절이 들어간 시계 글자와 아홉 줄짜리 정산 본문의 배치 실수를 화면을 보지 않고 잡는다. 전부 [정지] 다.
    /// 비교는 EconomyLayoutTests 와 같은 방식이다: 포함과 위아래는 월드 모서리로, 글자는 그 자리에서 넣어 잰다.
    /// </summary>
    public sealed class SeasonLayoutTests : SceneTestBase
    {
        private const string ClockLabelPath = "Clock/Label";
        private const string TitleName = "Title";
        private const string BodyName = "Body";
        private const string HintName = "Hint";

        // 시계와 정산 제목이 보일 수 있는 가장 넓은 글자 (날짜의 상한은 해 8929 다).
        private const string WidestClockText = "Summer 28  24:00";
        private const string WidestSummaryTitle = "Summer 28, Year 8929";

        // 정산 본문이 가장 길 때: 강제 취침의 첫 줄, 수 줄 일곱, 계절이 바뀐 줄. 그동안 화면은 첫 줄, 수 줄 넷, 계절이 바뀐 줄이다.
        private const string LongestSleepBody =
            "Dozed off. A neighbor carried you home.\nHarvested: 792\nCrops grew: 26\nOut of season: 26\n"
            + "Foraged: 99\nFish caught: 99\nShipped: 792\nEarned: 999999\nSummer has come.";
        private const string LongestAwayBody =
            "3 days passed.\nCrops grew: 26\nOut of season: 26\nShipped: 792\nEarned: 999999\nSummer has come.";

        // 월드 모서리를 비교할 때 봐주는 오차 (화면 픽셀).
        private const float LayoutTolerance = 0.5f;

        // GetWorldCorners 가 채우는 순서: 왼쪽 아래, 왼쪽 위, 오른쪽 위, 오른쪽 아래.
        private const int CornerCount = 4;
        private const int BottomLeft = 0;
        private const int TopLeft = 1;
        private const int TopRight = 2;

        [UnityTest]
        public IEnumerator Hud_Clock_FitsWidestSeasonText()
        {
            yield return LoadGameFrozen();
            TMP_Text label = FindText(FindHudCanvas(), ClockLabelPath);
            string shownText = label.text;

            try
            {
                AssertTextFits(label, WidestClockText, ClockLabelPath);
            }
            finally
            {
                label.text = shownText;
            }
        }

        [UnityTest]
        public IEnumerator Summary_Body_FitsNineLinesBetweenTitleAndHint()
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

                // 하루 정산의 가장 넓은 제목과 가장 긴 본문 (아홉 줄). 어느 줄도 접히지 않고 세로로 넘치지 않는다.
                AssertTextFits(title, WidestSummaryTitle, DaySummaryName + "/" + TitleName);
                AssertTextFits(body, LongestSleepBody, DaySummaryName + "/" + BodyName);

                // 그동안 화면의 가장 긴 본문 (여섯 줄).
                AssertTextFits(body, LongestAwayBody, DaySummaryName + "/" + BodyName);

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
            }
            finally
            {
                title.text = shownTitle;
                body.text = shownBody;
                panel.gameObject.SetActive(false);
            }
        }

        private static RectTransform FindHudCanvas()
        {
            GameObject canvasObject = GameObject.Find(HudCanvasName);
            Assert.IsTrue(canvasObject != null, "게임 씬에 캔버스가 없다: " + HudCanvasName);
            Assert.IsTrue(canvasObject.TryGetComponent(out Canvas canvas), HudCanvasName + " 에 Canvas 가 없다");
            return (RectTransform)canvas.rootCanvas.transform;
        }

        // 꺼져 있는 자식도 찾는다. childPath 는 "Clock/Label" 처럼 여러 단계여도 된다.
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
                for (int corner = 0; corner < corners.Length; corner++)
                {
                    string prefix = rects[i].name + " 이 " + canvas.name + " 의 ";
                    Assert.GreaterOrEqual(corners[corner].x, canvasCorners[BottomLeft].x - LayoutTolerance, prefix + "왼쪽으로 나간다");
                    Assert.LessOrEqual(corners[corner].x, canvasCorners[TopRight].x + LayoutTolerance, prefix + "오른쪽으로 나간다");
                    Assert.GreaterOrEqual(corners[corner].y, canvasCorners[BottomLeft].y - LayoutTolerance, prefix + "아래로 나간다");
                    Assert.LessOrEqual(corners[corner].y, canvasCorners[TopRight].y + LayoutTolerance, prefix + "위로 나간다");
                }
            }
        }
    }
}
