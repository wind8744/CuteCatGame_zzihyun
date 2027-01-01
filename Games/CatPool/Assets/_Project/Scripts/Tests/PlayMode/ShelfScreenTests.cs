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
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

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
            yield return Press("Problem1");
            for (int number = 1; number <= OneShot.BookCount; number++)
            {
                Assert.AreEqual(number, Play.Problem.Number);
                Assert.AreEqual(TextOf(Table.Shelf.Problems[number - 1].LineKey), GameObject.Find("BoardLine").GetComponent<TMP_Text>().text);
                yield return SolveIt(number.ToString("00"), number < OneShot.BookCount ? "NextProblemButton" : "ListButton");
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
        public IEnumerator Wrong_IsLaidAgainWhereISat_AndHintsComeAtThreeAndSix()
        {
            Restart(true);
            yield return OpenShelf();
            yield return Press("Problem7");
            yield return WaitForStage(PlayStage.Seat);
            Assert.IsNull(GameObject.Find("HintSeat"));
            int elsewhere = OtherSeat();
            yield return Sit(elsewhere);
            yield return WaitForStage(PlayStage.Aim);
            ulong laid = Play.Match.Fingerprint();
            for (int tries = 1; tries <= 6; tries++)
            {
                yield return MissOnce();
                Assert.AreEqual(laid, Play.Match.Fingerprint(), "앉은 자리 그대로 다시 놓인다");
                Assert.AreEqual(tries, Services.Get<OneShotBook>().MarkOf(7).Tries);
                Assert.AreEqual(tries >= 3, GameObject.Find("HintSeat") != null, tries + "번 뒤의 자리");
                Assert.IsNull(GameObject.Find("HintDot0"), "다른 자리에서는 방향이 답이 아니다");
                Assert.AreEqual(tries == 1, IsShown("SeatStays"), "자리가 그대로라는 말은 한 번");
                Assert.AreEqual(tries == 3, IsShown("HintSeatLine"), tries + "번 뒤");
                Assert.AreEqual(tries == 6, IsShown("HintMoreLine"), tries + "번 뒤");
            }

            yield return Tap(SeatPixel(Play.Problem.AnswerSeat));
            yield return null;
            Assert.AreEqual(Play.Problem.AnswerSeat, Play.SeatOf(MatchPlay.Me));
            Assert.IsNotNull(GameObject.Find("HintDot0"), "여섯 번 뒤의 방향");
            Assert.IsTrue(IsShown("HintAimLine"));
            yield return WaitUntil(() => IsShown("BoardLine"), "묻는 줄로 돌아온다");

            // 껐다 켜도 못 푼 수가 남아 귀띔이 그대로다
            ColdStart(SystemLanguage.Korean, () => _now);
            yield return OpenShelf();
            yield return Press("Problem7");
            yield return WaitForStage(PlayStage.Seat);
            Assert.IsNotNull(GameObject.Find("HintSeat"));
            Assert.IsTrue(IsShown("HintMoreLine"));
            yield return Sit(Play.Problem.AnswerSeat);
            yield return WaitForStage(PlayStage.Aim);
            Assert.IsNotNull(GameObject.Find("HintDot0"));
            yield return Press("MenuButton");
            Assert.IsNotNull(GameObject.Find("ShelfBox"), "세 줄은 목록으로 돌아간다");
            Assert.IsNull(Play);
            yield return Press("ShelfBackButton");
            Assert.IsNotNull(GameObject.Find("Dial"), "목록에서 벽시계로");
        }

        /// <summary>빈 구멍을 톡 할 때만 옮긴다. 구멍에서 시작한 끌기, 오래 누르기, 공과 고양이를 톡 하기는 자리를 그대로 둔다.</summary>
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Tap_OnAnOpenHole_MovesMe_AndNothingElseDoes()
        {
            Restart(true);
            yield return OpenShelf();
            yield return Press("Problem8");
            yield return WaitForStage(PlayStage.Seat);
            yield return Sit(Play.Problem.AnswerSeat);
            yield return WaitForStage(PlayStage.Aim);
            int seat = Play.SeatOf(MatchPlay.Me);
            int holes = Play.Setup.Table.PocketCount;
            for (int hole = 0; hole < holes; hole++)
            {
                // 구멍에서 시작해 끈 손가락은 겨누는 것이다. 문턱을 갓 넘긴 짧은 것도 그렇다.
                foreach (float points in new[] { 12f, 60f })
                {
                    Vector2 way = (Layout.ToPixel(0.5, 0.8) - SeatPixel(hole)).normalized * (points * Layout.PixelsPerPoint);
                    yield return Touch(TouchPhase.Began, SeatPixel(hole));
                    yield return Touch(TouchPhase.Moved, SeatPixel(hole) + way);
                    yield return Touch(TouchPhase.Ended, SeatPixel(hole) + way);
                    Assert.AreEqual(seat, Play.SeatOf(MatchPlay.Me), hole + "번 구멍에서 " + points + " pt 를 끌었다");
                }

                float until = Time.unscaledTime + 0.7f;
                yield return Touch(TouchPhase.Began, SeatPixel(hole));
                while (Time.unscaledTime < until) yield return null;
                yield return Touch(TouchPhase.Ended, SeatPixel(hole));
                Assert.AreEqual(seat, Play.SeatOf(MatchPlay.Me), hole + "번 구멍을 오래 눌렀다");
            }

            yield return Tap(BallPixel(1));
            yield return Tap(SeatPixel(seat));
            yield return Tap(SeatPixel(Play.SeatOf(MatchPlay.Rival)));
            Assert.AreEqual(seat, Play.SeatOf(MatchPlay.Me));
            Assert.AreEqual(PlayStage.Aim, Play.Stage);
            for (int hole = 0; hole < holes; hole++)
            {
                if (hole == Play.SeatOf(MatchPlay.Rival) || hole == Play.SeatOf(MatchPlay.Me)) continue;
                double aimX = Play.AimX;
                double aimY = Play.AimY;
                yield return Tap(SeatPixel(hole));
                Assert.AreEqual(hole, Play.SeatOf(MatchPlay.Me));
                Assert.AreEqual((aimX, aimY), (Play.AimX, Play.AimY), "겨눔은 그대로다");
                Assert.AreEqual(PlayStage.Aim, Play.Stage);
            }

            Assert.AreEqual(0, Services.Get<OneShotBook>().MarkOf(8).Tries, "옮기는 것은 치는 것이 아니다");
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Tap_OnAHole_InAMatchOrAProblemWithoutASeat_ChangesNothing()
        {
            Restart(true);
            yield return OpenMatch(10, 5);
            yield return WaitForStage(PlayStage.Aim);
            yield return TapEveryHole();
            yield return Press("MenuButton");
            yield return Press("ShelfButton");
            yield return Press("Problem2");
            yield return WaitForStage(PlayStage.Aim);
            yield return TapEveryHole();

            IEnumerator TapEveryHole()
            {
                ulong before = Play.Match.Fingerprint();
                for (int hole = 0; hole < Play.Setup.Table.PocketCount; hole++) yield return Tap(SeatPixel(hole));
                Assert.AreEqual(before, Play.Match.Fingerprint());
            }
        }

        /// <summary>색 공이 떨어졌는데 못 풀었으면 까닭이 다음 샷까지 서 있다.</summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Miss_WithABallDown_SaysWhyUntilTheNextShot(
            [Values(OneShotMiss.CueLost, OneShotMiss.RivalTook, OneShotMiss.OneLeft)] OneShotMiss kind, [Values(SystemLanguage.Korean, SystemLanguage.English)] SystemLanguage language)
        {
            const int CueBallProblem = 19;
            const int StealProblem = 13;
            const int TwoProblem = 31;
            int number = kind == OneShotMiss.CueLost ? CueBallProblem : kind == OneShotMiss.RivalTook ? StealProblem : TwoProblem;
            string line = kind == OneShotMiss.CueLost ? "MissedCue" : kind == OneShotMiss.RivalTook ? "MissedRival" : "MissedOne";
            Begin("S7_Miss_" + kind, new Vector2Int(1170, 2532), language);
            FreshStart(language, () => _now);
            PassTheFirstRun();
            WinUntil(NightHours.None);
            yield return OpenShelf();
            yield return Press("Problem" + number);
            yield return WaitForStage(PlayStage.Seat);
            yield return Sit(Play.Problem.AnswerSeat);
            yield return WaitForStage(PlayStage.Aim);
            Shot shot = FindMiss(kind);
            Play.Aim(shot.DirectionX, shot.DirectionY);
            Table.Shoot(shot.Speed / Play.Setup.Tuning.MaxSpeed);
            yield return WaitForStage(PlayStage.Over);
            Assert.IsTrue(IsShown(line), "까닭");
            AgreeThatItFits(GameObject.Find(line).GetComponent<TMP_Text>());
            Save(string.Empty);
            float over = Time.time;
            yield return WaitForStage(PlayStage.Aim);
            Assert.Less(Time.time - over, 0.4f, "0.3 초 만에 다시 놓인다");
            Assert.IsTrue(IsShown(line), "다시 놓인 뒤에도 서 있다");
            yield return WaitUntil(() => IsShown("SeatStays"), "그다음에 자리의 말");
            yield return WaitUntil(() => IsShown(line), "까닭으로 돌아온다");
            yield return Wait(6f);
            Assert.IsTrue(IsShown(line), "다음 샷까지 있다");
            bool isPlainMissThere = kind == OneShotMiss.CueLost;
            if (isPlainMissThere) shot = FindMiss(OneShotMiss.None);
            Play.Aim(shot.DirectionX, shot.DirectionY);
            Table.Shoot(shot.Speed / Play.Setup.Tuning.MaxSpeed);
            yield return null;
            Assert.IsFalse(IsShown(line));
            Assert.IsTrue(IsShown("BoardLine"));

            // 찜과 둘의 문제는 아무렇게나 쳐도 어느 앞발이든 하나를 먹는다: 그냥 못 넣은 샷이 없다
            if (!isPlainMissThere) yield break;
            yield return WaitForStage(PlayStage.Over);
            yield return WaitForStage(PlayStage.Aim);
            Assert.IsFalse(IsShown("MissedCue") || IsShown("MissedRival") || IsShown("MissedOne"), "그냥 못 넣은 때는 말하지 않는다");
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Next_GoesToTheNextOpenUnsolved_AndIsNotThereWhenNothingIsLeft()
        {
            Restart(false);
            WinUntil(10);
            var book = Services.Get<OneShotBook>();
            foreach (int number in new[] { 1, 2, 3, 4, 5, 6, 8, 9, 10, 11 }) book.Solve(number);
            yield return OpenShelf();
            yield return Press("Problem12");
            yield return SolveIt(null, "NextProblemButton");
            Assert.AreEqual(7, Play.Problem.Number, "13번은 아직 잠겨 있다. 처음부터 다시 찾는다.");
            Assert.IsNull(GameObject.Find("SolvedBar"));
            yield return SolveIt(null, null);
            Assert.IsNull(GameObject.Find("NextProblemButton"), "열린 것을 다 풀었다");
            yield return Press("ListButton");
            Assert.IsNotNull(GameObject.Find("ShelfBox"));
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Today_Solved_SaysSo_AndCanBePlayedAgain()
        {
            Restart(false);
            yield return OpenShelf();
            Assert.AreEqual("오늘의 한 수", LabelOf("TodayTitle"));
            Assert.AreEqual("12월 31일에 열렸다.", LabelOf("TodayDate"));
            Assert.IsNotNull(GameObject.Find("TodayButtonText"));
            yield return Press("TodayButton");
            int number = Play.Problem.Number;
            yield return SolveIt(null);
            Assert.AreEqual("오늘 것은 풀었다.", LabelOf("TodayTitle"));
            Assert.IsNull(GameObject.Find("TodayButtonText"));
            Assert.AreEqual("다시 친다", LabelOf("TodayAgainText"));
            yield return Press("TodayButton");
            Assert.AreEqual(number, Play.Problem.Number);
        }

        /// <summary>지난날과 오늘은 날짜가 있고 앞날은 점이다. 안 푼 날에는 아무 표시도 붙지 않는다.</summary>
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Calendar_TellsPastTodayAndLater_WithoutColour()
        {
            Restart(false);
            int today = Services.Get<DayClock>().Today;
            Services.Get<OneShotBook>().SolveDay(today - 2);
            yield return OpenShelf();
            int first = UI.DayCalendar.FirstOf(today);
            for (int i = 0; i < UI.DayCalendar.Count; i++)
            {
                bool isLater = first + i > today;
                Assert.AreEqual(isLater ? string.Empty : UI.DayCalendar.DateOf(first + i).Day.ToString(), LabelOf("DayNumber" + i));
                Assert.AreEqual(isLater, GameObject.Find("Day" + i).GetComponent<Image>().enabled);
                Assert.AreEqual(first + i == today - 2, GameObject.Find("DaySolved" + i).GetComponent<Image>().enabled);
            }

            Assert.AreEqual(new DateTime(2026, 12, 31), UI.DayCalendar.DateOf(today));
            Assert.AreEqual(GameObject.Find("DayNumber" + (today - first)).transform.position, GameObject.Find("Today").transform.position);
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
                for (int i = 1; i <= OneShot.PerKind; i++) Assert.AreEqual(isOpen, GameObject.Find("Problem" + (kind * OneShot.PerKind + i)).GetComponent<UI.ShelfCell>().IsOpen);
            }

            yield return Press("Problem19");
            Assert.IsNull(Play, "안 열린 문제는 열리지 않는다");
            Assert.AreEqual("1시에 닿으면 열린다. 지금은 11시다.", LabelOf("WhyLocked"));
            Assert.IsNull(GameObject.Find("Lock3"));
            Assert.IsNull(GameObject.Find("Kind3"));
            yield return Press("Problem31");
            Assert.AreEqual("4시에 닿으면 열린다. 지금은 11시다.", LabelOf("WhyLocked"));
            Assert.IsNotNull(GameObject.Find("Lock3"));
            Assert.IsNull(GameObject.Find("Lock5"));
            yield return Press("Problem7");
            Assert.AreEqual(7, Play.Problem.Number);
            yield return Press("MenuButton");
            Assert.IsNull(GameObject.Find("WhyLocked"), "다시 펴면 처음의 줄이다");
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
            yield return Press("Problem25");
            Look("03_Shelf_Why");
            yield return LookAtHintsAndTheEnd();
            WinUntil(NightHours.None);
            yield return Press("ShelfBackButton");
            for (int number = 1; number <= OneShot.BookCount; number++) book.Solve(number);
            yield return Press("ShelfButton");
            for (int i = 0; i < OneShotDays.DaysPerWeek; i++, _now += DaySeconds)
            {
                yield return null;
                yield return null;
                Look("04_Shelf_Day" + i);
                book.SolveDay(Services.Get<DayClock>().Today);
                Object.FindAnyObjectByType<UI.ShelfPanel>().Open();
                yield return null;
                Look("04_Shelf_Day" + i + "_Solved");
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

        // 7번을 다른 자리에서 여섯 번 틀리고, 옮겨 앉아 푼다
        private IEnumerator LookAtHintsAndTheEnd()
        {
            yield return Press("Problem7");
            yield return WaitForStage(PlayStage.Seat);
            yield return Sit(OtherSeat());
            yield return WaitForStage(PlayStage.Aim);
            for (int tries = 1; tries <= 6; tries++)
            {
                yield return MissOnce();
                yield return Wait(0.4f);
                if (tries == 1 || tries == 3 || tries == 6) Look("07_Hint" + tries);
            }

            yield return Tap(SeatPixel(Play.Problem.AnswerSeat));
            yield return Wait(0.4f);
            Look("07_Hint_Aim");
            yield return AimTo(Play.Problem.AnswerX, Play.Problem.AnswerY);
            yield return Pull(Play.Problem.AnswerPower);
            yield return LetGo(Play.Problem.AnswerPower);
            yield return WaitUntil(() => GameObject.Find("SolvedBar") != null, "푼 뒤의 단추");
            yield return Wait(0.4f);
            Look("07_Solved");
            yield return Press("ListButton");
        }

        private int OtherSeat()
        {
            for (int hole = 0; hole < Play.Setup.Table.PocketCount; hole++)
            {
                if (Play.Match.CanSit(hole) && hole != Play.Problem.AnswerSeat && hole != Play.Problem.Seat) return hole;
            }

            throw new InvalidOperationException("다른 자리가 없다");
        }

        // 답의 반대쪽으로 살살. 색 공은 가만히 있다.
        private IEnumerator MissOnce()
        {
            Play.Aim(-Play.Problem.AnswerX, -Play.Problem.AnswerY);
            yield return Pull(0.12);
            yield return LetGo(0.12);
            yield return WaitForStage(PlayStage.Over);
            float over = Time.time;
            yield return WaitForStage(PlayStage.Aim);
            Assert.Less(Time.time - over, 0.4f, "0.3 초 만에 다시 놓인다");
        }

        private IEnumerator Tap(Vector2 pixel)
        {
            yield return Touch(TouchPhase.Began, pixel);
            yield return Touch(TouchPhase.Ended, pixel);
        }

        // 지금 앉은 자리에서 그 까닭으로 못 푸는 샷 하나
        private Shot FindMiss(OneShotMiss kind)
        {
            var match = new PoolMatch(Play.Setup);
            MatchState laid = Play.Problem.Lay(Play.SeatOf(MatchPlay.Me), false);
            for (double power = 0.2; power <= 1.0; power += 0.2)
            {
                for (int degrees = 0; degrees < 360; degrees++)
                {
                    Shot shot = Shot.Toward(Math.Cos(degrees * Mathf.Deg2Rad), Math.Sin(degrees * Mathf.Deg2Rad), power * Play.Setup.Tuning.MaxSpeed);
                    Assert.IsTrue(match.TryRestore(laid) && match.Shoot(shot));
                    if (Play.Problem.MissOf(match.LastShot) == kind && !Play.Problem.IsSolvedBy(match.LastShot)) return shot;
                }
            }

            throw new InvalidOperationException("그렇게 못 푸는 샷이 없다: " + kind);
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

        // 답대로 앉고 겨누고 당긴다. 목록의 문제면 푼 뒤에 그 단추를 누르고, 오늘의 한 수면 저절로 목록으로 돌아온다.
        private IEnumerator SolveIt(string picture, string after = "ListButton")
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
            if (picture != null && !string.IsNullOrEmpty(folder))
            {
                Phone.SavePng(Path.Combine(folder, "S6b_Solve_" + problem.Number + "_" + picture + ".png"));

                // 치는 고양이만 잘라 모아 볼 때 쓰는 자리 (왼아래에서 잰 픽셀)
                Vector2 cat = GameObject.Find("CueCat0").GetComponent<SpriteRenderer>().bounds.center;
                TestContext.WriteLine("CUECAT " + problem.Number + " " + Layout.ToPixel(cat.x, cat.y).ToString("F0"));
            }

            yield return LetGo(problem.AnswerPower);
            yield return WaitForStage(PlayStage.Over);
            Assert.IsTrue(Play.IsSolved, problem.Number + "번이 답으로 풀리지 않는다");
            yield return WaitUntil(() => GameObject.Find("ShelfBox") != null || GameObject.Find("SolvedBar") != null, "푼 뒤의 단추나 목록");
            if (GameObject.Find("SolvedBar") != null && after != null) yield return Press(after);
        }

        private static string Kind() => LabelOf("TodayKind");

        private static string LabelOf(string name) => GameObject.Find(name).GetComponent<TMP_Text>().text;

        private static bool IsStamped(int day)
        {
            int place = day - UI.DayCalendar.FirstOf(Services.Get<DayClock>().Today);
            return GameObject.Find("DaySolved" + place).GetComponent<Image>().enabled;
        }

        /// <summary>자리를 묻지 않는 넣기 문제는 자리의 고리로 도울 것이 없다. 세 번째에 겨눌 점이 나온다.</summary>
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator PotProblem_Wrong_ShowsWhereToAimAtThree()
        {
            Restart(true);
            yield return OpenShelf();
            yield return Press("Problem2");
            yield return WaitForStage(PlayStage.Aim);
            Assert.IsFalse(Play.Problem.AsksSeat, "전제");
            for (int tries = 1; tries <= 4; tries++)
            {
                yield return MissOnce();
                Assert.AreEqual(tries >= 3, GameObject.Find("HintDot0") != null, tries + "번 뒤의 점");
                Assert.AreEqual(tries == 3, IsShown("HintAimLine"), tries + "번 뒤의 말");
                Assert.IsNull(GameObject.Find("HintSeat"));
                Assert.IsFalse(IsShown("HintSeatLine") || IsShown("HintMoreLine"));
            }
        }
    }
}
#endif
