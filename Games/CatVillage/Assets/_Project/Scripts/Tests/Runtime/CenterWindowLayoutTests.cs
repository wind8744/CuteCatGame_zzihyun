using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatVillage.UI;
using CatGames.UI;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 가운데 창(가게, 게시판, 요리, 일꾼, 가구, 도감, 축제, 설정, 지도)의 자리 (M10c S7). 전부 [정지] 다.
    /// 창은 아래 안내의 윗변과 위 시계 판의 아랫변 사이 한가운데에 서서, 창 위·아래의 빈 띠가 같고 접힌 핫바와 겹치지 않는다.
    /// UI_Hud 는 Screen Space Overlay 라 월드 좌표가 곧 화면 픽셀이다.
    /// </summary>
    public sealed class CenterWindowLayoutTests : SceneTestBase
    {
        private const string ClockName = "Clock";
        private const string ContentName = "Content";
        private const string WindowPath = "Content/Window";
        private const string AlmanacName = "UI_Almanac";
        private const string SettingsName = "UI_Settings";
        private const string MapName = "UI_Map";

        private static readonly string[] s_windowOwners =
        {
            ShopName, QuestBoardName, KitchenName, WorkName, FurnitureName, AlmanacName, FestivalName, SettingsName, MapName,
        };

        // 위·아래 빈 띠의 차를 봐주는 오차 (화면 픽셀, 캔버스 단위). 둘 다 반 픽셀 반올림만 남는다.
        private const float LayoutTolerance = 0.5f;

        // 가장 낮은 캔버스: 19.5:9 폰의 화면(2532 × 1170 px)과 그 홈 막대(390 pt 중 21 pt). MapLayoutTests 와 같은 값이다.
        private const float WidePhoneWidth = 2532f;
        private const float WidePhoneHeight = 1170f;
        private const float HomeBarRatio = 21f / 390f;

        private const int CornerCount = 4;
        private const int BottomLeft = 0;
        private const int TopRight = 2;

        [UnityTest]
        public IEnumerator CenterWindows_WithAndWithoutHomeBar_SitMidwayBetweenNoticeAndClock()
        {
            yield return LoadGameFrozen();
            RectTransform canvas = HudCanvas();
            SafeAreaFitter fitter = canvas.GetComponent<SafeAreaFitter>();
            Assert.IsNotNull(fitter, HudCanvasName + " 에 SafeAreaFitter 가 없다. 월드 빌더를 다시 돌린다");
            Rect original = fitter.AppliedSafeArea;
            float bottom = Screen.height * HomeBarRatio;
            var homeBar = new Rect(0f, bottom, Screen.width, Screen.height - bottom);

            try
            {
                foreach (Rect safeArea in new[] { new Rect(0f, 0f, Screen.width, Screen.height), homeBar })
                {
                    fitter.Apply(safeArea);
                    foreach (string owner in s_windowOwners)
                    {
                        AssertMidway(owner, safeArea);
                    }
                }
            }
            finally
            {
                fitter.Apply(original);
            }
        }

        private void AssertMidway(string owner, Rect safeArea)
        {
            Transform panel = HudChild(owner);
            GameObject content = panel.Find(ContentName).gameObject;
            bool wasActive = content.activeSelf;
            content.SetActive(true);
            try
            {
                Canvas.ForceUpdateCanvases();
                var window = (RectTransform)panel.Find(WindowPath);
                Assert.IsNotNull(window, owner + " 아래에 " + WindowPath + " 가 없다");
                string where = owner + " (Safe Area 아래 " + safeArea.yMin + ")";

                Vector3[] w = Corners(window);
                Vector3[] notice = Corners(HudChild(NoticeName));
                Vector3[] clock = Corners(HudChild(ClockName));
                float below = w[BottomLeft].y - notice[TopRight].y;
                float above = clock[BottomLeft].y - w[TopRight].y;
                Assert.GreaterOrEqual(below, -LayoutTolerance, where + " 의 창이 안내와 겹친다");
                Assert.GreaterOrEqual(above, -LayoutTolerance, where + " 의 창이 시계와 겹친다");
                Assert.AreEqual(above, below, LayoutTolerance, where + " 의 창 위·아래 빈 띠가 다르다");

                Vector3[] toggle = Corners((RectTransform)HotbarToggle());
                bool clear = w[TopRight].x <= toggle[BottomLeft].x + LayoutTolerance
                    || w[BottomLeft].y >= toggle[TopRight].y - LayoutTolerance;
                Assert.IsTrue(clear, where + " 의 창이 접힌 핫바와 겹친다");
            }
            finally
            {
                content.SetActive(wasActive);
            }
        }

        [UnityTest]
        public IEnumerator CenterWindows_OnWidestPhoneWithHomeBar_FitBetweenNoticeAndClock()
        {
            yield return LoadGameFrozen();
            RectTransform canvas = HudCanvas();
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            Assert.IsNotNull(scaler, HudCanvasName + " 에 CanvasScaler 가 없다");
            Assert.AreEqual(CanvasScaler.ScreenMatchMode.MatchWidthOrHeight, scaler.screenMatchMode, "전제: 너비·높이 맞춤");

            // CanvasScaler 의 MatchWidthOrHeight 와 같은 계산 (로그 평균). 테스트 화면은 4:3 이라 가장 낮은 캔버스는 셈으로 본다.
            Vector2 reference = scaler.referenceResolution;
            float logWidth = Mathf.Log(WidePhoneWidth / reference.x, 2f);
            float logHeight = Mathf.Log(WidePhoneHeight / reference.y, 2f);
            float scale = Mathf.Pow(2f, Mathf.Lerp(logWidth, logHeight, scaler.matchWidthOrHeight));
            float canvasHeight = WidePhoneHeight / scale;
            float homeBar = canvasHeight * HomeBarRatio;

            float noticeTop = Span(canvas, HudChild(NoticeName), canvasHeight, homeBar).y;
            float clockBottom = Span(canvas, HudChild(ClockName), canvasHeight, homeBar).x;
            foreach (string owner in s_windowOwners)
            {
                var window = (RectTransform)HudChild(owner).Find(WindowPath);
                Vector2 span = Span(canvas, window, canvasHeight, homeBar);
                Assert.GreaterOrEqual(span.x, noticeTop - LayoutTolerance, owner + " 의 창이 가장 낮은 캔버스에서 안내와 겹친다");
                Assert.LessOrEqual(span.y, clockBottom + LayoutTolerance, owner + " 의 창이 가장 낮은 캔버스에서 시계와 겹친다");
            }
        }

        // 높이 canvasHeight 인 캔버스에서 rect 의 아랫변·윗변 (캔버스 단위). 조상은 모두 캔버스를 채운다고 본다 (전제로 단언).
        // Safe Area 의 아래 여백 bottomInset 은 SafeAreaFitter 처럼 앵커 0 은 그만큼, 가운데는 반, 1 은 0 만큼 올린다.
        private static Vector2 Span(RectTransform canvas, RectTransform rect, float canvasHeight, float bottomInset)
        {
            for (Transform parent = rect.parent; parent != canvas; parent = parent.parent)
            {
                var stretched = (RectTransform)parent;
                Assert.IsTrue(
                    stretched.anchorMin == Vector2.zero && stretched.anchorMax == Vector2.one
                        && stretched.offsetMin == Vector2.zero && stretched.offsetMax == Vector2.zero,
                    "전제: " + parent.name + " 가 캔버스를 채운다");
            }

            float anchor = rect.anchorMin.y;
            Assert.AreEqual(anchor, rect.anchorMax.y, "전제: " + rect.name + " 는 세로로 늘지 않는다");
            float height = rect.rect.height;
            float bottom = anchor * canvasHeight + rect.anchoredPosition.y - rect.pivot.y * height + bottomInset * (1f - anchor);
            return new Vector2(bottom, bottom + height);
        }

        private static Vector3[] Corners(RectTransform rect)
        {
            var corners = new Vector3[CornerCount];
            rect.GetWorldCorners(corners);
            return corners;
        }

        private static RectTransform HudCanvas()
        {
            GameObject canvasObject = GameObject.Find(HudCanvasName);
            Assert.IsTrue(canvasObject != null, "게임 씬에 캔버스가 없다: " + HudCanvasName);
            return (RectTransform)canvasObject.GetComponent<Canvas>().rootCanvas.transform;
        }

        private static RectTransform HudChild(string childName)
        {
            Transform child = HudCanvas().Find(childName);
            Assert.IsTrue(child != null, HudCanvasName + " 아래에 없다: " + childName);
            return (RectTransform)child;
        }
    }
}
