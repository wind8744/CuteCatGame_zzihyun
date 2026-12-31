#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatPool.Core;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;
using CatGames.Core;
using CatGames.Core.Calendar;
using TMPro;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>한 수의 화면 (M1 S6b): 벽시계에서 들어가 손가락으로 고르고 풀고 돌아온다.</summary>
    public sealed class ShelfScreenTests : LayoutTestBase
    {
        private const long DaySeconds = 86_400L;

        private long _now;

        [SetUp]
        public void SetClock()
        {
            // 2026-12-31 목요일 12:00 UTC
            _now = new DateTimeOffset(2026, 12, 31, 12, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds();
        }

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator AllThirtySix_AreSolvedByTheFinger()
        {
            Begin("S6b_Solve_", new Vector2Int(1170, 2532), SystemLanguage.Korean);
            Restart(true);
            yield return OpenShelf();
            for (int number = 1; number <= OneShot.BookCount; number++)
            {
                yield return Press("Problem" + number);
                Assert.AreEqual(number, Play.Problem.Number);
                Assert.AreEqual(TextOf(Table.Shelf.Problems[number - 1].LineKey), GameObject.Find("BoardLine").GetComponent<TMP_Text>().text);
                yield return SolveIt(number.ToString("00"));
                Assert.IsTrue(Services.Get<OneShotBook>().MarkOf(number).IsSolved, number + "번");
                Assert.AreEqual(0, Services.Get<OneShotBook>().MarkOf(number).Tries - 1, number + "번을 한 번에 풀지 못했다");
            }

            Assert.AreEqual("36/36", GameObject.Find("SolvedCount").GetComponent<TMP_Text>().text);
            Assert.IsTrue(EarnedLooks.Has(ClothChoice.DawnViolet, Services.Get<NightBook>(), Services.Get<OneShotBook>()));
        }

        /// <summary>요일마다 하나씩 이레. 푼 날에만 발자국이 찍힌다.</summary>
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Today_ForAWholeWeek_IsSolvedByTheFinger()
        {
            Begin("S6b_Day_", new Vector2Int(1170, 2532), SystemLanguage.Korean);
            Restart(false);
            yield return OpenShelf();
            var kinds = new HashSet<OneShotKind>();
            for (int i = 0; i < OneShotDays.DaysPerWeek; i++, _now += DaySeconds)
            {
                yield return null;
                yield return null;
                int today = Services.Get<DayClock>().Today;
                yield return Press("TodayButton");
                kinds.Add(Play.Problem.Kind);
                Assert.AreEqual(Table.Shelf.OfDay(today).Number, Play.Problem.Number);
                yield return SolveIt(i.ToString());
                Assert.IsTrue(Services.Get<OneShotBook>().MarkOfDay(today).IsSolved);
                Assert.IsFalse(Services.Get<OneShotBook>().MarkOfDay(today + 1).IsSolved);
                Assert.IsTrue(IsStamped(today), "달력의 발자국");
            }

            Assert.AreEqual(OneShotDays.DaysPerWeek, kinds.Count);
            Assert.AreEqual(0, Services.Get<OneShotBook>().SolvedCount, "서른여섯에는 들지 않는다");
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Wrong_IsLaidAgainAtOnce_AndHintsComeAtThreeAndSix()
        {
            Restart(true);
            yield return OpenShelf();
            yield return Press("Problem7");
            ulong laid = Play.Match.Fingerprint();
            for (int tries = 1; tries <= 6; tries++)
            {
                yield return WaitForStage(PlayStage.Seat);
                Assert.AreEqual(tries > 3, GameObject.Find("HintSeat") != null, tries + "번째의 자리");
                yield return Sit(Play.Problem.AnswerSeat);
                yield return WaitForStage(PlayStage.Aim);
                Assert.IsNull(GameObject.Find("HintDot0"), tries + "번째의 방향");

                // 답의 반대쪽으로 살살
                Play.Aim(-Play.Problem.AnswerX, -Play.Problem.AnswerY);
                yield return Pull(0.12);
                yield return LetGo(0.12);
                yield return WaitForStage(PlayStage.Over);
                float over = Time.time;
                yield return WaitForStage(PlayStage.Seat);
                Assert.Less(Time.time - over, 0.4f, "0.3 초 만에 다시 놓인다");
                Assert.AreEqual(laid, Play.Match.Fingerprint(), "그대로 다시 놓인다");
                Assert.AreEqual(tries, Services.Get<OneShotBook>().MarkOf(7).Tries);
            }

            // 껐다 켜도 못 푼 수가 남아 귀띔이 그대로다
            ColdStart(SystemLanguage.Korean, () => _now);
            yield return OpenShelf();
            yield return Press("Problem7");
            yield return WaitForStage(PlayStage.Seat);
            Assert.IsNotNull(GameObject.Find("HintSeat"));
            yield return Sit(Play.Problem.AnswerSeat);
            yield return WaitForStage(PlayStage.Aim);
            Assert.IsNotNull(GameObject.Find("HintDot0"), "여섯 번 뒤의 방향");
            yield return Press("MenuButton");
            Assert.IsNotNull(GameObject.Find("ShelfBox"), "세 줄은 목록으로 돌아간다");
            Assert.IsNull(Play);
            yield return Press("ShelfBackButton");
            Assert.IsNotNull(GameObject.Find("Dial"), "목록에서 벽시계로");
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Kinds_OpenAsTheNightReachesTheirHour()
        {
            Restart(false);
            WinUntil(11);
            yield return OpenShelf();
            for (int kind = 0; kind < 6; kind++)
            {
                bool isOpen = kind < 3;
                Assert.AreEqual(isOpen, GameObject.Find("Lock" + kind) == null, "묶음 " + kind);
                for (int i = 1; i <= OneShot.PerKind; i++) Assert.AreEqual(isOpen, GameObject.Find("Problem" + (kind * OneShot.PerKind + i)).GetComponent<Button>().interactable);
            }

            yield return Press("Problem19");
            Assert.IsNull(Play, "안 열린 문제는 눌리지 않는다");
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Midnight_ChangesTheOpenList_ButNotTheProblemBeingSolved()
        {
            _now = new DateTimeOffset(2026, 12, 31, 23, 59, 58, TimeSpan.Zero).ToUnixTimeSeconds();
            Restart(false);
            UseZone(0);
            yield return OpenShelf();
            int before = Services.Get<DayClock>().Today;
            string kind = Kind();
            _now += 2L;
            yield return null;
            yield return null;
            Assert.AreNotEqual(kind, Kind(), "펴 둔 채 자정이 지났다");

            // 금요일 밤에 연 문제를 토요일에 풀면 금요일의 것이다
            _now += DaySeconds - 1L;
            yield return Press("TodayButton");
            _now += 60L;
            yield return SolveIt(null);
            var book = Services.Get<OneShotBook>();
            Assert.IsTrue(book.MarkOfDay(before + 1).IsSolved);
            Assert.IsFalse(book.MarkOfDay(before + 2).IsSolved);
        }

        /// <summary>날짜를 앞뒤로, 시간대를 바꿔, 일흔 해 뒤로 옮겨도 그날의 문제 하나가 열리고 적어 둔 날은 남는다.</summary>
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Today_WhenTheDateMoves_IsThatDaysAndOldMarksStay()
        {
            Restart(false);
            UseZone(0);
            yield return OpenShelf();
            var book = Services.Get<OneShotBook>();
            int first = Services.Get<DayClock>().Today;
            book.SolveDay(first);
            foreach (int days in new[] { 1, -3, 400, -400, 25_567 })
            {
                _now += days * DaySeconds;
                yield return null;
                yield return null;
                int today = Services.Get<DayClock>().Today;
                Assert.AreEqual(TextOf(GameText.KindOf(Table.Shelf.OfDay(today).Kind)), Kind());
                yield return Press("TodayButton");
                Assert.AreEqual(Table.Shelf.OfDay(today).Number, Play.Problem.Number);
                yield return Press("MenuButton");
                _now -= days * DaySeconds;
                yield return null;
                yield return null;
                Assert.IsTrue(IsStamped(first), days + "일을 다녀와도 남는다");
            }

            // 한낮(UTC)에서 14시간 앞선 곳은 다음 날이다. 앱이 돌아오면 다시 읽는다.
            UseZone(14);
            yield return OpenShelf();
            Assert.AreEqual(first + 1, Services.Get<DayClock>().Today);
            Assert.IsTrue(IsStamped(first));
            Assert.IsFalse(IsStamped(first + 1));
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator UnfinishedMatch_IsStillThereAfterAProblem()
        {
            Restart(false);
            yield return OpenMatch(9, 5);
            yield return PlayOn(new List<ulong>(), () => Services.Get<MatchBook>().HasShot && Play.Stage == PlayStage.Aim);
            ulong going = Play.Match.Fingerprint();
            yield return Press("MenuButton");
            yield return Press("ShelfButton");
            yield return Press("Problem2");
            yield return SolveIt(null);
            yield return Press("ShelfBackButton");
            yield return Press("ResumeButton");
            Assert.AreEqual(going, Play.Match.Fingerprint());
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator EveryShelfScreen_FitsAndNothingCoversAnother(
            [ValueSource(typeof(PhoneScreen), nameof(PhoneScreen.Sizes))] Vector2Int size, [Values(SystemLanguage.Korean, SystemLanguage.English)] SystemLanguage language)
        {
            Begin("S6b_", size, language);
            FreshStart(language, () => _now);
            PassTheFirstRun();
            WinUntil(11);
            var book = Services.Get<OneShotBook>();
            int today = Services.Get<DayClock>().Today;
            foreach (int back in new[] { 1, 2, 5, 9, 16, 21 }) book.SolveDay(today - back);
            book.Solve(3);
            book.Solve(8);
            yield return OpenGame(size.x, size.y);
            Look("01_Clock");
            yield return Press("Hour1");
            Look("02_Clock_Closed");
            yield return Press("ShelfButton");
            Look("03_Shelf_Locked");
            WinUntil(NightHours.None);
            yield return Press("ShelfBackButton");
            for (int number = 1; number <= OneShot.BookCount; number++) book.Solve(number);
            yield return Press("ShelfButton");
            for (int i = 0; i < OneShotDays.DaysPerWeek; i++, _now += DaySeconds)
            {
                yield return null;
                yield return null;
                Look("04_Shelf_Day" + i);
                yield return Press("TodayButton");
                yield return Wait(0.4f);
                Look("05_Today" + i);
                yield return Press("MenuButton");
            }

            // 새 수업 넷과 바꾼 문제 셋
            foreach (int number in new[] { 7, 13, 19, 25, 11, 26, 30 })
            {
                yield return Press("Problem" + number);
                yield return Wait(0.4f);
                Look("06_Problem" + number.ToString("00"));
                yield return Press("MenuButton");
            }
        }

        private void Restart(bool isAllOpen)
        {
            FreshStart(SystemLanguage.Korean, () => _now);
            Services.Get<FirstTips>().Tell(FirstTip.CameIn);
            if (isAllOpen) WinUntil(NightHours.None);
        }

        private void UseZone(int hours)
        {
            TimeZoneInfo zone = TimeZoneInfo.CreateCustomTimeZone("Test", TimeSpan.FromHours(hours), "Test", "Test");
            Services.Unregister<DayClock>();
            Services.Register(new DayClock(() => _now, () => zone));
        }

        private IEnumerator OpenShelf()
        {
            yield return OpenGame();
            yield return Press("ShelfButton");
            Assert.IsNotNull(GameObject.Find("ShelfBox"));
        }

        // 답대로 앉고 겨누고 당긴다. 풀리면 목록으로 돌아온다.
        private IEnumerator SolveIt(string picture)
        {
            OneShot problem = Play.Problem;
            if (problem.AsksSeat)
            {
                yield return WaitForStage(PlayStage.Seat);
                Assert.IsTrue(IsShown("SeatPrompt"), problem.Number + "번: 앉을 구멍을 누르라는 안내");
                yield return Sit(problem.AnswerSeat);
            }

            yield return WaitForStage(PlayStage.Aim);
            yield return AimTo(problem.AnswerX, problem.AnswerY);
            yield return Pull(problem.AnswerPower);
            string folder = Environment.GetEnvironmentVariable(MatchCaptureTests.DirVariable);
            if (picture != null && !string.IsNullOrEmpty(folder)) Phone.SavePng(Path.Combine(folder, "S6b_Solve_" + problem.Number + "_" + picture + ".png"));
            yield return LetGo(problem.AnswerPower);
            yield return WaitForStage(PlayStage.Over);
            Assert.IsTrue(Play.IsSolved, problem.Number + "번이 답으로 풀리지 않는다");
            yield return WaitUntil(() => GameObject.Find("ShelfBox") != null, "목록으로 돌아온다");
        }

        private static string Kind() => GameObject.Find("TodayKind").GetComponent<TMP_Text>().text;

        private static bool IsStamped(int day)
        {
            int place = day - UI.DayCalendar.FirstOf(Services.Get<DayClock>().Today);
            return GameObject.Find("DaySolved" + place).GetComponent<Image>().enabled;
        }
    }
}
#endif
