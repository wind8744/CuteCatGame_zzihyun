#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using CatGames.CatGolf.UI;
using TMPro;
using Object = UnityEngine.Object;

namespace CatGames.CatGolf.Tests.PlayMode
{
    /// <summary>
    /// 지금 맨 앞에 있는 화면을 잰다: 글이 제자리와 안전 영역 안에 있고 서로 겹치지 않는가, 단추가 엄지만큼 크고 그 가운데를 누르면 정말 그 단추인가.
    /// 어긋난 것을 모두 모아 한 번에 말한다.
    /// </summary>
    internal static class LayoutCheck
    {
        // 390 폭의 화면에서 pt
        private const float LeastTouch = 44f;
        private const float Slack = 1.5f;
        private const float LeastVisible = 0.05f;

        public static void Run(PhoneScreen phone, string screen, List<string> faults)
        {
            Canvas.ForceUpdateCanvases();
            string where = screen + " " + phone.Width + "x" + phone.Height + ": ";
            Transform[] fronts = Fronts();
            CheckTexts(phone, fronts, where, faults);
            CheckButtons(phone, fronts, where, faults);
        }

        /// <summary>그 글이 자리에 다 들어갔는가. 아니면 까닭이다.</summary>
        public static string FaultOf(TMP_Text text)
        {
            text.ForceMeshUpdate();
            Rect rect = text.rectTransform.rect;
            Bounds shown = text.textBounds;
            bool isTooWide = shown.size.x > rect.width + Slack;
            bool isTooTall = shown.size.y > rect.height + Slack;
            return text.isTextOverflowing || isTooWide || isTooTall
                ? "'" + text.text + "' 가 자리 " + rect.size + " 를 넘는다: " + shown.size + ", 크기 " + text.fontSize
                : null;
        }

        // 덮인 것은 보지 않는다: 이야기 > 창 > 일시정지 > 나머지
        private static Transform[] Fronts()
        {
            var story = Object.FindAnyObjectByType<StoryScreen>();
            if (story != null) return new[] { story.transform };
            var ending = Object.FindAnyObjectByType<EndingScreen>();
            if (ending != null) return new[] { ending.transform };
            WindowMotion window = Object.FindObjectsByType<WindowMotion>().FirstOrDefault(shown => shown.IsOpen);
            if (window != null) return new[] { window.transform };
            GameObject pause = GameObject.Find("PausePanel/Area");
            if (pause != null) return new[] { pause.transform };
            return Object.FindObjectsByType<Canvas>().Where(canvas => canvas.isRootCanvas).Select(canvas => canvas.transform).ToArray();
        }

        private static void CheckTexts(PhoneScreen phone, Transform[] fronts, string where, List<string> faults)
        {
            TMP_Text[] texts = fronts.SelectMany(front => front.GetComponentsInChildren<TMP_Text>()).Where(text => text.enabled && !string.IsNullOrEmpty(text.text) && AlphaOf(text) > LeastVisible).ToArray();
            Assert.IsNotEmpty(texts, where + "글이 하나도 없다");
            var boxes = new Rect[texts.Length];
            for (int i = 0; i < texts.Length; i++)
            {
                string fault = FaultOf(texts[i]);
                if (fault != null) faults.Add(where + texts[i].name + " " + fault);
                Bounds shown = texts[i].textBounds;
                boxes[i] = OnScreen(phone, texts[i].transform, shown.min, shown.max);
                if (!Contains(phone.SafeArea, boxes[i])) faults.Add(where + texts[i].name + " '" + texts[i].text + "' 가 안전 영역 밖이다: " + boxes[i]);
                for (int j = 0; j < i; j++)
                {
                    if (Shrink(boxes[i]).Overlaps(Shrink(boxes[j]))) faults.Add(where + "'" + texts[i].text + "' 와 '" + texts[j].text + "' 가 겹친다");
                }
            }
        }

        private static void CheckButtons(PhoneScreen phone, Transform[] fronts, string where, List<string> faults)
        {
            foreach (Selectable button in fronts.SelectMany(front => front.GetComponentsInChildren<Selectable>()))
            {
                if (!button.IsInteractable()) continue;
                var rect = (RectTransform)button.transform;
                Vector4 padding = button.TryGetComponent(out Image image) ? image.raycastPadding : Vector4.zero;
                float width = rect.rect.width - padding.x - padding.z;
                float height = rect.rect.height - padding.y - padding.w;
                if (width < LeastTouch || height < LeastTouch) faults.Add(where + button.name + " 이 작다: " + width + "x" + height);
                Vector2 middle = OnScreen(phone, rect, rect.rect.min, rect.rect.max).center;
                if (!phone.SafeArea.Contains(middle)) faults.Add(where + button.name + " 이 안전 영역 밖이다: " + middle);

                // 창의 바탕 전체가 단추인 것은 가운데에 다른 것이 얹혀 있어도 된다
                if (button.GetComponent<WindowMotion>() != null) continue;
                GameObject hit = HitAt(middle);
                if (hit != button.gameObject) faults.Add(where + button.name + " 의 가운데를 누르면 " + (hit == null ? "아무것도 아니다" : hit.name + " 이다"));
            }
        }

        private static GameObject HitAt(Vector2 pixel)
        {
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = pixel }, hits);
            if (hits.Count == 0) return null;
            GameObject top = hits[0].gameObject;
            Selectable owner = top.GetComponentInParent<Selectable>();
            return owner != null ? owner.gameObject : top;
        }

        private static float AlphaOf(TMP_Text text)
        {
            float alpha = text.color.a;
            foreach (CanvasGroup group in text.GetComponentsInParent<CanvasGroup>()) alpha *= group.alpha;
            return alpha;
        }

        private static Rect OnScreen(PhoneScreen phone, Transform owner, Vector3 min, Vector3 max)
        {
            Vector2 a = RectTransformUtility.WorldToScreenPoint(phone.Camera, owner.TransformPoint(min));
            Vector2 b = RectTransformUtility.WorldToScreenPoint(phone.Camera, owner.TransformPoint(max));
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        private static bool Contains(Rect area, Rect box)
        {
            return box.xMin >= area.xMin - Slack && box.yMin >= area.yMin - Slack && box.xMax <= area.xMax + Slack && box.yMax <= area.yMax + Slack;
        }

        private static Rect Shrink(Rect box)
        {
            return new Rect(box.x + Slack, box.y + Slack, box.width - 2f * Slack, box.height - 2f * Slack);
        }
    }
}
#endif
