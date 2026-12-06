using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 도감 창의 배치 실수를 화면을 보지 않고 잡는다. 전부 [정지] 다.
    /// UI_Hud 는 Screen Space Overlay 라 월드 좌표가 곧 화면 픽셀이다. 그래서 포함과 겹침은 월드 모서리로 비교하고,
    /// 크기는 캔버스 단위인 로컬 rect 로 잰다 (FurnitureLayoutTests 와 같은 방식이다).
    /// 창의 내용은 꺼진 채로 저장돼 있다. 잠깐 켜서 재고 다시 끈다.
    /// 씬의 루트와 HUD 의 자식의 순서, 창의 배선도 여기서 본다.
    /// </summary>
    public sealed class AlmanacLayoutTests : SceneTestBase
    {
        private const string AlmanacName = "UI_Almanac";
        private const string AlmanacRootName = "Almanac";
        private const string ClockName = "Clock";

        // 도감 창 아래의 이름.
        private const string ContentName = "Content";
        private const string WindowName = "Window";
        private const string TitleName = "Title";
        private const string ProgressName = "Progress";
        private const string TrophyName = "Trophy";
        private const string ClaimButtonName = "ClaimButton";
        private const string TabNamePrefix = "Tab";
        private const string CellNamePrefix = "Cell";
        private const string IconName = "Icon";
        private const string NameName = "Name";
        private const string DetailName = "Detail";
        private const string MarkNamePrefix = "Mark";
        private const string MarkRowName = "표시 열";

        // 창의 탭과 칸, 칸 하나의 표시의 수. 빌더가 만드는 수와 같다.
        private const int TabCapacity = 8;
        private const int CellCapacity = 10;
        private const int MarksPerCell = 10;

        // 씬에 저장된 글자.
        private const string SavedTitleText = "Almanac";
        private const string SavedProgressText = "0/0";

        // 가장 길쭉한 화면(19.5:9)의 캔버스 높이와 가장 좁은 화면(4:3)의 캔버스 폭, 시계의 위 여백과 높이 (캔버스 단위).
        // 창의 윗변이 그 화면의 시계 아래에 놓이고 창의 폭이 그 화면에 들어가는지를 로컬 값으로 고정한다.
        private const float TallestScreenCanvasHeight = 978.9f;
        private const float NarrowestScreenCanvasWidth = 1662.77f;
        private const float ClockTopMargin = 24f;
        private const float ClockHeight = 84f;

        // 버튼이 이보다 작으면 손가락으로 누르기 어렵다 (캔버스 단위. 빌더의 값은 탭 196 x 84, Claim 과 Close 240 x 96 이다).
        private const float MinButtonWidth = 180f;
        private const float MinButtonHeight = 80f;

        // 월드 모서리를 비교할 때 봐주는 오차 (화면 픽셀).
        private const float LayoutTolerance = 0.5f;

        // GetWorldCorners 가 채우는 순서: 왼쪽 아래, 왼쪽 위, 오른쪽 위, 오른쪽 아래.
        private const int CornerCount = 4;
        private const int BottomLeft = 0;
        private const int TopRight = 2;

        [UnityTest]
        public IEnumerator Hud_Almanac_IsBetweenFurnitureAndNotice()
        {
            yield return LoadGameFrozen();
            Assert.IsTrue(FindHudChild(AlmanacName) == AlmanacWindow.transform, "UI_Hud/" + AlmanacName + " 이 도감 창이 아니다");

            // 자식 순서가 그리는 순서다. 도감 창은 핫바 위에 그려져 탭을 가로채고, 새 항목의 안내는 창 위에 그려진다.
            int furniture = FindHudChild(FurnitureName).GetSiblingIndex();
            int almanac = FindHudChild(AlmanacName).GetSiblingIndex();
            int notice = FindHudChild(NoticeName).GetSiblingIndex();
            Assert.Less(furniture, almanac, FurnitureName + " 는 " + AlmanacName + " 보다 먼저 그려져야 한다");
            Assert.Less(almanac, notice, AlmanacName + " 는 " + NoticeName + " 보다 먼저 그려져야 한다");
        }

        [UnityTest]
        public IEnumerator Window_FitsBothAspects()
        {
            yield return LoadGameFrozen();
            RectTransform clock = FindHudChild(ClockName);
            RectTransform notice = FindHudChild(NoticeName);
            Transform content = FindChild(AlmanacWindow.transform, ContentName);
            var window = (RectTransform)FindChild(content, WindowName);
            Assert.IsFalse(content.gameObject.activeSelf, "전제: 도감 창의 내용은 꺼진 채로 시작한다");

            // 꺼져 있는 창을 잠깐 켜서 보고 다시 끈다. 사이에 프레임을 넘기지 않는다.
            content.gameObject.SetActive(true);
            try
            {
                Canvas.ForceUpdateCanvases();
                AssertRectsInsideCanvas(window);

                // 창은 안내의 위, 시계의 아래에 놓인다. 새 항목의 안내와 시계가 창에 가려지지 않는다.
                var windowCorners = new Vector3[CornerCount];
                var noticeCorners = new Vector3[CornerCount];
                var clockCorners = new Vector3[CornerCount];
                window.GetWorldCorners(windowCorners);
                notice.GetWorldCorners(noticeCorners);
                clock.GetWorldCorners(clockCorners);
                Assert.GreaterOrEqual(
                    windowCorners[BottomLeft].y, noticeCorners[TopRight].y - LayoutTolerance, WindowName + " 가 " + NoticeName + " 와 겹친다");
                Assert.LessOrEqual(
                    windowCorners[TopRight].y, clockCorners[BottomLeft].y + LayoutTolerance, WindowName + " 가 " + ClockName + " 과 겹친다");
            }
            finally
            {
                content.gameObject.SetActive(false);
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
        public IEnumerator Window_HeaderTabsAndCells_DoNotOverlap()
        {
            yield return LoadGameFrozen();
            Transform content = FindChild(AlmanacWindow.transform, ContentName);
            var window = (RectTransform)FindChild(content, WindowName);

            // 창의 자식은 머리줄의 다섯, 탭 여덟, 칸 열의 순서다 (이 순서가 names 의 순서다).
            var names = new List<string> { TitleName, ProgressName, TrophyName, ClaimButtonName, CloseButtonName };
            for (int i = 0; i < TabCapacity; i++)
            {
                names.Add(TabName(i));
            }

            for (int i = 0; i < CellCapacity; i++)
            {
                names.Add(CellName(i));
            }

            Assert.AreEqual(names.Count, window.childCount, WindowName + " 의 자식 수");
            for (int i = 0; i < names.Count; i++)
            {
                Assert.AreEqual(names[i], window.GetChild(i).name, WindowName + " 의 자식 순서: " + Text(i));
            }

            // 꺼져 있는 창을 잠깐 켜서 보고 다시 끈다. 사이에 프레임을 넘기지 않는다.
            content.gameObject.SetActive(true);
            try
            {
                Canvas.ForceUpdateCanvases();
                var windowCorners = new Vector3[CornerCount];
                window.GetWorldCorners(windowCorners);
                Vector3[][] corners = CollectCorners(window, names, windowCorners, WindowName);
                AssertNoOverlap(corners, names, string.Empty);
            }
            finally
            {
                content.gameObject.SetActive(false);
            }

            // 크기는 로컬 rect(캔버스 단위)로 잰다. 꺼져 있어도 같다.
            var buttonNames = new List<string> { ClaimButtonName, CloseButtonName };
            for (int i = 0; i < TabCapacity; i++)
            {
                buttonNames.Add(TabName(i));
            }

            foreach (string buttonName in buttonNames)
            {
                var button = (RectTransform)FindChild(window, buttonName);
                Assert.IsTrue(button.TryGetComponent(out Button _), buttonName + " 에 Button 이 없다");
                Assert.GreaterOrEqual(button.rect.width, MinButtonWidth, buttonName + " 의 폭이 너무 좁다");
                Assert.GreaterOrEqual(button.rect.height, MinButtonHeight, buttonName + " 의 높이가 너무 낮다");
            }
        }

        [UnityTest]
        public IEnumerator Cell_Parts_StayInsideCellAndApart()
        {
            yield return LoadGameFrozen();
            Transform content = FindChild(AlmanacWindow.transform, ContentName);
            Transform window = FindChild(content, WindowName);
            var partNames = new List<string> { IconName, NameName, DetailName };
            var allNames = new List<string> { IconName, NameName, DetailName, MarkRowName };

            // 꺼져 있는 창을 잠깐 켜서 보고 다시 끈다. 사이에 프레임을 넘기지 않는다. 표시는 꺼져 있어도 자리를 잰다.
            content.gameObject.SetActive(true);
            try
            {
                Canvas.ForceUpdateCanvases();
                for (int i = 0; i < CellCapacity; i++)
                {
                    var cell = (RectTransform)FindChild(window, CellName(i));
                    Assert.AreEqual(partNames.Count + MarksPerCell, cell.childCount, CellName(i) + " 의 자식 수");
                    var cellCorners = new Vector3[CornerCount];
                    cell.GetWorldCorners(cellCorners);

                    // 그림, 이름, 자세한 줄이 칸 안에 있다.
                    Vector3[][] partCorners = CollectCorners(cell, partNames, cellCorners, CellName(i));

                    // 표시 열은 열 개를 감싸는 사각형으로 본다. 하나하나가 칸 안에 있고 서로 겹치지 않는다.
                    var markNames = new List<string>();
                    for (int k = 0; k < MarksPerCell; k++)
                    {
                        markNames.Add(MarkName(k));
                    }

                    Vector3[][] markCorners = CollectCorners(cell, markNames, cellCorners, CellName(i));
                    AssertNoOverlap(markCorners, markNames, CellName(i) + " 의 ");

                    // 그림, 이름, 자세한 줄, 표시 열의 어느 둘도 겹치지 않는다 (이름과 자세한 줄 포함).
                    var all = new Vector3[allNames.Count][];
                    for (int p = 0; p < partCorners.Length; p++)
                    {
                        all[p] = partCorners[p];
                    }

                    all[partCorners.Length] = Bounds(markCorners);
                    AssertNoOverlap(all, allNames, CellName(i) + " 의 ");
                }
            }
            finally
            {
                content.gameObject.SetActive(false);
            }
        }

        [UnityTest]
        public IEnumerator Scene_Roots_AlmanacIsBetweenPetsAndHud()
        {
            yield return LoadGameFrozen();
            Transform almanacRoot = Almanac.transform;
            GameObject petsRoot = GameObject.Find(PetsRootName);
            GameObject hudRoot = GameObject.Find(HudCanvasName);
            Assert.IsTrue(petsRoot != null, "게임 씬에 루트가 없다: " + PetsRootName);
            Assert.IsTrue(hudRoot != null, "게임 씬에 루트가 없다: " + HudCanvasName);

            Assert.AreEqual(AlmanacRootName, almanacRoot.name, "도감의 주인의 이름");
            Assert.IsNull(almanacRoot.parent, AlmanacRootName + " 가 씬의 루트가 아니다");
            Assert.IsNull(petsRoot.transform.parent, PetsRootName + " 가 씬의 루트가 아니다");
            Assert.IsNull(hudRoot.transform.parent, HudCanvasName + " 가 씬의 루트가 아니다");
            Assert.Less(
                petsRoot.transform.GetSiblingIndex(), almanacRoot.GetSiblingIndex(), AlmanacRootName + " 가 " + PetsRootName + " 보다 앞이다");
            Assert.Less(
                almanacRoot.GetSiblingIndex(), hudRoot.transform.GetSiblingIndex(), AlmanacRootName + " 가 " + HudCanvasName + " 보다 뒤다");
        }

        [UnityTest]
        public IEnumerator Scene_AlmanacWiring_IsComplete()
        {
            yield return LoadGameFrozen();

            Assert.IsNotNull(Almanac, "도감의 주인이 없다");
            Assert.IsNotNull(AlmanacWindow, "도감 창이 없다");
            Assert.IsNotNull(AlmanacData, "도감의 표가 없다");
            Assert.AreEqual(TabCapacity, AlmanacWindow.TabCapacity, "창의 탭의 수");
            Assert.AreEqual(CellCapacity, AlmanacWindow.CellCapacity, "창의 칸의 수");
            Assert.AreEqual(MarksPerCell, AlmanacWindow.MarksPerCell, "칸 하나의 표시의 수");

            // 씬에 저장된 글자. 진행은 주인이 창을 띄울 때 넣는다.
            Assert.IsFalse(AlmanacWindow.IsOpen, "전제: 도감 창이 닫혀 있다");
            Assert.AreEqual(SavedTitleText, AlmanacWindow.TitleText, "씬에 저장된 제목");
            Assert.AreEqual(SavedProgressText, AlmanacWindow.ProgressText, "닫힌 창의 진행");

            // 창을 열면 주인이 탭과 칸을 채운다. 배선이 빠졌으면 여기서 예외나 오류 로그가 난다.
            yield return OpenAlmanac();
            Assert.Greater(AlmanacWindow.TabCount, 0, "연 창에 탭이 없다");
            Assert.Greater(AlmanacWindow.CellCount, 0, "연 창에 칸이 없다");
            Assert.AreNotEqual(SavedProgressText, AlmanacWindow.ProgressText, "연 창의 진행이 채워지지 않았다");
            LogAssert.NoUnexpectedReceived();
            yield return CloseAlmanac();
        }

        private static string TabName(int tab)
        {
            return TabNamePrefix + Text(tab);
        }

        private static string CellName(int cell)
        {
            return CellNamePrefix + Text(cell);
        }

        private static string MarkName(int mark)
        {
            return MarkNamePrefix + Text(mark);
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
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

        // 사각형들을 감싸는 사각형의 네 모서리 (GetWorldCorners 의 순서).
        private static Vector3[] Bounds(Vector3[][] corners)
        {
            Vector3 min = corners[0][BottomLeft];
            Vector3 max = corners[0][TopRight];
            for (int i = 1; i < corners.Length; i++)
            {
                min = Vector3.Min(min, corners[i][BottomLeft]);
                max = Vector3.Max(max, corners[i][TopRight]);
            }

            return new[] { min, new Vector3(min.x, max.y, min.z), max, new Vector3(max.x, min.y, min.z) };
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
