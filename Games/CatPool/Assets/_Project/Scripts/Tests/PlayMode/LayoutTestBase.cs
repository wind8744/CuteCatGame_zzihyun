#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Object = UnityEngine.Object;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>화면 하나의 자리를 재는 시험의 바탕: 글이 잘리지 않고, 단추가 안전 영역 안에서 손가락만 하고, 글과 단추가 서로 덮지 않는다. CATPOOL_CAPTURE_DIR 를 주면 본 화면을 그림으로 남긴다.</summary>
    public abstract class LayoutTestBase : MatchTestBase
    {
        private const float LeastTouch = 44f;

        // 가장 작은 글의 크기 (허브 §13, PoolUi.LeastTextSize)
        private const float LeastText = 13f;

        // 두 줄이 넘는 글
        private static readonly string[] s_manyLines = { "CreditsBody", "SeatPrompt", "DuoSeat", "PassLine" };

        private string _prefix;
        private Vector2Int _size;
        private SystemLanguage _language;

        /// <param name="prefix">그림 파일의 머리.</param>
        protected void Begin(string prefix, Vector2Int size, SystemLanguage language)
        {
            _prefix = prefix;
            _size = size;
            _language = language;
        }

        protected static IEnumerator Wait(float seconds)
        {
            float until = Time.time + seconds;
            while (Time.time < until) yield return null;
        }

        /// <param name="isOverlay">크레딧은 칠판의 두 줄 위에 선다: 글끼리는 보지 않는다.</param>
        protected void Look(string name, bool isOverlay = false)
        {
            Save(name);
            Canvas.ForceUpdateCanvases();
            Rect safe = Grown(Phone.SafeArea, 1f);
            Button[] buttons = Object.FindObjectsByType<Button>();
            foreach (TMP_Text text in Object.FindObjectsByType<TMP_Text>().Where(text => text.text.Length > 0))
            {
                float scale = text.transform.lossyScale.x / text.canvas.rootCanvas.transform.lossyScale.x * text.canvas.rootCanvas.scaleFactor / Phone.PixelsPerPoint;
                Assert.GreaterOrEqual(text.fontSize * scale, LeastText - 0.1f, name + " " + _size + " " + _language + ": 글이 작다: " + text.name + " " + text.text);
            }

            TMP_Text[] texts = Object.FindObjectsByType<TMP_Text>().Where(text => text.text.Length > 0 && text.canvasRenderer.GetAlpha() > 0f && text.maxVisibleCharacters > 0).ToArray();
            string where = name + " " + _size + " " + _language + ": ";
            for (int i = 0; i < buttons.Length; i++)
            {
                Rect rect = RectOf(buttons[i].transform);
                Assert.IsTrue(Contains(safe, rect), where + buttons[i].name + " 이 안전 영역 밖이다");
                Assert.GreaterOrEqual(Mathf.Min(rect.width, rect.height) / Phone.PixelsPerPoint, LeastTouch - 0.5f, where + buttons[i].name + " 이 작다");
                for (int k = 0; k < i; k++) Assert.IsFalse(rect.Overlaps(RectOf(buttons[k].transform)), where + buttons[i].name + " 과 " + buttons[k].name + " 이 겹친다");
            }

            for (int i = 0; i < texts.Length; i++)
            {
                TMP_Text text = texts[i];
                text.ForceMeshUpdate();
                Rect ink = InkOf(text);
                if (s_manyLines.Any(text.name.StartsWith)) Assert.IsFalse(text.isTextOverflowing || text.isTextTruncated, where + text.text);
                else AgreeThatItFits(text);
                Assert.IsTrue(Contains(safe, ink), where + text.name + " 의 글이 안전 영역 밖이다: " + text.text);
                foreach (Button button in buttons)
                {
                    if (text.transform.IsChildOf(button.transform)) continue;
                    Assert.IsFalse(Grown(ink, -1f).Overlaps(RectOf(button.transform)), where + text.text + " 을 " + button.name + " 이 덮는다");
                }

                for (int k = 0; k < i && !isOverlay; k++) Assert.IsFalse(Grown(ink, -1f).Overlaps(InkOf(texts[k])), where + text.text + " 과 " + texts[k].text + " 이 겹친다");
            }
        }

        /// <summary>그림만 남긴다.</summary>
        protected void Save(string name)
        {
            string folder = Environment.GetEnvironmentVariable(MatchCaptureTests.DirVariable);
            if (!string.IsNullOrEmpty(folder)) Phone.SavePng(Path.Combine(folder, _prefix + name + "_" + _size.x + "_" + _language + ".png"));
        }

        protected static bool Contains(Rect whole, Rect part) => part.xMin >= whole.xMin && part.xMax <= whole.xMax && part.yMin >= whole.yMin && part.yMax <= whole.yMax;

        private static Rect Grown(Rect rect, float by) => Rect.MinMaxRect(rect.xMin - by, rect.yMin - by, rect.xMax + by, rect.yMax + by);

        protected Rect RectOf(Transform shown)
        {
            var corners = new Vector3[4];
            ((RectTransform)shown).GetWorldCorners(corners);
            return Between(corners[0], corners[2]);
        }

        private Rect InkOf(TMP_Text text)
        {
            Bounds bounds = text.textBounds;
            return Between(text.transform.TransformPoint(bounds.min), text.transform.TransformPoint(bounds.max));
        }

        private Rect Between(Vector3 low, Vector3 high)
        {
            Vector2 from = RectTransformUtility.WorldToScreenPoint(Phone.Camera, low);
            Vector2 to = RectTransformUtility.WorldToScreenPoint(Phone.Camera, high);
            return Rect.MinMaxRect(from.x, from.y, to.x, to.y);
        }
    }
}
#endif
