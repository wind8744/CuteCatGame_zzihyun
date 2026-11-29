using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 먹은 표시의 배치 실수를 화면을 보지 않고 잡는다. 전부 [정지] 다.
    /// UI_Hud 는 Screen Space Overlay 라 월드 좌표가 곧 화면 픽셀이다. 그래서 포함과 좌우는 월드 모서리로 비교한다
    /// (WeatherLayoutTests 와 같은 방식이다).
    /// </summary>
    public sealed class MealLayoutTests : SceneTestBase
    {
        // UI_Hud 의 자식 가운데 바탕 클래스에 이름이 없는 것.
        private const string ClockName = "Clock";

        // 먹은 표시 아래의 판.
        private const string PlateName = "Plate";

        // 월드 모서리를 비교할 때 봐주는 오차 (화면 픽셀).
        private const float LayoutTolerance = 0.5f;

        // GetWorldCorners 가 채우는 순서: 왼쪽 아래, 왼쪽 위, 오른쪽 위, 오른쪽 아래.
        private const int CornerCount = 4;
        private const int BottomLeft = 0;
        private const int TopLeft = 1;
        private const int TopRight = 2;

        [UnityTest]
        public IEnumerator Hud_Fed_SitsLeftOfWeatherInsideCanvasAndTakesNoTaps()
        {
            yield return LoadGameFrozen();
            RectTransform fed = FindHudChild(FedName);
            RectTransform weather = FindHudChild(WeatherName);
            RectTransform clock = FindHudChild(ClockName);
            Assert.IsTrue(fed == FedDisplay.transform, "UI_Hud/" + FedName + " 이 먹은 표시가 아니다");

            Canvas.ForceUpdateCanvases();
            var fedCorners = new Vector3[CornerCount];
            var weatherCorners = new Vector3[CornerCount];
            var clockCorners = new Vector3[CornerCount];
            var canvasCorners = new Vector3[CornerCount];
            fed.GetWorldCorners(fedCorners);
            weather.GetWorldCorners(weatherCorners);
            clock.GetWorldCorners(clockCorners);
            FindHudCanvas().GetWorldCorners(canvasCorners);

            // 캔버스 안이고 날씨 판의 왼쪽 옆이다.
            for (int i = 0; i < CornerCount; i++)
            {
                Assert.GreaterOrEqual(fedCorners[i].x, canvasCorners[BottomLeft].x - LayoutTolerance, FedName + " 이 캔버스의 왼쪽으로 나간다");
                Assert.LessOrEqual(fedCorners[i].x, canvasCorners[TopRight].x + LayoutTolerance, FedName + " 이 캔버스의 오른쪽으로 나간다");
                Assert.GreaterOrEqual(fedCorners[i].y, canvasCorners[BottomLeft].y - LayoutTolerance, FedName + " 이 캔버스의 아래로 나간다");
                Assert.LessOrEqual(fedCorners[i].y, canvasCorners[TopRight].y + LayoutTolerance, FedName + " 이 캔버스의 위로 나간다");
            }

            Assert.LessOrEqual(
                fedCorners[TopRight].x, weatherCorners[BottomLeft].x + LayoutTolerance, FedName + " 이 " + WeatherName + " 와 겹친다");

            // 시계 줄의 다른 판과 같은 높이다.
            Assert.AreEqual(
                clockCorners[TopLeft].y, fedCorners[TopLeft].y, LayoutTolerance, FedName + " 의 윗변이 " + ClockName + " 과 다르다");
            Assert.AreEqual(
                clockCorners[BottomLeft].y, fedCorners[BottomLeft].y, LayoutTolerance, FedName + " 의 아랫변이 " + ClockName + " 과 다르다");

            // 판과 그림 가운데 어느 것도 탭을 가리지 않는다. 꺼져 있는 것까지 본다.
            Graphic[] graphics = fed.GetComponentsInChildren<Graphic>(true);
            Assert.Greater(graphics.Length, 0, FedName + " 아래에 그려지는 것이 하나도 없다");
            for (int i = 0; i < graphics.Length; i++)
            {
                Assert.IsFalse(graphics[i].raycastTarget, FedName + " 의 " + graphics[i].name + " 이 탭을 가린다");
            }

            // 먹지 않은 것이 기본이다. 루트는 켜져 버스를 듣고 판만 꺼져 있다.
            Transform plate = fed.Find(PlateName);
            Assert.IsTrue(plate != null, FedName + " 아래에 없다: " + PlateName);
            Assert.IsTrue(fed.gameObject.activeSelf, FedName + " 이 꺼진 채 시작한다 (버스를 듣지 못한다)");
            Assert.IsFalse(plate.gameObject.activeSelf, PlateName + " 이 켜진 채 시작한다");
            Assert.IsFalse(FedDisplay.IsShown, "새 게임인데 먹은 표시가 켜져 있다");
        }

        [UnityTest]
        public IEnumerator Hud_Children_KeepFedBetweenCoinsAndHotbar()
        {
            yield return LoadGameFrozen();

            int coinsIndex = FindHudChild(CoinsName).GetSiblingIndex();
            int fedIndex = FindHudChild(FedName).GetSiblingIndex();
            int hotbarIndex = FindHudChild(HotbarName).GetSiblingIndex();

            Assert.Less(coinsIndex, fedIndex, CoinsName + " 는 " + FedName + " 보다 먼저 그려져야 한다");
            Assert.Less(fedIndex, hotbarIndex, FedName + " 는 " + HotbarName + " 보다 먼저 그려져야 한다");

            // 떨어지는 무늬는 여전히 맨 아래다.
            Assert.AreEqual(0, FindHudChild(WeatherOverlayName).GetSiblingIndex(), WeatherOverlayName + " 가 첫 자식이 아니다");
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
            RectTransform canvas = FindHudCanvas();
            Transform child = canvas.Find(childName);
            Assert.IsTrue(child != null, canvas.name + " 아래에 없다: " + childName);
            return (RectTransform)child;
        }
    }
}
