#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.SceneManagement;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Progress;
using CatGames.CatGolf.Sim;
using CatGames.CatGolf.UI;
using CatGames.Core;
using CatGames.Core.Save;
using CatGames.Core.Scenes;
using Object = UnityEngine.Object;

namespace CatGames.CatGolf.Tests.PlayMode
{
    /// <summary>정한 크기의 화면에서 이 게임의 모든 화면을 차례로 띄운다. 글이 맞는지 보는 테스트와 캡처가 같은 길을 쓴다.</summary>
    public abstract class ScreenTourBase : HoleSceneTestBase
    {
        private const float Settled = 0.45f;
        private const int LastPlayed = 23;
        private const int TodayStrokes = 3;

        private long _now = new DateTimeOffset(2026, 12, 24, 12, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds();

        internal PhoneScreen Phone { get; private set; }

        [NUnit.Framework.TearDown]
        public void ReleasePhone()
        {
            Phone?.Release();
            Phone = null;
        }

        protected static T FindScreen<T>() where T : Object
        {
            return Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
        }

        /// <summary>첫 실행의 타이틀, 이어 하기의 타이틀과 그 위의 창 전부.</summary>
        protected IEnumerator TourTitle(SystemLanguage language, Vector2Int size, Func<string, IEnumerator> onShown)
        {
            ColdStart(language, () => _now);
            yield return OpenTitle(size);
            yield return onShown("title_first");

            FillProgress(language);
            yield return OpenTitle(size);
            yield return onShown("title");
            var notice = FindScreen<SaveNotice>();
            notice.gameObject.SetActive(true);
            foreach (string key in new[] { GameText.SaveFailed, GameText.SaveUsedBackup, GameText.SaveDamaged, GameText.SaveNewer })
            {
                LabelText.Show(notice.GetComponentInChildren<LocalizeStringEvent>(), key);
                yield return null;
                yield return onShown("title_" + key);
            }

            notice.gameObject.SetActive(false);
            yield return ShowTwoNews();
            yield return onShown("title_news");
            foreach (NewsRow row in FindScreen<NewsTag>().GetComponentsInChildren<NewsRow>(true)) row.enabled = true;
            FindScreen<NewsTag>().Clear();
            yield return TapButton("CatButton");
            yield return new WaitForSeconds(Settled);
            yield return onShown("furs");
            yield return TapButton("FurCloseButton");
            yield return new WaitForSeconds(Settled);
            yield return TapButton("SettingsButton");
            yield return new WaitForSeconds(Settled);
            yield return onShown("settings");
            yield return TapButton("SettingsCloseButton");
            yield return new WaitForSeconds(Settled);
            yield return TapButton("DailyButton");
            yield return new WaitForSeconds(Settled);
            yield return onShown("daily");
            yield return TapButton("DailyCloseButton");
            yield return new WaitForSeconds(Settled);
            yield return TapButton("BookButton");
            yield return new WaitForSeconds(Settled);
            var book = FindScreen<RulebookPanel>();
            Assert.IsTrue(book.Window.IsReady);
            for (int page = 0; page < RulebookPanel.PageCount; page++)
            {
                if (book.Page != page) book.Turn(page);
                yield return new WaitForSeconds(Settled);
                yield return onShown("book_" + page.ToString("00"));
            }

            book.Turn(RulebookPanel.PageCount - CreditsSheet.PageCount + CreditsSheet.FontPage);
            yield return new WaitForSeconds(Settled);
            yield return TapButton("LicensesButton");
            yield return null;
            yield return onShown("licenses");

            Services.Get<CourseProgress>().SeeEnding();
            book.Turn(RulebookPanel.PageCount - 2);
            book.Turn(RulebookPanel.PageCount - 1);
            yield return new WaitForSeconds(Settled);
            Assert.IsNotNull(GameObject.Find("ReplayButton"), "엔딩을 본 뒤에는 다시 볼 수 있다");
            yield return onShown("book_replay");
        }

        /// <summary>코스 사이의 그림 넷, 홀의 화면과 그 위의 것, 엔딩.</summary>
        protected IEnumerator TourGame(SystemLanguage language, Vector2Int size, Func<string, IEnumerator> onShown)
        {
            FillProgress(language);
            yield return LoadHole(1);
            yield return UsePhone(size);
            var story = FindScreen<StoryScreen>();
            foreach (StoryPage page in Enum.GetValues(typeof(StoryPage)))
            {
                story.Show(page);
                yield return new WaitForSeconds(1.9f);
                yield return onShown("story_" + (int)page);
            }

            yield return PassStory();
            var weak = new List<StrokeRecord>();
            for (int i = 0; i < ProgressRules.SkipStrokes; i++) weak.Add(new StrokeRecord(ShotInput.FromAngle(i % 2 * Math.PI, 1.2, Play.Field.Tuning), 0, default));
            HoleReplay.Run(Play.Session, weak);
            Assert.IsTrue(Game.CanSkip, "전제: 약하게 여덟 번 쳤다");
            yield return new WaitForSeconds(3.6f);
            yield return onShown("hole_later");
            yield return TapButton("PauseButton");
            yield return null;
            yield return onShown("pause");
            yield return TapButton("ResumeButton");

            Game.Open(LastPlayed + 1);
            HoleReplay.Run(Play.Session, HoleBot.Solve(Play));
            var band = FindScreen<ResultBand>();
            yield return WaitUntil(() => band.IsShown && band.IsStamped, "도장");
            yield return new WaitForSeconds(0.9f);
            yield return onShown("result");

            Services.Get<GameFlow>().TryStartDaily();
            yield return SceneManager.LoadSceneAsync(SceneNames.Game, LoadSceneMode.Single);
            yield return FindHole();
            yield return UsePhone(size);
            HoleReplay.Run(Play.Session, HoleBot.Solve(Play));
            band = FindScreen<ResultBand>();
            yield return WaitUntil(() => band.IsShown && band.IsStamped, "컵 도장");
            yield return new WaitForSeconds(0.9f);
            yield return onShown("result_daily");

            Services.Get<CourseProgress>().SeeEnding();
            Assert.IsTrue(Services.Get<GameFlow>().TryReplayEnding());
            var ending = FindScreen<EndingScreen>();
            ending.Show(true);
            yield return WaitUntil(() => ending.IsWaiting, "첫 톡");
            yield return new WaitForSeconds(Settled);
            yield return onShown("ending_wait");
            yield return TapEnding(ending);
            yield return new WaitForSeconds(1.6f);
            yield return onShown("ending_after");
            for (int page = 0; page < CreditsSheet.PageCount; page++)
            {
                yield return WaitUntil(() => ending.IsOnPages && ending.IsWaiting && ending.CreditsPage == page, "크레딧 " + page);
                yield return new WaitForSeconds(Settled);
                yield return onShown("ending_page" + page);
                if (page < CreditsSheet.PageCount - 1) yield return TapEnding(ending);
            }
        }

        // 엔딩에서 돌아온 타이틀처럼 공과 부칙을 잇달아 말한다. 둘 다 보일 때 시간을 세운다.
        private static IEnumerator ShowTwoNews()
        {
            var tag = FindScreen<NewsTag>();
            tag.Show(new HoleNews { Balls = new[] { BallKind.Yarn }, Extras = new[] { RuleExtra.FirstSplash } }, 0, 0f);
            NewsRow[] rows = tag.GetComponentsInChildren<NewsRow>(true);
            yield return WaitUntil(() => Array.TrueForAll(rows, row => row.Alpha >= 1f), "소식 두 줄");
            foreach (NewsRow row in rows) row.enabled = false;
        }

        protected IEnumerator TapEnding(EndingScreen ending)
        {
            yield return TouchAt(Second, UnityEngine.InputSystem.TouchPhase.Began, PixelOf(ending.gameObject));
            yield return TouchAt(Second, UnityEngine.InputSystem.TouchPhase.Ended, PixelOf(ending.gameObject));
        }

        /// <summary>지금 씬을 그 크기의 화면에 건다.</summary>
        protected IEnumerator UsePhone(Vector2Int size)
        {
            Phone?.Release();
            Phone = PhoneScreen.Of(size.x, size.y);
            Phone.Attach();
            yield return null;
            Phone.Fit();
            yield return null;
            if (Runner == null) yield break;
            Runner.PixelsPerMillimeter = Phone.Height / PhoneHeight;
            Middle = new Vector2(Phone.Width * 0.5f, Phone.Height * 0.3f);
        }

        /// <summary>스물세 홀까지 온 저장: 도장이 들쭉날쭉하고, 공 몇 개와 부칙 둘을 얻었고, 오늘의 홀을 가끔 했다.</summary>
        protected void FillProgress(SystemLanguage language)
        {
            ColdStart(language, () => _now);
            var course = Services.Get<CourseProgress>();
            var rules = Services.Get<Rulebook>();
            var diary = Services.Get<DailyDiary>();
            for (int number = HoleNumbers.First; number <= LastPlayed; number++)
            {
                course.SetMark(number, number == 21 ? default(HoleMark).WithSkip() : new HoleMark(1 + number % 4, false, number % 3 != 0, number % 5 == 0));
                rules.Add(number);
                if (number < LastPlayed) rules.MarkRead(number);
            }

            course.SetLastHole(LastPlayed);
            rules.Add(RuleExtra.FirstSplash);
            rules.Add(RuleExtra.EighthStroke);
            int today = Services.Get<DayClock>().Today;
            foreach (int ago in new[] { 0, 1, 2, 5, 6, 9, 13, 14, 20, 26 })
            {
                for (int i = 0; i <= ago % 3; i++) diary.CountTry(today - ago);

                // 오늘은 아직 한 수가 아니다: 빈 발바닥 도장 안의 목표 타수가 보인다
                diary.Offer(today - ago, ago == 0 ? TodayStrokes : 1 + ago % 3);
            }

            Services.Get<SaveSystem>().Save();
        }

        private IEnumerator OpenTitle(Vector2Int size)
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Title, LoadSceneMode.Single);
            yield return null;
            yield return UsePhone(size);
            yield return new WaitForSeconds(Settled);
        }
    }
}
#endif
