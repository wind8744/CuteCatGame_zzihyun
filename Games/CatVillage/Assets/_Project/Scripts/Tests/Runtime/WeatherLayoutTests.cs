using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 날씨 판과 떨어지는 무늬의 배치 실수를 화면을 보지 않고 잡는다. 전부 [정지] 다.
    /// UI_Hud 는 Screen Space Overlay 라 월드 좌표가 곧 화면 픽셀이다. 그래서 포함, 겹침, 위아래는 월드 모서리로 비교한다
    /// (EconomyLayoutTests 와 같은 방식이다).
    /// </summary>
    public sealed class WeatherLayoutTests : SceneTestBase
    {
        // UI_Hud 의 자식 가운데 바탕 클래스에 이름이 없는 것.
        private const string ClockName = "Clock";
        private const string ScreenFaderName = "ScreenFader";

        // 날씨 판과 무늬 아래의 이름.
        private const string IconName = "Icon";
        private const string PatternName = "Pattern";

        private const int MidMorningMinute = 600;

        // 월드 모서리를 비교할 때 봐주는 오차 (화면 픽셀).
        private const float LayoutTolerance = 0.5f;

        // 화면 위 가운데.
        private const float TopCenterX = 0.5f;
        private const float TopCenterY = 1f;

        // 날씨 판의 왼변과 캔버스의 왼변 사이에 남아야 하는 여백 (캔버스 너비에 대한 비율). 모서리에 붙지 않는다.
        private const float MinLeftMarginRatio = 0.1f;

        // GetWorldCorners 가 채우는 순서: 왼쪽 아래, 왼쪽 위, 오른쪽 위, 오른쪽 아래.
        private const int CornerCount = 4;
        private const int BottomLeft = 0;
        private const int TopLeft = 1;
        private const int TopRight = 2;

        [UnityTest]
        public IEnumerator Hud_Weather_SitsLeftOfClockAtSameHeight()
        {
            yield return LoadGameFrozen();
            RectTransform weather = FindHudChild(WeatherName);
            RectTransform clock = FindHudChild(ClockName);
            Assert.IsTrue(weather == WeatherDisplay.transform, "UI_Hud/" + WeatherName + " 이 날씨 표시가 아니다");

            var topCenter = new Vector2(TopCenterX, TopCenterY);
            Assert.AreEqual(topCenter, weather.anchorMin, WeatherName + " 의 anchorMin");
            Assert.AreEqual(topCenter, weather.anchorMax, WeatherName + " 의 anchorMax");

            Canvas.ForceUpdateCanvases();
            var weatherCorners = new Vector3[CornerCount];
            var clockCorners = new Vector3[CornerCount];
            var canvasCorners = new Vector3[CornerCount];
            weather.GetWorldCorners(weatherCorners);
            clock.GetWorldCorners(clockCorners);
            FindHudCanvas().GetWorldCorners(canvasCorners);

            // 시계의 왼쪽 옆에 같은 높이로 놓인다.
            Assert.LessOrEqual(
                weatherCorners[TopRight].x, clockCorners[BottomLeft].x + LayoutTolerance, WeatherName + " 가 " + ClockName + " 와 겹친다");
            Assert.AreEqual(
                clockCorners[TopLeft].y, weatherCorners[TopLeft].y, LayoutTolerance, WeatherName + " 의 윗변이 " + ClockName + " 과 다르다");
            Assert.AreEqual(
                clockCorners[BottomLeft].y, weatherCorners[BottomLeft].y, LayoutTolerance,
                WeatherName + " 의 아랫변이 " + ClockName + " 과 다르다");

            // 캔버스 안이고 모서리에 붙지 않는다 (가로 화면의 둥근 모서리와 노치를 피한다).
            AssertCornersInside(weatherCorners, canvasCorners, WeatherName, HudCanvasName);
            float canvasWidth = canvasCorners[TopRight].x - canvasCorners[BottomLeft].x;
            Assert.Greater(
                weatherCorners[BottomLeft].x - canvasCorners[BottomLeft].x,
                canvasWidth * MinLeftMarginRatio,
                WeatherName + " 가 캔버스의 왼쪽 모서리에 너무 가깝다");

            // 그림은 판 안에 있다.
            var iconCorners = new Vector3[CornerCount];
            ((RectTransform)FindChild(weather, IconName)).GetWorldCorners(iconCorners);
            AssertCornersInside(iconCorners, weatherCorners, IconName, WeatherName);

            // 판과 그림 가운데 어느 것도 탭을 가리지 않는다. 꺼져 있는 것까지 본다.
            AssertNothingTakesTaps(weather);
        }

        [UnityTest]
        public IEnumerator Hud_Children_KeepOverlayBelowEveryHudElement()
        {
            yield return LoadGameFrozen();

            // 자식 순서가 그리는 순서다. 떨어지는 무늬는 맨 아래에 그려져 모든 HUD 요소에 가려진다.
            string[] drawOrder =
            {
                WeatherOverlayName, ClockName, WeatherName, CoinsName, HotbarName, ShopName, NoticeName, DialogueName,
                ScreenFaderName, SleepConfirmName, DaySummaryName,
            };
            Assert.AreEqual(0, FindHudChild(WeatherOverlayName).GetSiblingIndex(), WeatherOverlayName + " 가 첫 자식이 아니다");

            int previousIndex = FindHudChild(drawOrder[0]).GetSiblingIndex();
            for (int i = 1; i < drawOrder.Length; i++)
            {
                int index = FindHudChild(drawOrder[i]).GetSiblingIndex();
                Assert.Less(previousIndex, index, drawOrder[i - 1] + " 는 " + drawOrder[i] + " 보다 먼저 그려져야 한다");
                previousIndex = index;
            }
        }

        [UnityTest]
        public IEnumerator Overlay_WhileRaining_CoversCanvasAndReceivesNoTaps()
        {
            yield return LoadGameFrozen();
            AssertWeather(PlayModeTestHelpers.FirstRainyDay, Weather.Rain);
            Cycle.SetTime(PlayModeTestHelpers.FirstRainyDay, MidMorningMinute);
            Assert.IsTrue(WeatherDisplay.IsOverlayVisible, "전제: 무늬가 보인다");
            SettleWeatherOverlay();

            RectTransform overlay = FindHudChild(WeatherOverlayName);
            var pattern = (RectTransform)FindChild(overlay, PatternName);
            Assert.IsTrue(pattern.gameObject.activeInHierarchy, "전제: 무늬가 켜져 있다");

            // 무늬는 화면 전체를 덮는다.
            var patternCorners = new Vector3[CornerCount];
            var canvasCorners = new Vector3[CornerCount];
            pattern.GetWorldCorners(patternCorners);
            FindHudCanvas().GetWorldCorners(canvasCorners);
            for (int i = 0; i < CornerCount; i++)
            {
                Assert.AreEqual(canvasCorners[i].x, patternCorners[i].x, LayoutTolerance, PatternName + " 의 모서리 x " + i);
                Assert.AreEqual(canvasCorners[i].y, patternCorners[i].y, LayoutTolerance, PatternName + " 의 모서리 y " + i);
            }

            // 중첩 캔버스라 무늬를 미는 동안 HUD 의 나머지가 다시 만들어지지 않는다. 탭은 받지 않는다.
            Assert.IsTrue(overlay.TryGetComponent(out Canvas _), WeatherOverlayName + " 에 Canvas 가 없다");
            Assert.IsFalse(
                overlay.TryGetComponent(out GraphicRaycaster _), WeatherOverlayName + " 에 GraphicRaycaster 가 있다 (탭을 가로챈다)");
            AssertNothingTakesTaps(overlay);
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

        // root 와 그 아래에 그려지는 것이 하나 이상 있고, 어느 것도 탭을 받지 않는다. 꺼져 있는 것까지 본다.
        private static void AssertNothingTakesTaps(Transform root)
        {
            Graphic[] graphics = root.GetComponentsInChildren<Graphic>(true);
            Assert.Greater(graphics.Length, 0, root.name + " 아래에 그려지는 것이 하나도 없다");
            for (int i = 0; i < graphics.Length; i++)
            {
                Assert.IsFalse(graphics[i].raycastTarget, root.name + " 의 " + graphics[i].name + " 이 탭을 가린다");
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
