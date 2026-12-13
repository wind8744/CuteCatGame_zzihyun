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
    /// </summary>
    public sealed class HitAreaLayoutTests : SceneTestBase
    {
        private const string MapButtonName = "Map";
        private const string GearName = "Settings";
        private const string GiveButtonName = "GiveButton";

        // 닫기 버튼은 창마다 하나다. 이보다 적게 찾으면 이름이나 찾는 곳이 바뀐 것이다.
        private const int MinCloseButtonCount = 8;

        private const float LayoutTolerance = 0.5f;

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
