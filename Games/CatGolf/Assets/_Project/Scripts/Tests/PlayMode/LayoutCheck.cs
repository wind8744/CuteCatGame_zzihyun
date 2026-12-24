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
        // 그 기기의 진짜 pt. 캔버스의 단위로 재면 작은 기기에서 단추가 함께 줄어든 것을 못 본다.
        private const float LeastTouch = 44f;
        private const float TouchSlack = 0.25f;

        // 이웃한 누르는 자리가 이보다 깊이 겹치면 엉뚱한 것이 눌린다 (pt)
        private const float MostOverlap = 3f;
        // 가장 흔한 폰에서 읽는 글의 크기 (pt). 작은 화면에서는 화면과 함께 줄어든다.
        private const float LeastText = 14f;
        private const float UsualPixelsPerPoint = 3f;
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

        // 덮인 것은 보지 않는다: 이야기 > 라이선스 > 창 > 일시정지 > 나머지
        private static Transform[] Fronts()
        {
            var story = Object.FindAnyObjectByType<StoryScreen>();
            if (story != null) return new[] { story.transform };
            var ending = Object.FindAnyObjectByType<EndingScreen>();
            if (ending != null) return new[] { ending.transform };
            var licenses = Object.FindAnyObjectByType<LicensePages>();
            if (licenses != null) return new[] { licenses.transform };
            WindowMotion window = Object.FindObjectsByType<WindowMotion>().FirstOrDefault(shown => shown.IsOpen);
            if (window != null) return new[] { window.transform };
            GameObject pause = GameObject.Find("PausePanel/Area");
            if (pause != null) return new[] { pause.transform };
            return Object.FindObjectsByType<Canvas>().Where(canvas => canvas.isRootCanvas).Select(canvas => canvas.transform).ToArray();
        }

        private static void CheckTexts(PhoneScreen phone, Transform[] fronts, string where, List<string> faults)
        {
            TMP_Text[] texts = fronts.SelectMany(front => front.GetComponentsInChildren<TMP_Text>()).Where(text => text.enabled && !string.IsNullOrEmpty(text.text) && AlphaOf(text) > LeastVisible)

                // 밀어 읽는 글은 창에서 잘리는 것이 맞다
                .Where(text => text.GetComponentInParent<RectMask2D>() == null).ToArray();
            Assert.IsNotEmpty(texts, where + "글이 하나도 없다");
            var boxes = new Rect[texts.Length];
            for (int i = 0; i < texts.Length; i++)
            {
                string fault = FaultOf(texts[i]);
                if (fault != null) faults.Add(where + texts[i].name + " " + fault);
                float points = texts[i].fontSize * texts[i].transform.lossyScale.y / phone.Camera.orthographicSize / 2f * phone.Height / phone.PixelsPerPoint;
                if (phone.PixelsPerPoint >= UsualPixelsPerPoint && points < LeastText - 0.05f) faults.Add(where + "'" + texts[i].text + "' 의 글자가 작다: " + points + " pt");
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
            var touches = new List<(Selectable Button, Rect Area)>();
            foreach (Selectable button in fronts.SelectMany(front => front.GetComponentsInChildren<Selectable>()))
            {
                if (!button.IsInteractable()) continue;
                var rect = (RectTransform)button.transform;
                Rect touch = TouchOf(phone, button);
                Vector2 points = touch.size / phone.PixelsPerPoint;
                if (points.x < LeastTouch - TouchSlack || points.y < LeastTouch - TouchSlack) faults.Add(where + button.name + " 이 작다: " + points + " pt");
                Vector2 middle = OnScreen(phone, rect, rect.rect.min, rect.rect.max).center;
                if (!phone.SafeArea.Contains(middle)) faults.Add(where + button.name + " 이 안전 영역 밖이다: " + middle);

                // 창의 바탕 전체가 단추인 것은 가운데에 다른 것이 얹혀 있어도 된다
                if (button.GetComponent<WindowMotion>() != null) continue;
                foreach ((Selectable other, Rect area) in touches)
                {
                    if (button.transform.IsChildOf(other.transform) || other.transform.IsChildOf(button.transform)) continue;
                    float deep = Mathf.Min(Mathf.Min(touch.xMax, area.xMax) - Mathf.Max(touch.xMin, area.xMin), Mathf.Min(touch.yMax, area.yMax) - Mathf.Max(touch.yMin, area.yMin));
                    if (deep > MostOverlap * phone.PixelsPerPoint) faults.Add(where + button.name + " 와 " + other.name + " 의 누르는 자리가 겹친다: " + deep / phone.PixelsPerPoint + " pt");
                }

                touches.Add((button, touch));
                GameObject hit = HitAt(middle);
                if (hit != button.gameObject) faults.Add(where + button.name + " 의 가운데를 누르면 " + (hit == null ? "아무것도 아니다" : hit.name + " 이다"));
            }
        }

        /// <summary>그 단추가 듣는 자리 (픽셀). 그림보다 넓힌 몫을 더하고 화면 밖은 뺀다.</summary>
        public static Rect TouchOf(PhoneScreen phone, Selectable button)
        {
            Rect rect = ((RectTransform)button.transform).rect;
            Vector4 padding = button.TryGetComponent(out Image image) ? image.raycastPadding : Vector4.zero;
            Rect touch = OnScreen(phone, button.transform, rect.min + new Vector2(padding.x, padding.y), rect.max - new Vector2(padding.z, padding.w));
            return Rect.MinMaxRect(Mathf.Max(0f, touch.xMin), Mathf.Max(0f, touch.yMin), Mathf.Min(phone.Width, touch.xMax), Mathf.Min(phone.Height, touch.yMax));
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
