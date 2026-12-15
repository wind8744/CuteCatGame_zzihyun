using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatMakja.UI;

namespace CatGames.CatMakja.Editor
{
    /// <summary>
    /// 다시 보기의 틀(`UI_Replay`)을 만든다: 시계와 조작을 덮는 위아래의 띠, 되감기 표시, 넘기기 안내. HUD 의 위, 카드의 아래다.
    /// 중계 자막의 자리는 두 띠의 사이라 끝난 순간의 한 줄이 이어서 보인다.
    /// </summary>
    internal static class ReplayBuilder
    {
        internal const string CanvasName = "UI_Replay";

        private const int Order = 5;

        // 위 띠는 기록의 띠까지, 아래 띠는 두 엄지의 구역까지 덮는다. 화면 밖까지 넉넉히 크다.
        private const float TopEdge = -216f;
        private const float BottomEdge = 462f;
        private const float BarWidth = 4000f;
        private const float BarHeight = 1200f;
        private const float TitleFont = 76f;
        private const float HintFont = 50f;

        public static void Build()
        {
            RectTransform canvas = SceneKit.CreateCanvas(CanvasName, Order, true);
            RectTransform root = SceneKit.CreateRect(canvas, "Frame", Vector2.zero, Vector2.zero, Vector2.zero);
            root.anchorMax = Vector2.one;
            CanvasGroup group = HudBuilder.Group(root, 0f);
            group.interactable = true;
            Button skip = HudBuilder.CreateSkipArea(root);

            RectTransform topPlace = SceneKit.CreateRect(root, "Top", HudBuilder.Top, new Vector2(0f, TopEdge), Vector2.zero);
            RectTransform top = Bar(topPlace, 0f);
            RectTransform bottomPlace = SceneKit.CreateRect(root, "Bottom", new Vector2(0.5f, 0f), new Vector2(0f, BottomEdge), Vector2.zero);
            RectTransform bottom = Bar(bottomPlace, 1f);

            Image mark = SceneKit.CreateImage(top, "Mark", "SPR_Icon_Replay", CardBuilder.Middle, new Vector2(-190f, 106f), new Vector2(110f, 80f));
            CardBuilder.Label(top, "Title", MakjaStrings.ReplayTitle, new Vector2(60f, 106f), new Vector2(360f, 100f), TitleFont, UiPalette.Cream);
            RectTransform hint = SceneKit.CreateRect(bottom, "SkipHint", CardBuilder.Middle, new Vector2(0f, -150f), new Vector2(900f, 80f));
            SceneKit.AddLabel(hint, MakjaStrings.ReplaySkip, HintFont, HintFont * 0.8f, UiPalette.Cream);

            var overlay = new SerializedObject(canvas.gameObject.AddComponent<ReplayOverlay>());
            SceneKit.SetObject(overlay, "_group", group);
            SceneKit.SetObject(overlay, "_top", top);
            SceneKit.SetObject(overlay, "_bottom", bottom);
            SceneKit.SetObject(overlay, "_skipHint", HudBuilder.Group(hint, 0f));
            SceneKit.SetObject(overlay, "_mark", HudBuilder.Group(mark));
            SceneKit.SetObject(overlay, "_skipArea", skip);
            overlay.ApplyModifiedPropertiesWithoutUndo();
            SceneKit.Fit(canvas, topPlace, bottomPlace);
        }

        // 안쪽 가장자리가 0 인 띠. pivotY 가 0 이면 위로, 1 이면 아래로 뻗는다. 글은 이 안에 서서 띠와 함께 들어온다.
        private static RectTransform Bar(Transform place, float pivotY)
        {
            RectTransform body = SceneKit.CreateRect(place, "Body", CardBuilder.Middle, Vector2.zero, Vector2.zero);
            Image bar = SceneKit.CreateRect(body, "Bar", CardBuilder.Middle, Vector2.zero, new Vector2(BarWidth, BarHeight)).gameObject.AddComponent<Image>();
            bar.rectTransform.pivot = new Vector2(0.5f, pivotY);
            bar.rectTransform.anchoredPosition = Vector2.zero;
            bar.color = UiPalette.Ink;
            bar.raycastTarget = false;
            return body;
        }
    }
}
