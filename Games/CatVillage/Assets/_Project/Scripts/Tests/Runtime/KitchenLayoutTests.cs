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
    /// 요리 창의 배치 실수를 화면을 보지 않고 잡는다. 전부 [정지] 다.
    /// UI_Hud 는 Screen Space Overlay 라 월드 좌표가 곧 화면 픽셀이다. 그래서 포함, 겹침, 위아래는 월드 모서리로 비교하고,
    /// 크기는 캔버스 단위인 로컬 rect 로 잰다 (QuestLayoutTests 와 같은 방식이다).
    /// 꺼져 있는 글자는 줄 수가 0 으로 나오므로, 창을 켠 뒤에 넘침과 폭으로 본다.
    /// </summary>
    public sealed class KitchenLayoutTests : SceneTestBase
    {
        // UI_Hud 의 자식 가운데 바탕 클래스에 이름이 없는 것.
        private const string ClockName = "Clock";

        // 요리 창과 안내 아래의 이름.
        private const string ContentName = "Content";
        private const string WindowName = "Window";
        private const string BlockerName = "Blocker";
        private const string TitleName = "Title";
        private const string RowNamePrefix = "Row";
        private const string DishName = "Dish";
        private const string IngredientNamePrefix = "Ingredient";
        private const string CountName = "Count";
        private const string LabelName = "Label";
        private const string PlateName = "Plate";

        // 요리 창의 줄 수와 한 줄의 재료 칸 수. 빌더가 만드는 수와 같다.
        private const int RowCount = 8;
        private const int IngredientSlotCount = 3;

        // 요리 창 아래에서 탭을 받는 것의 수: 가림막 하나, Close 버튼 하나, 줄마다의 Cook 버튼과 Eat 버튼.
        private const int KitchenTapTargetCount = 2 + 2 * RowCount;

        // 재료 칸과 버튼, 제목에 보일 수 있는 가장 넓은 글자. 먹기의 안내 둘은 바탕 클래스의 EatenText, AlreadyFedText 다.
        private const string WidestCountText = "99/3";
        private const string CookText = "Cook";
        private const string EatText = "Eat";
        private const string CloseText = "Close";
        private const string TitleText = "Kitchen";

        // 가장 길쭉한 화면(19.5:9)의 캔버스 높이와 가장 좁은 화면(4:3)의 캔버스 폭, 시계의 위 여백과 높이 (캔버스 단위).
        // 창의 윗변이 그 화면의 시계 아래에 놓이고 창의 폭이 그 화면에 들어가는지를 로컬 값으로 고정한다.
        private const float TallestScreenCanvasHeight = 978.9f;
        private const float NarrowestScreenCanvasWidth = 1662.77f;
        private const float ClockTopMargin = 24f;
        private const float ClockHeight = 84f;
        private const float CanvasCenter = 0.5f;

        // 버튼이 이보다 작으면 손가락으로 누르기 어렵다 (캔버스 단위. 빌더의 값은 Cook 152 x 110, Eat 124 x 110, Close 240 x 96 이다).
        // Cook 과 Eat 이 한 칸에 나란히 놓이고 창의 폭이 가장 좁은 화면에 묶여 있어 폭의 아래쪽은 이만큼이다.
        private const float MinCookButtonWidth = 150f;
        private const float MinEatButtonWidth = 120f;
        private const float MinCookButtonHeight = 100f;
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
        public IEnumerator Hud_Children_KeepKitchenBetweenBoardAndNotice()
        {
            yield return LoadGameFrozen();
            Assert.IsTrue(FindHudChild(KitchenName) == Kitchen.transform, "UI_Hud/" + KitchenName + " 이 요리 창이 아니다");

            // 자식 순서가 그리는 순서다. 요리 창은 핫바 위에 그려져 탭을 가로채고, 조리의 안내는 창 위에 그려진다.
            string[] drawOrder = { ShopName, QuestBoardName, KitchenName, NoticeName, DialogueName };
            int previousIndex = FindHudChild(drawOrder[0]).GetSiblingIndex();
            for (int i = 1; i < drawOrder.Length; i++)
            {
                int index = FindHudChild(drawOrder[i]).GetSiblingIndex();
                Assert.Less(previousIndex, index, drawOrder[i - 1] + " 는 " + drawOrder[i] + " 보다 먼저 그려져야 한다");
                previousIndex = index;
            }
        }

        [UnityTest]
        public IEnumerator Kitchen_Window_SitsBetweenNoticeAndClockInsideCanvas()
        {
            yield return LoadGameFrozen();
            RectTransform clock = FindHudChild(ClockName);
            RectTransform notice = FindHudChild(NoticeName);
            Transform content = FindChild(Kitchen.transform, ContentName);
            var window = (RectTransform)FindChild(content, WindowName);
            Assert.IsFalse(content.gameObject.activeSelf, "전제: 요리 창의 내용은 꺼진 채로 시작한다");

            // 꺼져 있는 창을 잠깐 켜서 보고 다시 끈다. 사이에 프레임을 넘기지 않는다.
            content.gameObject.SetActive(true);
            try
            {
                Canvas.ForceUpdateCanvases();
                AssertRectsInsideCanvas(window);

                // 창은 안내의 위, 시계의 아래에 놓인다. 조리의 안내와 시계가 창에 가려지지 않는다.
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

            // 이 실행의 화면비가 아닌 화면도 로컬 값으로 고정한다: 가장 길쭉한 화면에서 창의 윗변이 시계의 아랫변 아래고,
            // 가장 좁은 화면에서 창의 폭이 캔버스 안이다. 창은 가운데에 앵커와 피벗이 있다 (홈 막대가 있는 화면은 CenterWindowLayoutTests 가 본다).
            Assert.AreEqual(CanvasCenter, window.anchorMin.y, "전제: 창의 앵커는 가운데다");
            Assert.AreEqual(CanvasCenter, window.pivot.y, "전제: 창의 피벗은 가운데다");
            Assert.LessOrEqual(
                TallestScreenCanvasHeight * CanvasCenter + window.anchoredPosition.y + window.rect.height * CanvasCenter,
                TallestScreenCanvasHeight - ClockTopMargin - ClockHeight,
                WindowName + " 의 윗변이 길쭉한 화면의 시계와 겹친다");
            Assert.LessOrEqual(window.rect.width, NarrowestScreenCanvasWidth, WindowName + " 의 폭이 좁은 화면을 넘는다");
        }

        [UnityTest]
        public IEnumerator Kitchen_CellsAndButtons_DoNotOverlap()
        {
            yield return LoadGameFrozen();
            Transform content = FindChild(Kitchen.transform, ContentName);
            var window = (RectTransform)FindChild(content, WindowName);
            var names = new List<string>();
            for (int i = 0; i < RowCount; i++)
            {
                names.Add(RowName(i));
            }

            names.Add(CloseButtonName);
            names.Add(TitleName);

            var partNames = new List<string> { DishName };
            for (int k = 0; k < IngredientSlotCount; k++)
            {
                partNames.Add(IngredientName(k));
            }

            partNames.Add(CookButtonName);
            partNames.Add(EatButtonName);

            // 꺼져 있는 창을 잠깐 켜서 보고 다시 끈다. 사이에 프레임을 넘기지 않는다.
            content.gameObject.SetActive(true);
            try
            {
                Canvas.ForceUpdateCanvases();

                // 여덟 칸과 머리줄의 제목, Close 가 창 안에 있고 서로 겹치지 않는다.
                var windowCorners = new Vector3[CornerCount];
                window.GetWorldCorners(windowCorners);
                Vector3[][] corners = CollectCorners(window, names, windowCorners, WindowName);
                AssertNoOverlap(corners, names, string.Empty);

                // 칸마다 요리 아이콘, 재료 칸 셋, Cook, Eat 이 그 칸 안에 있고 서로 겹치지 않는다.
                for (int i = 0; i < RowCount; i++)
                {
                    Transform row = FindChild(window, RowName(i));
                    Vector3[][] partCorners = CollectCorners(row, partNames, corners[i], RowName(i));
                    AssertNoOverlap(partCorners, partNames, RowName(i) + " 의 ");
                }
            }
            finally
            {
                content.gameObject.SetActive(false);
            }
        }

        [UnityTest]
        public IEnumerator Kitchen_WidestTexts_Fit()
        {
            yield return LoadGameFrozen();
            Transform content = FindChild(Kitchen.transform, ContentName);
            Transform window = FindChild(content, WindowName);
            Transform plate = FindChild(FindHudChild(NoticeName), PlateName);
            TMP_Text noticeLabel = FindText(plate, LabelName);
            Assert.IsFalse(plate.gameObject.activeSelf, "전제: 안내의 판은 꺼진 채로 시작한다");

            var texts = new List<TMP_Text>();
            var widest = new List<string>();
            var paths = new List<string>();
            for (int i = 0; i < RowCount; i++)
            {
                for (int k = 0; k < IngredientSlotCount; k++)
                {
                    string countPath = RowName(i) + "/" + IngredientName(k) + "/" + CountName;
                    texts.Add(FindText(window, countPath));
                    widest.Add(WidestCountText);
                    paths.Add(countPath);
                }

                string cookPath = RowName(i) + "/" + CookButtonName + "/" + LabelName;
                TMP_Text cookLabel = FindText(window, cookPath);
                Assert.AreEqual(CookText, cookLabel.text, cookPath + " 의 글자");
                texts.Add(cookLabel);
                widest.Add(CookText);
                paths.Add(cookPath);

                string eatPath = RowName(i) + "/" + EatButtonName + "/" + LabelName;
                TMP_Text eatLabel = FindText(window, eatPath);
                Assert.AreEqual(EatText, eatLabel.text, eatPath + " 의 글자");
                texts.Add(eatLabel);
                widest.Add(EatText);
                paths.Add(eatPath);
            }

            // 씬에 저장된 글자가 화면에 나오는 글자다.
            TMP_Text title = FindText(window, TitleName);
            Assert.AreEqual(TitleText, title.text, TitleName + " 의 글자");
            texts.Add(title);
            widest.Add(TitleText);
            paths.Add(TitleName);
            TMP_Text closeLabel = FindText(window, CloseButtonName + "/" + LabelName);
            Assert.AreEqual(CloseText, closeLabel.text, CloseButtonName + " 의 글자");
            texts.Add(closeLabel);
            widest.Add(CloseText);
            paths.Add(CloseButtonName + "/" + LabelName);

            var shown = new string[texts.Count];
            for (int i = 0; i < texts.Count; i++)
            {
                shown[i] = texts[i].text;
            }

            string shownNotice = noticeLabel.text;

            // 꺼져 있는 창과 안내의 판을 잠깐 켜서 보고 다시 끈다. 사이에 프레임을 넘기지 않는다.
            content.gameObject.SetActive(true);
            plate.gameObject.SetActive(true);
            try
            {
                Canvas.ForceUpdateCanvases();
                for (int i = 0; i < texts.Count; i++)
                {
                    AssertTextFits(texts[i], widest[i], KitchenName + "/" + paths[i]);
                }

                // 요리의 안내 넷이 안내의 판에 들어간다 (먹기의 셋은 글자만 넣어 본다).
                AssertTextFits(noticeLabel, EatConfirmText, NoticeName + "/" + LabelName);
                AssertTextFits(noticeLabel, AlreadyFedText, NoticeName + "/" + LabelName);
                AssertTextFits(noticeLabel, EatenText, NoticeName + "/" + LabelName);
                AssertTextFits(noticeLabel, CookedText, NoticeName + "/" + LabelName);
            }
            finally
            {
                for (int i = 0; i < texts.Count; i++)
                {
                    texts[i].text = shown[i];
                }

                noticeLabel.text = shownNotice;
                plate.gameObject.SetActive(false);
                content.gameObject.SetActive(false);
            }
        }

        [UnityTest]
        public IEnumerator Kitchen_ContentSavedInactive_OnlyBlockerAndButtonsReceiveTaps()
        {
            yield return LoadGameFrozen();
            Transform content = FindChild(Kitchen.transform, ContentName);
            var blocker = (RectTransform)FindChild(content, BlockerName);
            Transform window = FindChild(content, WindowName);

            // 루트는 늘 켜져 있고, 창의 내용만 꺼진 채로 저장돼 있다.
            Assert.IsTrue(Kitchen.gameObject.activeSelf, KitchenName + " 은 켜져 있어야 한다");
            Assert.IsFalse(content.gameObject.activeSelf, ContentName + " 는 꺼진 채로 시작한다");

            // 가림막은 핫바와 월드 탭을 막고, Close 와 줄마다의 Cook, Eat 은 버튼이다.
            var tapTargets = new List<Graphic>();
            tapTargets.Add(RequireTapTarget(blocker));
            tapTargets.Add(RequireTapTarget(FindChild(window, CloseButtonName)));
            for (int i = 0; i < RowCount; i++)
            {
                tapTargets.Add(RequireTapTarget(FindChild(KitchenRow(i).transform, CookButtonName)));
                tapTargets.Add(RequireTapTarget(FindChild(KitchenRow(i).transform, EatButtonName)));
            }

            // 그 밖의 것(창의 판, 줄의 판, 요리와 재료의 그림, 글자)은 탭을 가리지 않는다. 꺼져 있는 것까지 본다.
            Graphic[] graphics = Kitchen.GetComponentsInChildren<Graphic>(true);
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

            Assert.AreEqual(KitchenTapTargetCount, receivingCount, "탭을 받는 것은 가림막 하나, Close 하나, 줄마다의 Cook 과 Eat 뿐이다");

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
        public IEnumerator Kitchen_Buttons_AreLargeEnoughToTap()
        {
            yield return LoadGameFrozen();
            Transform window = FindChild(FindChild(Kitchen.transform, ContentName), WindowName);

            // 크기는 로컬 rect(캔버스 단위)로 잰다. 꺼져 있어도 같다.
            for (int i = 0; i < RowCount; i++)
            {
                var cook = (RectTransform)FindChild(KitchenRow(i).transform, CookButtonName);
                string label = RowName(i) + "/" + CookButtonName;
                Assert.IsTrue(cook.TryGetComponent(out Button _), label + " 에 Button 이 없다");
                Assert.GreaterOrEqual(cook.rect.width, MinCookButtonWidth, label + " 의 폭이 너무 좁다");
                Assert.GreaterOrEqual(cook.rect.height, MinCookButtonHeight, label + " 의 높이가 너무 낮다");

                var eat = (RectTransform)FindChild(KitchenRow(i).transform, EatButtonName);
                string eatLabel = RowName(i) + "/" + EatButtonName;
                Assert.IsTrue(eat.TryGetComponent(out Button _), eatLabel + " 에 Button 이 없다");
                Assert.GreaterOrEqual(eat.rect.width, MinEatButtonWidth, eatLabel + " 의 폭이 너무 좁다");
                Assert.GreaterOrEqual(eat.rect.height, MinCookButtonHeight, eatLabel + " 의 높이가 너무 낮다");
            }

            var close = (RectTransform)FindChild(window, CloseButtonName);
            Assert.IsTrue(close.TryGetComponent(out Button _), CloseButtonName + " 에 Button 이 없다");
            Assert.GreaterOrEqual(close.rect.width, MinCloseButtonWidth, CloseButtonName + " 의 폭이 너무 좁다");
            Assert.GreaterOrEqual(close.rect.height, MinCloseButtonHeight, CloseButtonName + " 의 높이가 너무 낮다");
        }

        private static string RowName(int row)
        {
            return RowNamePrefix + row.ToString(CultureInfo.InvariantCulture);
        }

        private static string IngredientName(int slot)
        {
            return IngredientNamePrefix + slot.ToString(CultureInfo.InvariantCulture);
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
