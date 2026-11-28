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
    /// 핫바와 안내의 배치 실수를 화면을 보지 않고 잡는다. 전부 [정지] 다.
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

        private const string BagFullText = "Bag is full";

        // 수량 글자가 보일 수 있는 가장 넓은 값 (최대 묶음 99).
        private const string WidestCountText = "99";

        // 월드 모서리를 비교할 때 봐주는 오차 (화면 픽셀).
        private const float LayoutTolerance = 0.5f;

        // 칸의 한 변이 이보다 작으면 손가락으로 누르기 어렵다 (캔버스 단위. 빌더의 값은 120 이다).
        private const float MinSlotSize = 110f;

        // 화면 아래 가운데.
        private const float BottomCenterX = 0.5f;
        private const float BottomCenterY = 0f;

        // 열두 칸의 판의 폭 (캔버스 단위. 128 × 11 + 120 + 24) 과 봐주는 오차.
        private const float TwelveSlotBarWidth = 1552f;
        private const float BarWidthTolerance = 0.5f;

        // 판의 양옆에 남아야 하는 캔버스의 폭 (캔버스 단위).
        private const float MinSideMargin = 16f;

        // 탭을 받는 것은 판 하나와 칸들뿐이다.
        private const int BarGraphicCount = 1;

        // GetWorldCorners 가 채우는 순서: 왼쪽 아래, 왼쪽 위, 오른쪽 위, 오른쪽 아래.
        private const int CornerCount = 4;
        private const int BottomLeft = 0;
        private const int TopLeft = 1;
        private const int TopRight = 2;

        [UnityTest]
        public IEnumerator Hud_Hotbar_IsAnchoredBottomCenterInsideCanvas()
        {
            yield return LoadGameFrozen();
            RectTransform bar = FindHudChild(HotbarName);

            var bottomCenter = new Vector2(BottomCenterX, BottomCenterY);
            Assert.AreEqual(bottomCenter, bar.anchorMin, HotbarName + " 의 anchorMin");
            Assert.AreEqual(bottomCenter, bar.anchorMax, HotbarName + " 의 anchorMax");
            Assert.AreEqual(bottomCenter, bar.pivot, HotbarName + " 의 pivot");

            Canvas.ForceUpdateCanvases();
            AssertRectsInsideCanvas(bar);
        }

        [UnityTest]
        public IEnumerator Hud_HotbarSlots_AreEightInsideBarWithoutOverlap()
        {
            yield return LoadGameFrozen();
            RectTransform bar = FindHudChild(HotbarName);
            Canvas.ForceUpdateCanvases();

            Assert.AreEqual(PlayModeTestHelpers.BagSlotCount, bar.childCount, HotbarName + " 의 자식은 칸 열둘이어야 한다");
            var barCorners = new Vector3[CornerCount];
            var corners = new Vector3[CornerCount];
            bar.GetWorldCorners(barCorners);
            float previousRight = 0f;
            for (int i = 0; i < bar.childCount; i++)
            {
                Transform child = bar.GetChild(i);
                Assert.AreEqual(SlotName(i), child.name, HotbarName + " 의 " + i.ToString(CultureInfo.InvariantCulture) + " 번째 자식");
                Assert.IsTrue(child.TryGetComponent(out Button _), child.name + " 에 Button 이 없다");

                // 포함과 겹침은 월드 모서리(화면 픽셀)로 본다.
                var slot = (RectTransform)child;
                slot.GetWorldCorners(corners);
                AssertCornersInside(corners, barCorners, child.name, HotbarName);
                if (i > 0)
                {
                    Assert.LessOrEqual(
                        previousRight, corners[BottomLeft].x + LayoutTolerance, SlotName(i - 1) + " 과 " + child.name + " 이 겹친다");
                }

                previousRight = corners[TopRight].x;

                // 크기는 로컬 rect(캔버스 단위)로 잰다.
                Assert.GreaterOrEqual(slot.rect.width, MinSlotSize, child.name + " 의 폭이 너무 좁다");
                Assert.GreaterOrEqual(slot.rect.height, MinSlotSize, child.name + " 의 높이가 너무 낮다");
            }
        }

        [UnityTest]
        public IEnumerator Hotbar_TwelveSlots_FitInsideCanvasWithSideMargin()
        {
            // 배치 모드의 화면(4:3)이 가장 좁은 가로 화면이다.
            yield return LoadGameFrozen();
            RectTransform canvas = FindHudCanvas();
            RectTransform bar = FindHudChild(HotbarName);
            Canvas.ForceUpdateCanvases();

            Assert.AreEqual(TwelveSlotBarWidth, bar.rect.width, BarWidthTolerance, HotbarName + " 의 판의 폭");

            // 여백은 월드 모서리(화면 픽셀)의 차이를 캔버스의 배율로 나눠 캔버스 단위로 잰다.
            var canvasCorners = new Vector3[CornerCount];
            var barCorners = new Vector3[CornerCount];
            canvas.GetWorldCorners(canvasCorners);
            bar.GetWorldCorners(barCorners);
            float scale = canvas.lossyScale.x;
            Assert.Greater(scale, 0f, "전제: 캔버스의 배율이 0 보다 크다");
            Assert.GreaterOrEqual(
                (barCorners[BottomLeft].x - canvasCorners[BottomLeft].x) / scale, MinSideMargin, HotbarName + " 의 왼쪽 여백이 모자라다");
            Assert.GreaterOrEqual(
                (canvasCorners[TopRight].x - barCorners[TopRight].x) / scale, MinSideMargin, HotbarName + " 의 오른쪽 여백이 모자라다");

            var corners = new Vector3[CornerCount];
            float previousRight = barCorners[BottomLeft].x;
            for (int i = 0; i < PlayModeTestHelpers.BagSlotCount; i++)
            {
                var slot = (RectTransform)FindChild(bar, SlotName(i));
                slot.GetWorldCorners(corners);
                AssertCornersInside(corners, barCorners, slot.name, HotbarName);
                Assert.LessOrEqual(previousRight, corners[BottomLeft].x + LayoutTolerance, slot.name + " 이 앞의 칸과 겹친다");
                previousRight = corners[TopRight].x;
            }
        }

        [UnityTest]
        public IEnumerator Hud_HotbarCount_FitsTwoDigits()
        {
            yield return LoadGameFrozen();
            RectTransform bar = FindHudChild(HotbarName);

            for (int i = 0; i < PlayModeTestHelpers.BagSlotCount; i++)
            {
                string path = SlotName(i) + "/" + CountName;
                TMP_Text count = FindText(bar, path);
                string shownText = count.text;

                count.text = WidestCountText;
                count.ForceMeshUpdate();
                Assert.IsFalse(count.isTextOverflowing, path + " 이 세로로 넘친다");
                Assert.LessOrEqual(
                    count.GetPreferredValues().x, count.rectTransform.rect.width + LayoutTolerance, path + " 이 가로로 넘친다");

                count.text = shownText;
            }
        }

        [UnityTest]
        public IEnumerator Hud_Hotbar_OnlyBarAndSlotsReceiveTaps()
        {
            yield return LoadGameFrozen();
            RectTransform bar = FindHudChild(HotbarName);

            // 판은 칸 사이의 틈을 누른 탭이 월드로 새지 않게 막고, 칸은 버튼이다.
            var tapTargets = new List<Graphic>();
            Assert.IsTrue(bar.TryGetComponent(out Graphic barGraphic), HotbarName + " 에 Graphic 이 없다");
            Assert.IsTrue(barGraphic.raycastTarget, HotbarName + " 의 판이 탭을 받지 않는다");
            tapTargets.Add(barGraphic);
            for (int i = 0; i < PlayModeTestHelpers.BagSlotCount; i++)
            {
                Transform slot = FindChild(bar, SlotName(i));
                Assert.IsTrue(slot.TryGetComponent(out Graphic slotGraphic), slot.name + " 에 Graphic 이 없다");
                Assert.IsTrue(slotGraphic.raycastTarget, slot.name + " 이 탭을 받지 않는다");
                tapTargets.Add(slotGraphic);
            }

            // 그 밖의 것(선택 표시, 아이콘, 수량 글자)은 탭을 가리지 않는다. 꺼져 있는 것까지 본다.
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
                    "판과 칸이 아닌 것이 탭을 받는다: " + graphics[i].transform.parent.name + "/" + graphics[i].name);
            }

            Assert.AreEqual(BarGraphicCount + PlayModeTestHelpers.BagSlotCount, receivingCount, "탭을 받는 것은 판 하나와 칸 열둘뿐이다");
        }

        [UnityTest]
        public IEnumerator Hud_Notice_SitsAboveHotbarAndIgnoresTaps()
        {
            yield return LoadGameFrozen();
            RectTransform bar = FindHudChild(HotbarName);
            RectTransform notice = FindHudChild(NoticeName);
            Transform plate = FindChild(notice, PlateName);
            TMP_Text label = FindText(plate, LabelName);
            Assert.IsFalse(plate.gameObject.activeSelf, NoticeName + " 의 판은 꺼진 채로 시작한다");

            // 씬에 저장된 글자가 플레이 중에 뜨는 글자와 같아야 글자가 든 채로 배치를 볼 수 있다.
            Assert.AreEqual(BagFullText, label.text, NoticeName + " 의 글자");

            // 꺼져 있는 판을 잠깐 켜서 보고 다시 끈다. 사이에 프레임을 넘기지 않는다.
            plate.gameObject.SetActive(true);
            try
            {
                Canvas.ForceUpdateCanvases();
                var barCorners = new Vector3[CornerCount];
                var noticeCorners = new Vector3[CornerCount];
                bar.GetWorldCorners(barCorners);
                notice.GetWorldCorners(noticeCorners);
                Assert.GreaterOrEqual(
                    noticeCorners[BottomLeft].y, barCorners[TopLeft].y - LayoutTolerance, NoticeName + " 가 " + HotbarName + " 와 겹친다");
                AssertRectsInsideCanvas(notice);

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

        // 꺼져 있는 자식도 찾는다. childPath 는 "Slot0/Count" 처럼 여러 단계여도 된다.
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
