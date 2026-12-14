using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using NUnit.Framework;
using TMPro;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 대사 창의 배치 실수를 화면을 보지 않고 잡는다. 전부 [정지] 다.
    /// UI_Hud 는 Screen Space Overlay 라 월드 좌표가 곧 화면 픽셀이다. 포함과 위아래는 월드 모서리로 비교한다
    /// (EconomyLayoutTests 와 같은 방식이다).
    /// </summary>
    public sealed class ResidentLayoutTests : SceneTestBase
    {
        // UI_Hud 의 자식 가운데 바탕 클래스에 이름이 없는 것.
        private const string ClockName = "Clock";
        private const string ScreenFaderName = "ScreenFader";

        // 대사 창의 판 아래의 이름.
        private const string TitleName = "Title";
        private const string BodyName = "Body";

        // 대사 한 줄의 상한(48자)을 가장 넓은 글자로 채운 본문과, 가장 긴 주민의 이름.
        private const int MaxLineLength = 48;
        private const char WidestLetter = 'W';
        private const string TopFriendshipLine = "\nFriendship 5 / 5";
        private const string WidestTitle = "Kkami";

        // 월드 모서리를 비교할 때 봐주는 오차 (화면 픽셀).
        private const float LayoutTolerance = 0.5f;

        // GetWorldCorners 가 채우는 순서: 왼쪽 아래, 왼쪽 위, 오른쪽 위, 오른쪽 아래.
        private const int CornerCount = 4;

        // Mochi 의 아침 칸 (8, 16) 과 그 오른쪽 옆 칸 (대화할 때 서는 칸, ResidentCaptureTests 와 같다).
        private readonly Vector2Int _mochiMorning = new Vector2Int(8, 16);
        private readonly Vector2Int _rightOfMochi = new Vector2Int(9, 16);
        private const int BottomLeft = 0;
        private const int TopLeft = 1;
        private const int TopRight = 2;

        [UnityTest]
        public IEnumerator Hud_Children_KeepDialogueBetweenNoticeAndFader()
        {
            yield return LoadGameFrozen();

            // 자식 순서가 그리는 순서다. 대사 창은 안내 위에 그려져 핫바와 월드 탭을 가로채고, 화면을 가리는 막의 아래다.
            string[] drawOrder =
            {
                ClockName, CoinsName, HotbarName, ShopName, NoticeName, DialogueName, ScreenFaderName, SleepConfirmName,
                DaySummaryName,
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
        public IEnumerator Dialogue_Window_SitsBetweenNoticeAndClock()
        {
            yield return LoadGameFrozen();
            RectTransform clock = FindHudChild(ClockName);
            RectTransform notice = FindHudChild(NoticeName);
            RectTransform window = FindWindow();

            RequestTalk(MochiId);
            yield return null;
            Canvas.ForceUpdateCanvases();

            var canvasCorners = new Vector3[CornerCount];
            var windowCorners = new Vector3[CornerCount];
            var noticeCorners = new Vector3[CornerCount];
            var clockCorners = new Vector3[CornerCount];
            var childCorners = new Vector3[CornerCount];
            FindHudCanvas().GetWorldCorners(canvasCorners);
            window.GetWorldCorners(windowCorners);
            notice.GetWorldCorners(noticeCorners);
            clock.GetWorldCorners(clockCorners);
            AssertCornersInside(windowCorners, canvasCorners, DialogueWindowName, HudCanvasName);

            // 창은 안내의 위, 시계의 아래에 놓인다. 안내와 시계가 창에 가려지지 않는다.
            Assert.GreaterOrEqual(
                windowCorners[BottomLeft].y, noticeCorners[TopLeft].y - LayoutTolerance, DialogueWindowName + " 가 " + NoticeName + " 와 겹친다");
            Assert.LessOrEqual(
                windowCorners[TopLeft].y, clockCorners[BottomLeft].y + LayoutTolerance, DialogueWindowName + " 가 " + ClockName + " 과 겹친다");

            FindText(window, TitleName).rectTransform.GetWorldCorners(childCorners);
            AssertCornersInside(childCorners, windowCorners, TitleName, DialogueWindowName);
            FindText(window, BodyName).rectTransform.GetWorldCorners(childCorners);
            AssertCornersInside(childCorners, windowCorners, BodyName, DialogueWindowName);

            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator Dialogue_BesideMochi_BothCatsShowAboveWindow()
        {
            // M10c S5: 창이 화면 가운데를 덮어 옆에 선 두 고양이가 귀만 보였다. 창은 화면 아래로 내려 두 고양이 그림 전체가 창 위에 보인다.
            yield return LoadGameFrozen();
            Assert.AreEqual(_mochiMorning, ResidentCell(MochiId), "전제: Mochi 가 아침 칸에 서 있다");
            StandAt(_rightOfMochi);
            RequestTalk(MochiId);
            yield return null;
            Assert.IsTrue(DialoguePanel.IsOpen, "대사 창이 뜨지 않았다");
            Canvas.ForceUpdateCanvases();

            var windowCorners = new Vector3[CornerCount];
            FindWindow().GetWorldCorners(windowCorners);
            Rect window = Rect.MinMaxRect(
                windowCorners[BottomLeft].x, windowCorners[BottomLeft].y, windowCorners[TopRight].x, windowCorners[TopRight].y);

            AssertSpriteAboveWindow(Player.gameObject, window, "플레이어 고양이");
            AssertSpriteAboveWindow(ResidentOf(MochiId).gameObject, window, MochiId);

            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator Dialogue_Window_ClearOfCollapsedHotbar()
        {
            yield return LoadGameFrozen();
            RequestTalk(MochiId);
            yield return null;
            Canvas.ForceUpdateCanvases();

            var windowCorners = new Vector3[CornerCount];
            var toggleCorners = new Vector3[CornerCount];
            FindWindow().GetWorldCorners(windowCorners);
            ((RectTransform)HotbarToggle()).GetWorldCorners(toggleCorners);

            // 창은 조작 뭉치의 줄(접힌 칸) 위에 뜬다 (M10d S6a). 전에는 같은 높이에서 창의 오른변이 접힌 칸의 왼변보다 왼쪽이었으나,
            // 뭉치가 동작 · 든 것 · 지도로 넓어져 4:3 에서 그 자리가 없다. 대사 중에도 든 것 칸(주기의 그림)은 보여야 한다.
            Assert.GreaterOrEqual(
                windowCorners[BottomLeft].y, toggleCorners[TopLeft].y - LayoutTolerance, DialogueWindowName + " 가 접힌 핫바와 겹친다");

            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator Dialogue_WidestAllowedLine_FitsInBody()
        {
            yield return LoadGameFrozen();
            RectTransform window = FindWindow();
            TMP_Text title = FindText(window, TitleName);
            TMP_Text body = FindText(window, BodyName);

            RequestTalk(MochiId);
            yield return null;
            string shownTitle = title.text;
            string shownBody = body.text;
            try
            {
                Canvas.ForceUpdateCanvases();

                // 가장 넓은 글자로 채운 한 줄은 접히지만, 접힌 줄과 호감도 줄이 사각형을 넘치지 않는다.
                body.text = new string(WidestLetter, MaxLineLength) + TopFriendshipLine;
                body.ForceMeshUpdate();
                Assert.IsFalse(body.isTextOverflowing, DialogueWindowName + "/" + BodyName + " 이 넘친다: " + body.text);

                title.text = WidestTitle;
                title.ForceMeshUpdate();
                Assert.IsFalse(title.isTextOverflowing, DialogueWindowName + "/" + TitleName + " 이 넘친다: " + title.text);

                // 한 줄 글자는 가로로 넘쳐도 isTextOverflowing 이 참이 되지 않는다.
                Assert.LessOrEqual(
                    title.GetPreferredValues().x,
                    title.rectTransform.rect.width + LayoutTolerance,
                    DialogueWindowName + "/" + TitleName + " 이 가로로 넘친다: " + title.text);
            }
            finally
            {
                title.text = shownTitle;
                body.text = shownBody;
            }

            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator Dialogue_Panel_CoversScreenOnlyWhileOpen()
        {
            yield return LoadGameFrozen();
            Assert.IsFalse(DialoguePanel.gameObject.activeSelf, "대사 창이 켜진 채로 시작한다");

            RequestTalk(MochiId);
            yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.IsTrue(DialoguePanel.gameObject.activeSelf, "대사 창이 떴는데 꺼져 있다");

            // 화면 전체의 버튼이 탭을 받는다. 그래서 아무 데나 누르면 닫히고 그 아래의 핫바와 월드로 새지 않는다.
            Transform button = DialoguePanel.transform.Find(PrimaryButtonName);
            Assert.IsTrue(button != null, DialogueName + " 아래에 없다: " + PrimaryButtonName);
            Assert.IsTrue(button.TryGetComponent(out Graphic buttonGraphic), PrimaryButtonName + " 에 Graphic 이 없다");
            Assert.IsTrue(buttonGraphic.raycastTarget, PrimaryButtonName + " 이 탭을 받지 않는다");
            var canvasCorners = new Vector3[CornerCount];
            var buttonCorners = new Vector3[CornerCount];
            FindHudCanvas().GetWorldCorners(canvasCorners);
            ((RectTransform)button).GetWorldCorners(buttonCorners);
            for (int i = 0; i < CornerCount; i++)
            {
                Assert.AreEqual(canvasCorners[i].x, buttonCorners[i].x, LayoutTolerance, PrimaryButtonName + " 이 화면 전체가 아니다 (x)");
                Assert.AreEqual(canvasCorners[i].y, buttonCorners[i].y, LayoutTolerance, PrimaryButtonName + " 이 화면 전체가 아니다 (y)");
            }

            // 창의 판은 탭을 받지 않는다. 판을 눌러도 그 뒤의 버튼이 받는다.
            Assert.IsTrue(FindWindow().TryGetComponent(out Image windowImage), DialogueWindowName + " 에 Image 가 없다");
            Assert.IsFalse(windowImage.raycastTarget, DialogueWindowName + " 이 탭을 가로챈다");

            yield return CloseDialogue();

            Assert.IsFalse(DialoguePanel.gameObject.activeSelf, "대사 창을 닫았는데 켜져 있다");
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
            Transform child = FindHudCanvas().Find(childName);
            Assert.IsTrue(child != null, HudCanvasName + " 아래에 없다: " + childName);
            return (RectTransform)child;
        }

        // 고양이의 그림(켜진 렌더러 전부를 합친 상자)이 화면에서 창의 윗변보다 위에 있다. 메인 카메라로 화면 픽셀로 옮겨 본다.
        private static void AssertSpriteAboveWindow(GameObject cat, Rect window, string catName)
        {
            Renderer[] renderers = cat.GetComponentsInChildren<Renderer>(false);
            Assert.Greater(renderers.Length, 0, catName + " 에 그림이 없다");
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            Camera camera = Camera.main;
            Assert.IsNotNull(camera, "메인 카메라가 없다");
            Vector3 low = camera.WorldToScreenPoint(bounds.min);
            Vector3 high = camera.WorldToScreenPoint(bounds.max);
            Assert.Greater(high.y, low.y, "전제: " + catName + " 의 그림이 화면에서 위아래로 놓인다");
            Assert.GreaterOrEqual(low.y, window.yMax - LayoutTolerance, catName + " 의 그림이 대사 창에 가린다");
            Assert.Less(high.y, Screen.height, catName + " 의 그림이 화면 위로 나간다");
        }

        // 대사 창의 판 (UI_Dialogue/Window). 창이 닫혀 있어도 찾는다.
        private RectTransform FindWindow()
        {
            Transform window = DialoguePanel.transform.Find(DialogueWindowName);
            Assert.IsTrue(window != null, DialogueName + " 아래에 없다: " + DialogueWindowName);
            return (RectTransform)window;
        }

        private static TMP_Text FindText(Transform parent, string childName)
        {
            Transform child = parent.Find(childName);
            Assert.IsTrue(child != null, parent.name + " 아래에 없다: " + childName);
            Assert.IsTrue(child.TryGetComponent(out TMP_Text text), parent.name + "/" + childName + " 에 글자가 없다");
            return text;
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
