#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatPool.Core;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.Core;
using CatGames.Core.Save;
using TMPro;
using Object = UnityEngine.Object;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>
    /// S5b 의 화면마다 글이 잘리지 않고, 단추가 안전 영역 안에서 손가락만 하고, 글과 단추가 서로 덮지 않는다: 여섯 화면비 × 두 언어.
    /// CATPOOL_CAPTURE_DIR 를 주면 본 화면을 그림으로 남긴다.
    /// </summary>
    public sealed class NightLayoutTests : MatchTestBase
    {
        private const float LeastTouch = 44f;

        private Vector2Int _size;
        private SystemLanguage _language;

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator EveryScreen_FitsAndNothingCoversAnother(
            [ValueSource(typeof(PhoneScreen), nameof(PhoneScreen.Sizes))] Vector2Int size, [Values(SystemLanguage.Korean, SystemLanguage.English)] SystemLanguage language)
        {
            _size = size;
            _language = language;

            // 첫 실행과 첫 수업
            FreshStart(language);
            yield return OpenGame(size.x, size.y);
            foreach (float time in new[] { 1.2f, 1.9f, 2.5f, 3.8f })
            {
                yield return WaitUntil(() => Table.SceneTime >= time || Play != null, "장면");
                Look("01_Arrival_" + time.ToString("F1", System.Globalization.CultureInfo.InvariantCulture));
            }

            yield return WaitUntil(() => Play != null && Play.Stage == PlayStage.Aim, "첫 수업");
            yield return Wait(2.4f);
            Look("02_Lesson");
            foreach (int hour in new[] { 10, 11, 1, 2, 4 })
            {
                FreshStart(language);
                PassTheFirstRun();
                WinUntil(hour);
                Table.Night.TryGetLesson(hour, out OneShotAsset lesson);
                for (int i = 0; i < 6 && hour != 10; i++) Services.Get<OneShotBook>().Try(lesson.ToOneShot().Number);
                yield return OpenGame(size.x, size.y);
                yield return PressPlay();
                yield return Wait(0.6f);
                Look("03_Lesson_" + hour);
            }

            // 벽시계: 첫 밤, 이기고 두고 온 밤, 접을까, 엔딩 뒤
            FreshStart(language);
            PassTheFirstRun();
            yield return OpenGame(size.x, size.y);
            Look("04_Clock_First");
            var night = Services.Get<NightBook>();
            WinUntil(10);
            for (int i = 0; i < NightBook.LossesToSkip; i++) night.Finish(10, false, Array.Empty<Footprint>());
            night.Skip();
            for (int i = 0; i < NightBook.LossesToSkip; i++) night.Finish(11, false, Array.Empty<Footprint>());
            Services.Get<SessionNotes>().IsMatchLost = true;
            yield return OpenGame(size.x, size.y);
            Look("05_Clock_Skip");
            Assert.IsTrue(Night.Open(10, 3));
            yield return PlayOn(new List<ulong>(), () => Services.Get<MatchBook>().HasShot && Play.Stage == PlayStage.Aim);
            yield return TapButton("MenuButton");
            yield return Wait(0.1f);
            Look("06_Clock_Resume");
            yield return TapButton("Hour9");
            yield return Wait(0.1f);
            yield return TapButton("PlayButton");
            yield return Wait(0.1f);
            Look("07_Clock_Fold");

            // 상대마다의 카드
            FreshStart(language);
            PassTheFirstRun();
            WinUntil(NightHours.None);
            Services.Get<NightBook>().SeeEnding();
            Services.Get<NightBook>().FinishHard(9, true);
            yield return OpenGame(size.x, size.y);
            for (int i = 0; i < NightHours.Count; i++)
            {
                yield return TapButton("Hour" + NightHours.At(i));
                yield return Wait(0.05f);
                Look("08_Clock_Card_" + NightHours.At(i));
            }

            yield return TapButton("HardButton");
            yield return Wait(0.1f);
            Look("09_Clock_Hard");

            // 9시 판의 첫 말과 결과
            FreshStart(language);
            PassTheFirstRun();
            yield return OpenMatch(9, 7, size.x, size.y);
            yield return WaitForStage(PlayStage.Aim);
            yield return Wait(0.3f);
            Look("10_Match_FillSlots");
            foreach (bool isWon in new[] { true, false })
            {
                FreshStart(language);
                PassTheFirstRun();
                for (int i = 1; i < NightBook.LossesToSkip; i++) Services.Get<NightBook>().Finish(9, false, Array.Empty<Footprint>());
                yield return LeaveFinished(9, isWon);
                yield return OpenGame(size.x, size.y);
                yield return WaitUntil(() => GameObject.Find("ResultBar") != null, "결과");
                yield return Wait(0.5f);
                Look(isWon ? "11_Result_Won" : "12_Result_Lost");
            }

            // 엔딩
            FreshStart(language);
            PassTheFirstRun();
            WinUntil(NightHours.None);
            Services.Get<NightBook>().Finish(6, true, Enumerable.Range(0, 12).Select(i => new Footprint(300 + 30 * i, 300 + 70 * i, 65)).ToArray());
            yield return OpenGame(size.x, size.y);
            yield return TapButton("Hour7");
            foreach (float time in new[] { 1.4f, 4.5f, 6.4f, 9.6f, 12.8f, 15f })
            {
                yield return WaitUntil(() => Table.SceneTime >= time, "엔딩");
                Look("13_Ending_" + time.ToString("00.0", System.Globalization.CultureInfo.InvariantCulture));
            }

            yield return WaitUntil(() => GameObject.Find("CreditsDoneButton") != null, "크레딧");
            yield return Wait(0.1f);
            Look("14_Credits", true);
        }

        private IEnumerator PressPlay()
        {
            yield return null;
            yield return TapButton("PlayButton");
            yield return WaitUntil(() => Play != null, "수업");
        }

        private static IEnumerator Wait(float seconds)
        {
            float until = Time.time + seconds;
            while (Time.time < until) yield return null;
        }

        /// <param name="isOverlay">크레딧은 칠판의 두 줄 위에 선다: 글끼리는 보지 않는다.</param>
        private void Look(string name, bool isOverlay = false)
        {
            string folder = Environment.GetEnvironmentVariable(MatchCaptureTests.DirVariable);
            if (!string.IsNullOrEmpty(folder)) Phone.SavePng(Path.Combine(folder, "S5b_" + name + "_" + _size.x + "_" + _language + ".png"));
            Canvas.ForceUpdateCanvases();
            Rect safe = Grown(Phone.SafeArea, 1f);
            Button[] buttons = Object.FindObjectsByType<Button>();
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
                if (text.name == "CreditsBody" || text.name == "SeatPrompt") Assert.IsFalse(text.isTextOverflowing || text.isTextTruncated, where + text.text);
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

        private static bool Contains(Rect whole, Rect part) => part.xMin >= whole.xMin && part.xMax <= whole.xMax && part.yMin >= whole.yMin && part.yMax <= whole.yMax;

        private static Rect Grown(Rect rect, float by) => Rect.MinMaxRect(rect.xMin - by, rect.yMin - by, rect.xMax + by, rect.yMax + by);

        private Rect RectOf(Transform shown)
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
