using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 지원하는 가장 작은 화면(16:9 폰, 667 × 375 pt)에서 HUD 의 누르는 것과 창의 닫기·주기 버튼의 누르는 영역이 44 pt 이상인지 본다 (M10c R1).
    /// 그림의 크기는 그대로이고 raycastPadding 으로 누르는 영역만 넓힌다. 넓힌 영역이 같은 줄의 다른 버튼과 겹치지 않는지도 본다. 전부 [정지] 다.
    /// 재화를 쓰는 버튼 넷 (넓히기 확인 창의 넓히기·나중에, 가게 줄의 사기·여러 개) 도 같고 (M11 R2), 가게의 닫기와 그 아래 첫 줄 버튼의 누르는 영역이
    /// 떨어져 있는지, 닫기의 아래가 여러 개가 아니라 낱개 사기인지 본다. 네 줄이 된 요리 창의 Cook·Eat 도 같고 (M11b S14),
    /// 일꾼 창의 주민 버튼·받기·빈 자리 채우기도 같다 (M11b S13. 줄의 간격이 누르는 높이와 같아 위아래로 맞닿되 겹치지 않는다).
    /// </summary>
    public sealed class HitAreaLayoutTests : SceneTestBase
    {
        private const string MapButtonName = "Map";
        private const string GearName = "Settings";
        private const string GiveButtonName = "GiveButton";

        // 닫기 버튼은 창마다 하나다. 이보다 적게 찾으면 이름이나 찾는 곳이 바뀐 것이다.
        private const int MinCloseButtonCount = 8;

        private const float LayoutTolerance = 0.5f;

        // 재화를 쓰는 버튼 (M11 R2).
        private const string ExpandConfirmName = "UI_ExpandConfirm";
        private const string WindowName = "Window";
        private const int ShopRowCount = 3;

        // 요리 창의 줄은 두 칸씩이다: i 번째의 바로 위는 i - 2 번째다.
        private const int KitchenRowCount = 8;
        private const int KitchenColumnCount = 2;

        // 일꾼 창의 버튼: 받기, 닫기, 빈 자리 채우기, 네 줄의 주민 셋씩.
        private const int WorkButtonCount = 15;

        // 가게의 닫기의 누르는 영역과 그 아래 첫 줄 버튼의 누르는 영역 사이 (캔버스 단위). 닫기는 위로만 넓혀 아랫변이 그림 그대로다 (154),
        // 첫 줄 버튼은 위아래로 9 씩 넓힌다 (윗변 146). 닫기를 아래로도 넓히면 0 아래로 겹친다.
        private const float MinCloseToRowGap = 8f;

        [UnityTest]
        public IEnumerator HudButtons_OnSmallestScreen_HitAreaIsAtLeastFingerSize()
        {
            yield return LoadGameFrozen();
            Canvas.ForceUpdateCanvases();
            Transform hud = GameObject.Find(HudCanvasName).transform;
            float minTapSize = PlayModeTestHelpers.MinTapCanvasSize(hud.GetComponent<CanvasScaler>());

            AssertHitSize(FindGraphic(hud, MapButtonName), minTapSize);
            AssertHitSize(FindGraphic(hud, GearName), minTapSize);
            AssertHitSize(FindGraphic(hud, HotbarName + "/" + HotbarToggleName), minTapSize);
        }

        [UnityTest]
        public IEnumerator WindowCloseAndGiveButtons_OnSmallestScreen_HitAreaIsAtLeastFingerSizeAndClear()
        {
            yield return LoadGameFrozen();
            Canvas.ForceUpdateCanvases();
            Transform hud = GameObject.Find(HudCanvasName).transform;
            float minTapSize = PlayModeTestHelpers.MinTapCanvasSize(hud.GetComponent<CanvasScaler>());

            var buttons = new List<Button>();
            foreach (Button button in hud.GetComponentsInChildren<Button>(true))
            {
                if (button.name == CloseButtonName)
                {
                    buttons.Add(button);
                }
            }

            Assert.GreaterOrEqual(buttons.Count, MinCloseButtonCount, "창의 닫기 버튼을 다 찾지 못했다");
            Button give = null;
            foreach (Button button in hud.Find(DialogueName).GetComponentsInChildren<Button>(true))
            {
                if (button.name == GiveButtonName)
                {
                    give = button;
                }
            }

            Assert.IsNotNull(give, "대사 창에 " + GiveButtonName + " 이 없다");
            buttons.Add(give);

            foreach (Button button in buttons)
            {
                AssertHitSize(button.targetGraphic, minTapSize);
                AssertClearOfSiblings(button);
            }
        }

        [UnityTest]
        public IEnumerator SpendButtons_OnSmallestScreen_HitAreaIsAtLeastFingerSizeAndClear()
        {
            yield return LoadGameFrozen();
            Canvas.ForceUpdateCanvases();
            Transform hud = GameObject.Find(HudCanvasName).transform;
            float minTapSize = PlayModeTestHelpers.MinTapCanvasSize(hud.GetComponent<CanvasScaler>());

            // 넓히기 확인 창: 넓히기와 나중에. 서로 겹치지 않는다.
            Transform confirmWindow = hud.Find(ExpandConfirmName + "/" + WindowName);
            Assert.IsNotNull(confirmWindow, "넓히기 확인 창이 없다");
            foreach (string name in new[] { PrimaryButtonName, SecondaryButtonName })
            {
                Button button = RequireButton(confirmWindow, name);
                AssertHitSize(button.targetGraphic, minTapSize);
                AssertClearOfSiblings(button);
            }

            // 가게의 줄마다: 사기와 여러 개. 같은 줄에서도, 위아래 줄과도 겹치지 않는다 (줄이 달라 부모가 다르므로 창의 좌표로 본다).
            Transform shopWindow = hud.Find(ShopName + "/" + ShopContentName + "/" + WindowName);
            Assert.IsNotNull(shopWindow, "가게 창이 없다");
            var buyHits = new Rect[ShopRowCount];
            var buyManyHits = new Rect[ShopRowCount];
            for (int i = 0; i < ShopRowCount; i++)
            {
                Button buy = RequireButton(ShopRow(i), BuyButtonName);
                Button buyMany = RequireButton(ShopRow(i), BuyManyButtonName);
                AssertHitSize(buy.targetGraphic, minTapSize);
                AssertHitSize(buyMany.targetGraphic, minTapSize);
                AssertClearOfSiblings(buy);
                AssertClearOfSiblings(buyMany);
                buyHits[i] = HitRectIn(shopWindow, buy.targetGraphic);
                buyManyHits[i] = HitRectIn(shopWindow, buyMany.targetGraphic);
                if (i > 0)
                {
                    Assert.LessOrEqual(buyHits[i].yMax, buyHits[i - 1].yMin + LayoutTolerance, "사기 버튼의 누르는 영역이 윗줄과 겹친다: 줄 " + i);
                    Assert.LessOrEqual(
                        buyManyHits[i].yMax, buyManyHits[i - 1].yMin + LayoutTolerance, "여러 개 버튼의 누르는 영역이 윗줄과 겹친다: 줄 " + i);
                }
            }

            // 닫기 아래에 있는 것은 낱개 사기다 (여러 개는 옆으로 비켜 있다). 그 둘의 누르는 영역은 떨어져 있다.
            Button close = RequireButton(shopWindow, CloseButtonName);
            AssertHitSize(close.targetGraphic, minTapSize);
            Rect closeHit = HitRectIn(shopWindow, close.targetGraphic);
            Assert.IsTrue(
                buyHits[0].xMin < closeHit.xMax && buyHits[0].xMax > closeHit.xMin, "전제: 첫 줄의 사기가 닫기의 아래에 있다");
            Assert.LessOrEqual(
                buyManyHits[0].xMax, closeHit.xMin + LayoutTolerance, "여러 개 버튼이 닫기의 아래에 있다 (닫기를 누르려다 열 개를 산다)");
            Assert.GreaterOrEqual(
                closeHit.yMin - buyHits[0].yMax, MinCloseToRowGap - LayoutTolerance, "닫기와 첫 줄 사기의 누르는 영역이 너무 붙었다");
            Assert.GreaterOrEqual(
                closeHit.yMin - buyManyHits[0].yMax, MinCloseToRowGap - LayoutTolerance, "닫기와 첫 줄 여러 개의 누르는 영역이 너무 붙었다");
        }

        [UnityTest]
        public IEnumerator KitchenButtons_OnSmallestScreen_HitAreaIsAtLeastFingerSizeAndClear()
        {
            yield return LoadGameFrozen();
            Canvas.ForceUpdateCanvases();
            Transform hud = GameObject.Find(HudCanvasName).transform;
            float minTapSize = PlayModeTestHelpers.MinTapCanvasSize(hud.GetComponent<CanvasScaler>());
            Transform window = hud.Find(KitchenName + "/" + ShopContentName + "/" + WindowName);
            Assert.IsNotNull(window, "요리 창이 없다");

            Rect closeHit = HitRectIn(window, RequireButton(window, CloseButtonName).targetGraphic);
            foreach (string name in new[] { CookButtonName, EatButtonName })
            {
                var hits = new Rect[KitchenRowCount];
                for (int i = 0; i < KitchenRowCount; i++)
                {
                    Button button = RequireButton(KitchenRow(i).transform, name);
                    AssertHitSize(button.targetGraphic, minTapSize);
                    AssertClearOfSiblings(button);
                    hits[i] = HitRectIn(window, button.targetGraphic);

                    // 위아래로 이웃한 줄의 같은 버튼과도, 머리줄의 닫기와도 겹치지 않는다 (부모가 달라 창의 좌표로 본다).
                    if (i >= KitchenColumnCount)
                    {
                        Assert.LessOrEqual(
                            hits[i].yMax, hits[i - KitchenColumnCount].yMin + LayoutTolerance, name + " 의 누르는 영역이 윗줄과 겹친다: 줄 " + i);
                    }
                    else
                    {
                        Assert.GreaterOrEqual(
                            closeHit.yMin - hits[i].yMax, MinCloseToRowGap - LayoutTolerance, "닫기와 첫 줄 " + name + " 의 누르는 영역이 너무 붙었다: 줄 " + i);
                    }
                }
            }
        }

        [UnityTest]
        public IEnumerator WorkButtons_OnSmallestScreen_HitAreaIsAtLeastFingerSizeAndClear()
        {
            yield return LoadGameFrozen();
            Canvas.ForceUpdateCanvases();
            Transform hud = GameObject.Find(HudCanvasName).transform;
            float minTapSize = PlayModeTestHelpers.MinTapCanvasSize(hud.GetComponent<CanvasScaler>());
            Transform window = hud.Find(WorkName + "/" + ShopContentName + "/" + WindowName);
            Assert.IsNotNull(window, "일꾼 창이 없다");

            // 창의 버튼 전부: 머리줄의 받기·닫기, 줄마다의 주민, 발치의 빈 자리 채우기. 부모가 달라 창의 좌표로 서로 견준다.
            Button[] buttons = window.GetComponentsInChildren<Button>(true);
            Assert.AreEqual(WorkButtonCount, buttons.Length, "일꾼 창의 버튼을 다 찾지 못했다");
            for (int i = 0; i < buttons.Length; i++)
            {
                AssertHitSize(buttons[i].targetGraphic, minTapSize);
                Rect hit = Shrink(HitRectIn(window, buttons[i].targetGraphic));
                for (int other = i + 1; other < buttons.Length; other++)
                {
                    Assert.IsFalse(
                        hit.Overlaps(Shrink(HitRectIn(window, buttons[other].targetGraphic))),
                        PathOf(buttons[i].transform) + " 의 누르는 영역이 " + PathOf(buttons[other].transform) + " 와 겹친다");
                }
            }
        }

        private static Button RequireButton(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            Assert.IsNotNull(child, PathOf(parent) + " 아래에 " + name + " 이 없다");
            Assert.IsTrue(child.TryGetComponent(out Button button), name + " 에 Button 이 없다");
            Assert.IsNotNull(button.targetGraphic, name + " 에 누르는 그래픽이 없다");
            Assert.IsTrue(button.targetGraphic.raycastTarget, name + " 이 탭을 받지 않는다");
            return button;
        }

        // space 의 좌표로 본 누르는 영역: 사각형을 raycastPadding 만큼 넓힌 것 (음수가 바깥). 부모가 다른 버튼끼리 견줄 때 쓴다.
        private static Rect HitRectIn(Transform space, Graphic graphic)
        {
            RectTransform rect = graphic.rectTransform;
            Vector4 padding = graphic.raycastPadding;
            Vector2 localMin = rect.rect.min + new Vector2(padding.x, padding.y);
            Vector2 localMax = rect.rect.max - new Vector2(padding.z, padding.w);
            Vector2 min = space.InverseTransformPoint(rect.TransformPoint(localMin));
            Vector2 max = space.InverseTransformPoint(rect.TransformPoint(localMax));
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static Graphic FindGraphic(Transform hud, string path)
        {
            Transform child = hud.Find(path);
            Assert.IsNotNull(child, path + " 이 없다");
            Assert.IsTrue(child.TryGetComponent(out Graphic graphic), path + " 에 Graphic 이 없다");
            Assert.IsTrue(graphic.raycastTarget, path + " 이 탭을 받지 않는다");
            return graphic;
        }

        private static void AssertHitSize(Graphic graphic, float minTapSize)
        {
            Assert.IsNotNull(graphic, "누르는 그래픽이 없다");
            Vector2 hit = PlayModeTestHelpers.HitSize(graphic);
            string name = PathOf(graphic.transform);
            Assert.GreaterOrEqual(hit.x, minTapSize - LayoutTolerance, name + " 의 누르는 폭이 가장 작은 화면에서 44 pt 보다 작다");
            Assert.GreaterOrEqual(hit.y, minTapSize - LayoutTolerance, name + " 의 누르는 높이가 가장 작은 화면에서 44 pt 보다 작다");
        }

        // 같은 부모 아래의 다른 버튼과 누르는 영역이 겹치지 않는다 (겹치면 나중에 그려지는 쪽이 가장자리 탭을 가져간다).
        private static void AssertClearOfSiblings(Button button)
        {
            Rect hit = HitRectInParent(button.targetGraphic);
            Transform parent = button.transform.parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform sibling = parent.GetChild(i);
                if (sibling == button.transform || !sibling.TryGetComponent(out Selectable other) || other.targetGraphic == null)
                {
                    continue;
                }

                if (other.targetGraphic.transform != sibling)
                {
                    continue;
                }

                Rect otherHit = HitRectInParent(other.targetGraphic);
                Assert.IsFalse(
                    Shrink(hit).Overlaps(Shrink(otherHit)),
                    PathOf(button.transform) + " 의 누르는 영역이 " + sibling.name + " 와 겹친다");
            }
        }

        // 부모 좌표의 누르는 영역: 사각형을 raycastPadding 만큼 넓힌 것 (음수가 바깥).
        private static Rect HitRectInParent(Graphic graphic)
        {
            RectTransform rect = graphic.rectTransform;
            Vector4 padding = graphic.raycastPadding;
            Vector2 min = (Vector2)rect.localPosition + rect.rect.min + new Vector2(padding.x, padding.y);
            Vector2 max = (Vector2)rect.localPosition + rect.rect.max - new Vector2(padding.z, padding.w);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static Rect Shrink(Rect rect)
        {
            return Rect.MinMaxRect(rect.xMin + LayoutTolerance, rect.yMin + LayoutTolerance, rect.xMax - LayoutTolerance, rect.yMax - LayoutTolerance);
        }

        private static string PathOf(Transform transform)
        {
            return transform.parent == null ? transform.name : transform.parent.name + "/" + transform.name;
        }
    }
}
