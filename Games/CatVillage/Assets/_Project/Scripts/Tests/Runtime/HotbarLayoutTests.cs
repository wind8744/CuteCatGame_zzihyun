using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatVillage.UI;
using CatGames.UI;
using NUnit.Framework;
using TMPro;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 접는 핫바(M10c S5)와 안내의 배치 실수를 화면을 보지 않고 잡는다. 전부 [정지] 다.
    /// UI_Hud 는 Screen Space Overlay 라 월드 좌표가 곧 화면 픽셀이다. 그래서 포함, 겹침, 위아래는 월드 모서리로 비교하고,
    /// 크기는 캔버스 단위인 로컬 rect 로 잰다 (배치 화면에서 칸의 월드 한 변은 46 픽셀쯤이라 크기를 월드로 재면 안 된다).
    /// </summary>
    public sealed class HotbarLayoutTests : SceneTestBase
    {
        // UI_Hud 의 자식 가운데 바탕 클래스에 이름이 없는 것.
        private const string ClockName = "Clock";
        private const string ScreenFaderName = "ScreenFader";

        // Hotbar 와 Notice 아래의 이름.
        private const string SlotNamePrefix = "Slot";
        private const string CountName = "Count";
        private const string PlateName = "Plate";
        private const string LabelName = "Label";
        private const string DialogueWindowPath = "UI_Dialogue/Window";

        private const string BagFullText = "Bag is full";

        // 수량 글자가 보일 수 있는 가장 넓은 값 (최대 묶음 99).
        private const string WidestCountText = "99";

        // 월드 모서리를 비교할 때 봐주는 오차 (화면 픽셀).
        private const float LayoutTolerance = 0.5f;

        // 칸의 그림의 한 변의 하한 (캔버스 단위. 빌더의 값은 120 이다). 누르는 영역은 따로 MinTapCanvasSize 로 본다 (M10c R1).
        private const float MinSlotSize = 110f;

        // 접힌 핫바가 가리는 폭의 상한 (화면 폭에 대한 비율). M10c 의 끝났다는 기준이다.
        private const float MaxCollapsedWidthRatio = 0.1f;

        // 펼친 판의 칸 줄: 한 줄에 넷, 세 줄 (M10d R2: 오른손 엄지가 닿게 뭉치 위로 세로로 올렸다).
        private const int SlotsPerRow = 4;
        private const int RowCount = 3;

        // 노치 기기(가로)의 Safe Area 를 화면에 대한 비율로 흉내 낸다: 844 × 390 pt 에서 좌우 47, 아래 21 (홈 막대).
        private const float NotchSideRatio = 47f / 844f;
        private const float HomeBarRatio = 21f / 390f;

        // 탭을 받는 것: 접혀 있으면 Toggle 하나, 펼치면 Toggle, 판, 칸 열둘.
        private const int CollapsedTapTargetCount = 1;
        private const int ExpandedFrameTapTargetCount = 2;

        // GetWorldCorners 가 채우는 순서: 왼쪽 아래, 왼쪽 위, 오른쪽 위, 오른쪽 아래.
        private const int CornerCount = 4;
        private const int BottomLeft = 0;
        private const int TopLeft = 1;
        private const int TopRight = 2;

        private const float Half = 0.5f;

        [UnityTest]
        public IEnumerator Hud_Hotbar_StartsCollapsedInBottomRightCorner()
        {
            yield return LoadGameFrozen();
            RectTransform bar = FindHudChild(HotbarName);

            var bottomRight = new Vector2(1f, 0f);
            Assert.AreEqual(bottomRight, bar.anchorMin, HotbarName + " 의 anchorMin");
            Assert.AreEqual(bottomRight, bar.anchorMax, HotbarName + " 의 anchorMax");
            Assert.AreEqual(bottomRight, bar.pivot, HotbarName + " 의 pivot");
            Assert.IsFalse(Hotbar.IsExpanded, "핫바는 접힌 채로 시작한다");
            Assert.IsFalse(FindChild(bar, HotbarPanelName).gameObject.activeSelf, "펼친 판은 꺼진 채로 시작한다");

            Canvas.ForceUpdateCanvases();
            AssertRectsInsideCanvas(bar);

            // 오른쪽 아래 사분면 안이다.
            var corners = new Vector3[CornerCount];
            ((RectTransform)HotbarToggle()).GetWorldCorners(corners);
            Assert.Greater(corners[BottomLeft].x, Screen.width * Half, HotbarToggleName + " 가 화면 오른쪽 반에 있지 않다");
            Assert.Less(corners[TopLeft].y, Screen.height * Half, HotbarToggleName + " 가 화면 아래 반에 있지 않다");
        }

        [UnityTest]
        public IEnumerator Hotbar_Collapsed_CoversUnderTenthOfScreenWidth()
        {
            yield return LoadGameFrozen();
            Canvas.ForceUpdateCanvases();

            // 접혀 있을 때 탭을 받는 것(가리는 것)은 Toggle 하나뿐이고, 그 폭이 화면 폭의 10% 아래다.
            List<Graphic> receiving = ActiveTapTargets(FindHudChild(HotbarName));
            Assert.AreEqual(CollapsedTapTargetCount, receiving.Count, "접힌 핫바에서 탭을 받는 것은 Toggle 하나다");
            Assert.AreEqual(HotbarToggleName, receiving[0].name, "접힌 핫바에서 탭을 받는 것");

            var corners = new Vector3[CornerCount];
            receiving[0].rectTransform.GetWorldCorners(corners);
            float width = corners[TopRight].x - corners[BottomLeft].x;
            Assert.Less(width / Screen.width, MaxCollapsedWidthRatio, "접힌 핫바가 화면 폭의 10% 이상을 가린다");
            Assert.GreaterOrEqual(
                ((RectTransform)FindChild(Hotbar.transform, HotbarToggleName + "/" + HotbarHeldName)).rect.width,
                MinSlotSize, "접힌 칸이 너무 좁다");
        }

        [UnityTest]
        public IEnumerator Hotbar_Expanded_TwelveSlotsInThreeRowsAboveToggle()
        {
            yield return LoadGameFrozen();
            ExpandHotbar();
            RectTransform panel = (RectTransform)FindChild(Hotbar.transform, HotbarPanelName);
            RectTransform toggle = (RectTransform)HotbarToggle();
            AssertRectsInsideCanvas(FindHudChild(HotbarName));

            Assert.AreEqual(PlayModeTestHelpers.BagSlotCount, panel.childCount, HotbarPanelName + " 의 자식은 칸 열둘이어야 한다");
            Assert.AreEqual(SlotsPerRow * RowCount, PlayModeTestHelpers.BagSlotCount, "전제: 가방은 4 × 3 칸이다");

            var panelCorners = new Vector3[CornerCount];
            var toggleCorners = new Vector3[CornerCount];
            var corners = new Vector3[CornerCount];
            panel.GetWorldCorners(panelCorners);
            toggle.GetWorldCorners(toggleCorners);

            // 판은 조작 뭉치 바로 위에 뜬다: Toggle 위이고, Toggle 을 덮어 가로로 걸치며 (손가락이 멀리 가지 않는다),
            // 오른변은 뭉치의 오른변(동작 버튼 그림)이다 (M10d S6a: Toggle 에 맞추면 4:3 에서 조이스틱 구역에 들어간다).
            Assert.GreaterOrEqual(
                panelCorners[BottomLeft].y, toggleCorners[TopLeft].y - LayoutTolerance, HotbarPanelName + " 가 " + HotbarToggleName + " 와 겹친다");
            Assert.LessOrEqual(panelCorners[BottomLeft].x, toggleCorners[BottomLeft].x, HotbarPanelName + " 가 " + HotbarToggleName + " 의 왼변에 걸치지 않는다");
            Assert.GreaterOrEqual(panelCorners[TopRight].x, toggleCorners[TopRight].x, HotbarPanelName + " 가 " + HotbarToggleName + " 의 오른변에 걸치지 않는다");
            var actionPicture = (RectTransform)FindHudChild(ActionButtonName).Find("Picture");
            actionPicture.GetWorldCorners(corners);
            Assert.AreEqual(corners[TopRight].x, panelCorners[TopRight].x, LayoutTolerance, HotbarPanelName + " 의 오른변이 동작 버튼의 오른변이 아니다");

            float[] rowTops = new float[RowCount];
            for (int i = 0; i < panel.childCount; i++)
            {
                Transform child = panel.GetChild(i);
                Assert.AreEqual(SlotName(i), child.name, HotbarPanelName + " 의 " + i.ToString(CultureInfo.InvariantCulture) + " 번째 자식");
                Assert.IsTrue(child.TryGetComponent(out Button _), child.name + " 에 Button 이 없다");

                var slot = (RectTransform)child;
                slot.GetWorldCorners(corners);
                AssertCornersInside(corners, panelCorners, child.name, HotbarPanelName);
                Assert.GreaterOrEqual(slot.rect.width, MinSlotSize, child.name + " 의 폭이 너무 좁다");
                Assert.GreaterOrEqual(slot.rect.height, MinSlotSize, child.name + " 의 높이가 너무 낮다");
                Vector2 hit = PlayModeTestHelpers.HitSize(slot.GetComponent<Button>().targetGraphic);
                float minTapSize = PlayModeTestHelpers.MinTapCanvasSize(slot.GetComponentInParent<CanvasScaler>());
                Assert.GreaterOrEqual(Mathf.Min(hit.x, hit.y), minTapSize, child.name + " 의 누르는 영역이 가장 작은 화면에서 44 pt 보다 작다");

                // 같은 줄은 같은 높이이고 왼쪽에서 오른쪽으로 겹치지 않는다. 0 번 줄이 위다.
                int column = i % SlotsPerRow;
                int row = i / SlotsPerRow;
                if (column == 0)
                {
                    rowTops[row] = corners[TopLeft].y;
                }
                else
                {
                    Assert.AreEqual(rowTops[row], corners[TopLeft].y, LayoutTolerance, child.name + " 이 줄에서 어긋났다");
                    var previous = (RectTransform)panel.GetChild(i - 1);
                    var previousCorners = new Vector3[CornerCount];
                    previous.GetWorldCorners(previousCorners);
                    Assert.LessOrEqual(
                        previousCorners[TopRight].x, corners[BottomLeft].x + LayoutTolerance, previous.name + " 과 " + child.name + " 이 겹친다");
                }
            }

            for (int row = 1; row < RowCount; row++)
            {
                Assert.Greater(rowTops[row - 1], rowTops[row], row.ToString(CultureInfo.InvariantCulture) + " 번 줄이 그 앞 줄보다 위다 (0 번 줄이 맨 위)");
            }
        }

        [UnityTest]
        public IEnumerator Hotbar_WithNotchSafeArea_StaysInsideSafeArea()
        {
            yield return LoadGameFrozen();
            SafeAreaFitter fitter = FindHudCanvas().GetComponent<SafeAreaFitter>();
            Assert.IsNotNull(fitter, HudCanvasName + " 에 SafeAreaFitter 가 없다. 월드 빌더를 다시 돌린다");
            Rect original = fitter.AppliedSafeArea;

            float side = Screen.width * NotchSideRatio;
            float bottom = Screen.height * HomeBarRatio;
            var notch = new Rect(side, bottom, Screen.width - side * 2f, Screen.height - bottom);
            try
            {
                fitter.Apply(notch);
                ExpandHotbar();

                // 가장자리에 붙은 것과 창의 판은 Safe Area 안이다.
                AssertInsideRect((RectTransform)HotbarToggle(), notch);
                AssertInsideRect((RectTransform)FindChild(Hotbar.transform, HotbarPanelName), notch);
                AssertInsideRect(FindHudChild(NoticeName), notch);
                AssertInsideRect(FindHudChild(ClockName), notch);
                AssertInsideRect((RectTransform)FindChild(FindHudCanvas(), DialogueWindowPath), notch);

                // 화면 전체를 덮는 것(페이더)은 노치 쪽까지 그대로 덮어 탭이 새지 않는다.
                var fader = FindHudChild(ScreenFaderName);
                var corners = new Vector3[CornerCount];
                fader.GetWorldCorners(corners);
                Assert.AreEqual(0f, corners[BottomLeft].x, LayoutTolerance, ScreenFaderName + " 의 왼변");
                Assert.AreEqual(0f, corners[BottomLeft].y, LayoutTolerance, ScreenFaderName + " 의 아랫변");
                Assert.AreEqual(Screen.width, corners[TopRight].x, LayoutTolerance, ScreenFaderName + " 의 오른변");
            }
            finally
            {
                fitter.Apply(original);
            }
        }

        [UnityTest]
        public IEnumerator Hud_HotbarCount_FitsTwoDigits()
        {
            yield return LoadGameFrozen();
            RectTransform bar = FindHudChild(HotbarName);

            var paths = new List<string> { HotbarToggleName + "/" + HotbarHeldName + "/" + CountName };
            for (int i = 0; i < PlayModeTestHelpers.BagSlotCount; i++)
            {
                paths.Add(HotbarPanelName + "/" + SlotName(i) + "/" + CountName);
            }

            for (int i = 0; i < paths.Count; i++)
            {
                TMP_Text count = FindText(bar, paths[i]);
                string shownText = count.text;

                count.text = WidestCountText;
                count.ForceMeshUpdate();
                Assert.IsFalse(count.isTextOverflowing, paths[i] + " 이 세로로 넘친다");
                Assert.LessOrEqual(
                    count.GetPreferredValues().x, count.rectTransform.rect.width + LayoutTolerance, paths[i] + " 이 가로로 넘친다");

                count.text = shownText;
            }
        }

        [UnityTest]
        public IEnumerator Hud_Hotbar_OnlyToggleFrameAndSlotsReceiveTaps()
        {
            yield return LoadGameFrozen();
            ExpandHotbar();
            RectTransform bar = FindHudChild(HotbarName);

            // 판은 칸 사이의 틈을 누른 탭이 월드로 새지 않게 막고, 칸과 Toggle 은 버튼이다.
            var tapTargets = new List<Graphic>();
            tapTargets.Add(FindGraphic(bar, HotbarToggleName));
            tapTargets.Add(FindGraphic(bar, HotbarPanelName));
            for (int i = 0; i < PlayModeTestHelpers.BagSlotCount; i++)
            {
                tapTargets.Add(FindGraphic(bar, HotbarPanelName + "/" + SlotName(i)));
            }

            // 그 밖의 것(선택 표시, 아이콘, 수량 글자, 꺾쇠, 접힌 칸의 그림)은 탭을 가리지 않는다. 꺼져 있는 것까지 본다.
            Graphic[] graphics = bar.GetComponentsInChildren<Graphic>(true);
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
                    "Toggle, 판, 칸이 아닌 것이 탭을 받는다: " + graphics[i].transform.parent.name + "/" + graphics[i].name);
            }

            Assert.AreEqual(
                ExpandedFrameTapTargetCount + PlayModeTestHelpers.BagSlotCount, receivingCount, "탭을 받는 것은 Toggle, 판, 칸 열둘뿐이다");
        }

        [UnityTest]
        public IEnumerator Hud_Notice_SitsBottomCenterClearOfHotbarAndIgnoresTaps()
        {
            yield return LoadGameFrozen();
            RectTransform notice = FindHudChild(NoticeName);
            Transform plate = FindChild(notice, PlateName);
            TMP_Text label = FindText(plate, LabelName);
            Assert.IsFalse(plate.gameObject.activeSelf, NoticeName + " 의 판은 꺼진 채로 시작한다");

            var bottomCenter = new Vector2(Half, 0f);
            Assert.AreEqual(bottomCenter, notice.anchorMin, NoticeName + " 의 anchorMin");
            Assert.AreEqual(bottomCenter, notice.anchorMax, NoticeName + " 의 anchorMax");

            // 씬에 저장된 글자가 플레이 중에 뜨는 글자와 같아야 글자가 든 채로 배치를 볼 수 있다.
            Assert.AreEqual(BagFullText, label.text, NoticeName + " 의 글자");

            // 꺼져 있는 판을 잠깐 켜서 보고 다시 끈다. 사이에 프레임을 넘기지 않는다.
            plate.gameObject.SetActive(true);
            try
            {
                ExpandHotbar();
                AssertRectsInsideCanvas(notice);

                // 접힌 칸과도, 펼친 판과도 겹치지 않는다.
                AssertNoOverlap(notice, (RectTransform)HotbarToggle(), NoticeName, HotbarToggleName);
                AssertNoOverlap(notice, (RectTransform)FindChild(Hotbar.transform, HotbarPanelName), NoticeName, HotbarPanelName);

                label.ForceMeshUpdate();
                Assert.IsFalse(label.isTextOverflowing, NoticeName + " 의 글자가 세로로 넘친다");
                Assert.LessOrEqual(
                    label.GetPreferredValues().x, label.rectTransform.rect.width + LayoutTolerance, NoticeName + " 의 글자가 가로로 넘친다");

                Graphic[] graphics = notice.GetComponentsInChildren<Graphic>(true);
                Assert.Greater(graphics.Length, 0, NoticeName + " 아래에 그려지는 것이 하나도 없다");
                for (int i = 0; i < graphics.Length; i++)
                {
                    Assert.IsFalse(graphics[i].raycastTarget, NoticeName + " 의 " + graphics[i].name + " 이 탭을 가린다");
                }
            }
            finally
            {
                plate.gameObject.SetActive(false);
            }
        }

        [UnityTest]
        public IEnumerator Hud_Children_AreOrderedBelowFaderAndPanels()
        {
            yield return LoadGameFrozen();

            // 자식 순서가 그리는 순서다. 핫바와 안내는 페이더와 두 패널보다 먼저(아래에) 그려져야 가려지고 탭도 막힌다.
            string[] drawOrder = { ClockName, HotbarName, NoticeName, ScreenFaderName, SleepConfirmName, DaySummaryName };
            int previousIndex = FindHudChild(drawOrder[0]).GetSiblingIndex();
            for (int i = 1; i < drawOrder.Length; i++)
            {
                int index = FindHudChild(drawOrder[i]).GetSiblingIndex();
                Assert.Less(previousIndex, index, drawOrder[i - 1] + " 는 " + drawOrder[i] + " 보다 먼저 그려져야 한다");
                previousIndex = index;
            }
        }

        private static string SlotName(int index)
        {
            return SlotNamePrefix + index.ToString(CultureInfo.InvariantCulture);
        }

        // 켜져 있고 탭을 받는 그림들.
        private static List<Graphic> ActiveTapTargets(Transform root)
        {
            var result = new List<Graphic>();
            Graphic[] graphics = root.GetComponentsInChildren<Graphic>(false);
            for (int i = 0; i < graphics.Length; i++)
            {
                if (graphics[i].raycastTarget && graphics[i].isActiveAndEnabled)
                {
                    result.Add(graphics[i]);
                }
            }

            return result;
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

        // 꺼져 있는 자식도 찾는다. childPath 는 "Panel/Slot0/Count" 처럼 여러 단계여도 된다.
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

        private static Graphic FindGraphic(Transform parent, string childPath)
        {
            Transform child = FindChild(parent, childPath);
            Assert.IsTrue(child.TryGetComponent(out Graphic graphic), parent.name + "/" + childPath + " 에 Graphic 이 없다");
            Assert.IsTrue(graphic.raycastTarget, parent.name + "/" + childPath + " 이 탭을 받지 않는다");
            return graphic;
        }

        // root 와 그 아래의 모든 RectTransform 의 네 모서리가 루트 캔버스 안이어야 한다. 꺼져 있는 것까지 본다.
        private static void AssertRectsInsideCanvas(RectTransform root)
        {
            Canvas.ForceUpdateCanvases();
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

        // rect 의 네 모서리가 화면 픽셀의 area 안이어야 한다.
        private static void AssertInsideRect(RectTransform rect, Rect area)
        {
            var corners = new Vector3[CornerCount];
            rect.GetWorldCorners(corners);
            var outer = new Vector3[CornerCount];
            outer[BottomLeft] = new Vector3(area.xMin, area.yMin, 0f);
            outer[TopLeft] = new Vector3(area.xMin, area.yMax, 0f);
            outer[TopRight] = new Vector3(area.xMax, area.yMax, 0f);
            outer[CornerCount - 1] = new Vector3(area.xMax, area.yMin, 0f);
            AssertCornersInside(corners, outer, rect.name, "Safe Area");
        }

        private static void AssertNoOverlap(RectTransform a, RectTransform b, string aName, string bName)
        {
            var ac = new Vector3[CornerCount];
            var bc = new Vector3[CornerCount];
            a.GetWorldCorners(ac);
            b.GetWorldCorners(bc);
            bool separate = ac[TopRight].x <= bc[BottomLeft].x + LayoutTolerance
                || bc[TopRight].x <= ac[BottomLeft].x + LayoutTolerance
                || ac[TopRight].y <= bc[BottomLeft].y + LayoutTolerance
                || bc[TopRight].y <= ac[BottomLeft].y + LayoutTolerance;
            Assert.IsTrue(separate, aName + " 가 " + bName + " 와 겹친다");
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
