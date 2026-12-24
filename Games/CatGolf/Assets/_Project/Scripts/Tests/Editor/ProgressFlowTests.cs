using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Progress;

namespace CatGames.CatGolf.Tests.Editor
{
    /// <summary>게임이 도는 차례 (허브 §9.1) 와 홀을 끝낼 때의 소식, 오늘의 홀의 날 (허브 §9.2). 껐다 켠 것은 저장 파일을 다시 읽는 것이다.</summary>
    public sealed class ProgressFlowTests
    {
        private const long Hour = 3600L;
        private const long Day = 24L * Hour;

        private ProgressBed _bed;

        private GameFlow Flow => _bed.Flow;

        [SetUp]
        public void SetUp()
        {
            _bed = new ProgressBed();
        }

        [TearDown]
        public void TearDown()
        {
            _bed.Dispose();
        }

        [Test]
        public void WholeGame_GoesThroughEveryStoryAndTheEndingOnce()
        {
            var steps = new List<string>();
            Flow.Continue();
            while (Flow.Step != FlowStep.Title)
            {
                switch (Flow.Step)
                {
                    case FlowStep.Story:
                        steps.Add(Flow.Story + "→" + Flow.HoleNumber);
                        Flow.EndStory();
                        break;
                    case FlowStep.Ending:
                        steps.Add("엔딩");
                        CollectionAssert.AreEqual(new[] { BallKind.Golf }, Flow.EndEnding().Balls);
                        break;
                    default:
                        if (ProgressRules.IsCourseEnd(Flow.HoleNumber)) steps.Add(Flow.HoleNumber.ToString());
                        _bed.Finish(2);
                        Flow.Next();
                        break;
                }
            }

            CollectionAssert.AreEqual(
                new[] { "Start→1", "9", "AfterLiving→10", "18", "AfterBackyard→19", "27", "AfterAlley→28", "36", "엔딩" }, steps);
            Assert.IsTrue(_bed.Course.IsEndingSeen);

            // 다 한 뒤에는 마지막 홀을 다시 하고, 엔딩 없이 타이틀로 온다
            Flow.Continue();
            Assert.AreEqual(FlowStep.Hole, Flow.Step);
            Assert.AreEqual(HoleNumbers.Last, Flow.HoleNumber);
            _bed.Finish(2);
            Flow.Next();
            Assert.AreEqual(FlowStep.Title, Flow.Step);
        }

        [Test]
        public void EveryHole_RelaunchedOrPlayedThrough_SavesTheSameText()
        {
            string through = PlayAll(false);
            string relaunched = PlayAll(true);

            Assert.AreEqual(through, relaunched);
        }

        [Test]
        public void Relaunch_InTheMiddleOfAHole_StartsThatHoleAgain()
        {
            _bed.FinishThrough(4, 2);
            Flow.Next();
            Assert.AreEqual(5, Flow.HoleNumber);
            Flow.CountTap(1);
            _bed.Saves.Save();

            _bed.Open();
            Assert.AreEqual(5, Flow.ResumeHole);
            Flow.Continue();
            Assert.AreEqual(5, Flow.HoleNumber);
            Assert.AreEqual(FlowStep.Hole, Flow.Step);
        }

        [Test]
        public void Relaunch_RightAfterHoling_GoesToTheNextHole()
        {
            _bed.FinishThrough(3, 2);
            _bed.Open();
            Assert.AreEqual(4, Flow.ResumeHole);

            _bed.FinishThrough(9, 2);
            _bed.Open();
            Flow.Continue();
            Assert.AreEqual(FlowStep.Story, Flow.Step, "코스의 끝에서 껐으면 그림부터다");
            Assert.AreEqual(StoryPage.AfterLiving, Flow.Story);
        }

        [Test]
        public void Relaunch_BeforeTheEnding_ShowsItAgain()
        {
            _bed.FinishThrough(HoleNumbers.Last, 2);
            Flow.Next();
            Assert.AreEqual(FlowStep.Ending, Flow.Step);

            _bed.Open();
            Flow.Continue();
            Assert.AreEqual(FlowStep.Ending, Flow.Step);
            Flow.EndEnding();
            _bed.Open();
            Assert.IsTrue(_bed.Course.IsEndingSeen);
            Assert.IsTrue(_bed.Course.Owns(BallKind.Golf));
        }

        [Test]
        public void Pick_OnlyOpenHoles_AndResumesThere()
        {
            _bed.FinishThrough(12, 2);
            Flow.GoToTitle();
            Assert.IsFalse(Flow.TryPick(14));
            Assert.AreEqual(FlowStep.Title, Flow.Step);

            Assert.IsTrue(Flow.TryPick(9));
            _bed.Finish(1);
            Flow.Next();
            Assert.AreEqual(FlowStep.Hole, Flow.Step, "이미 지난 코스의 그림은 다시 보이지 않는다");
            Assert.AreEqual(10, Flow.HoleNumber);
            Assert.AreEqual(10, Flow.ResumeHole, "다시 하던 홀에서 잇는다");
        }

        [Test]
        public void Next_BeforeTheHoleIsDone_StaysThere()
        {
            Flow.GoTo(3);
            Flow.Next();
            Assert.AreEqual(FlowStep.Hole, Flow.Step);
            Assert.AreEqual(3, Flow.HoleNumber);
        }

        [Test]
        public void Skip_OpensTheNextAndLeavesNoStamp()
        {
            Flow.GoTo(1);
            Assert.IsFalse(Flow.CanSkip(7));
            Assert.Throws<InvalidOperationException>(() => Flow.Skip(7));
            HoleNews news = Flow.Skip(8);
            Flow.Next();

            Assert.AreEqual(2, Flow.HoleNumber);
            Assert.AreEqual(0, news.Stamps.Count);
            Assert.AreEqual(0, news.Article);
            _bed.Open();
            Assert.AreEqual(2, Flow.ResumeHole);
            Assert.IsTrue(_bed.Course.MarkOf(1).IsSkipped);
            Assert.IsFalse(_bed.Rules.Has(1), "조문은 넣어야 얻는다");
        }

        [Test]
        public void News_TellsOnlyWhatIsNew()
        {
            Flow.GoTo(1);
            Flow.CountSplash();
            HoleNews first = _bed.Finish(2);
            Assert.IsTrue(first.IsFirstTime && first.IsNewBest);
            CollectionAssert.AreEqual(new[] { StampKind.In, StampKind.Par }, first.Stamps);
            Assert.AreEqual(1, first.Article);
            CollectionAssert.AreEqual(new[] { RuleExtra.FirstSplash }, first.Extras);

            HoleNews worse = _bed.Finish(9);
            Assert.IsFalse(worse.IsFirstTime || worse.IsNewBest);
            Assert.AreEqual(0, worse.Stamps.Count);
            Assert.AreEqual(0, worse.Article);
            CollectionAssert.AreEqual(new[] { RuleExtra.EighthStroke }, worse.Extras);

            HoleNews ace = _bed.Finish(1);
            Assert.IsTrue(ace.IsNewBest && !ace.IsFirstTime);
            CollectionAssert.AreEqual(new[] { StampKind.Trick }, ace.Stamps);
            Assert.AreEqual(0, ace.Extras.Count);
        }

        [Test]
        public void News_TellsTheCourseTheDailyAndTheBalls()
        {
            List<HoleNews> news = _bed.FinishThrough(HoleNumbers.Last, 1);

            for (int i = 0; i < news.Count; i++)
            {
                int number = i + 1;
                Assert.AreEqual(ProgressRules.IsCourseEnd(number) ? HoleNumbers.CourseOf(number) : HoleNews.NoCourse, news[i].FinishedCourse, "홀 " + number);
                Assert.AreEqual(number == HoleNumbers.CourseLength, news[i].OpensDaily, "홀 " + number);
            }

            BallKind[] balls = news.SelectMany(one => one.Balls).ToArray();
            CollectionAssert.AllItemsAreUnique(balls);
            Assert.AreEqual(10, balls.Length, "방울공은 처음부터, 골프공은 엔딩이다");
            CollectionAssert.Contains(news[HoleNumbers.Last - 1].Balls, BallKind.Moon);
            CollectionAssert.AreEqual(new[] { RuleExtra.EveryStamp }, news[HoleNumbers.Last - 1].Extras);
        }

        [Test]
        public void Article_LostWithItsSection_ComesBackWhenTheHoleIsHoledAgain()
        {
            _bed.FinishThrough(2, 2);
            _bed.Rules.RestoreState(Rulebook.Version, "{\"_articles\":[],\"_extras\":[],\"_tap\":0,\"_pounce\":0}");
            Flow.GoTo(2);
            Assert.AreEqual(2, _bed.Finish(5).Article);
        }

        [Test]
        public void Ball_NotYetOwned_CannotBeChosen()
        {
            Assert.IsFalse(_bed.Balls.ChooseBall(BallKind.Moon));
            _bed.FinishThrough(9, 2);
            Assert.IsTrue(_bed.Balls.ChooseBall(BallKind.PingPong));
            _bed.Open();
            Assert.AreEqual(BallKind.PingPong, _bed.Balls.Ball);
        }

        [Test]
        public void Daily_IsClosedUntilTheLivingRoomIsDone_AndLeavesTheCourseAlone()
        {
            Assert.IsFalse(Flow.TryStartDaily());
            _bed.FinishThrough(9, 2);
            string course = _bed.Course.CaptureState();
            string ghosts = _bed.Ghosts.CaptureState();
            Flow.GoToTitle();
            Assert.IsTrue(Flow.TryStartDaily());
            Assert.IsTrue(Flow.IsDaily);
            Assert.IsFalse(Flow.CanSkip(20), "오늘의 홀은 넘어갈 것이 없다");

            HoleNews news = _bed.Finish(3);
            CollectionAssert.AreEqual(new[] { RuleExtra.FirstDaily }, news.Extras);
            Assert.AreEqual(0, news.Stamps.Count);
            Flow.Next();
            Assert.AreEqual(FlowStep.Title, Flow.Step);
            Assert.IsFalse(Flow.IsDaily);
            Assert.AreEqual(course, _bed.Course.CaptureState());
            Assert.AreEqual(ghosts, _bed.Ghosts.CaptureState());
            Assert.AreEqual(10, Flow.ResumeHole, "이어 하기는 본 홀이다");
        }

        [Test]
        public void Daily_CountsTheTriesUntilTheFirstTimeIn_AndKeepsTheFewestStrokes()
        {
            StartDaily();
            Flow.CountTap(1);
            Flow.CountTap(2);
            Flow.CountTap(1);
            _bed.Finish(4);
            _bed.Finish(2);
            _bed.Finish(6);
            _bed.Open();

            DailyMark mark = MarkOf(_bed.Clock.Today);
            Assert.AreEqual(3, mark.Tries, "두 번 되돌리고 세 번째 판에 넣었다");
            Assert.AreEqual(2, mark.BestStrokes);
        }

        [Test]
        public void Daily_PastMidnight_BelongsToTheDayItStarted()
        {
            _bed.Now = At(2026, 12, 31, 23, 59);
            StartDaily();
            int started = Flow.DailyDay;
            _bed.Now += 10L * 60L;
            _bed.Finish(3);
            Assert.AreEqual(started, Flow.DailyDay);
            _bed.Finish(2);

            Assert.AreEqual(2, MarkOf(started).BestStrokes);
            Assert.IsFalse(_bed.Diary.TryGet(started + 1, out _));
            Flow.GoToTitle();
            Flow.TryStartDaily();
            Assert.AreEqual(started + 1, Flow.DailyDay, "나갔다 다시 들어가면 새해의 홀이다");
            Assert.AreEqual(DailyCalendar.DayOf(new DateTime(2027, 1, 1)), Flow.DailyDay);
        }

        [Test]
        public void Daily_ClockMovedBack_KeepsEveryRecord()
        {
            StartDaily();
            var days = new List<int>();
            for (int i = 0; i < DailyDiary.CalendarDays; i++)
            {
                Flow.TryStartDaily();
                days.Add(Flow.DailyDay);
                _bed.Finish(3);
                _bed.Now += Day;
            }

            _bed.Now -= 40L * Day;
            _bed.Open();
            Flow.TryStartDaily();
            _bed.Finish(2);
            _bed.Open();
            foreach (int day in days) Assert.AreEqual(3, MarkOf(day).BestStrokes);
            Assert.AreEqual(2, MarkOf(_bed.Clock.Today).BestStrokes);
        }

        [Test]
        public void Daily_AnotherTimeZone_IsTheDateOnThePhone()
        {
            _bed.Now = At(2026, 6, 1, 20, 0);
            StartDaily();
            int greenwich = Flow.DailyDay;
            _bed.Finish(3);
            Flow.GoToTitle();

            _bed.Zone = TimeZoneInfo.CreateCustomTimeZone("Test+9", TimeSpan.FromHours(9), "Test+9", "Test+9");
            Flow.TryStartDaily();
            Assert.AreEqual(greenwich + 1, Flow.DailyDay);
            _bed.Finish(4);
            Flow.GoToTitle();

            // 서쪽으로 돌아오면 아까 한 날이다. 기록은 그대로 있다.
            _bed.Zone = TimeZoneInfo.Utc;
            Flow.TryStartDaily();
            Assert.AreEqual(greenwich, Flow.DailyDay);
            Assert.AreEqual(3, MarkOf(greenwich).BestStrokes);
            Assert.AreEqual(4, MarkOf(greenwich + 1).BestStrokes);
        }

        [Test]
        public void Diary_WithDaysFromAWrongClock_KeepsTheCalendarAroundToday()
        {
            int today = _bed.Clock.Today;
            for (int i = 0; i < DailyDiary.MaxDays; i++) _bed.Diary.Offer(today + 5000 + i, 2);
            for (int i = 0; i < DailyDiary.CalendarDays; i++) _bed.Diary.Offer(today + i, 3);
            _bed.Saves.Save();
            _bed.Open();

            for (int i = 0; i < DailyDiary.CalendarDays; i++) Assert.AreEqual(3, MarkOf(today + i).BestStrokes, "앞날로 적힌 것이 오늘의 발자국을 밀어냈다");
        }

        [Test]
        public void Ending_Replayed_OnlyAfterItWasSeen_AndGivesNothingNew()
        {
            Assert.IsFalse(Flow.TryReplayEnding());
            _bed.FinishThrough(HoleNumbers.Last, 2);
            Assert.IsFalse(Flow.TryReplayEnding(), "아직 보지 않은 엔딩을 규칙서가 먼저 보여 주면 안 된다");
            Flow.Next();
            Flow.EndEnding();
            Assert.AreEqual(HoleNumbers.Last, Flow.ResumeHole);

            Assert.IsTrue(Flow.TryReplayEnding());
            Assert.AreEqual(FlowStep.Ending, Flow.Step);
            Assert.AreEqual(0, Flow.EndEnding().Balls.Count, "골프공은 한 번만 얻는다");
            Assert.AreEqual(FlowStep.Title, Flow.Step);
            Assert.AreEqual(HoleNumbers.Last, Flow.ResumeHole, "다시 본 것은 이어 하기를 바꾸지 않는다");
        }

        [Test]
        public void Arrival_TellsTheTitleOnce_WhereThePlayerCameFrom()
        {
            StartDaily();
            Flow.GoToTitle();
            Assert.IsFalse(Flow.TakeArrival().IsFromDaily, "넣지 않고 나왔으면 발자국도 없다");

            _bed.Now = At(2026, 12, 31, 23, 59);
            Flow.TryStartDaily();
            int started = Flow.DailyDay;
            _bed.Now += 10L * 60L;
            _bed.Finish(3);
            Flow.Next();
            TitleArrival daily = Flow.TakeArrival();
            Assert.IsTrue(daily.IsFromDaily);
            Assert.AreEqual(started, daily.Day, "자정을 넘겨도 시작한 날의 칸이다");
            Assert.IsFalse(Flow.TakeArrival().IsFromDaily, "한 번 읽으면 지운다");

            _bed.FinishThrough(HoleNumbers.Last, 2);
            Flow.Next();
            Flow.EndEnding();
            TitleArrival ending = Flow.TakeArrival();
            Assert.IsFalse(ending.IsFromDaily);
            CollectionAssert.AreEqual(new[] { BallKind.Golf }, ending.EndingNews.Balls);
            Assert.IsNull(Flow.TakeArrival().EndingNews);
        }

        private static long At(int year, int month, int day, int hour, int minute)
        {
            return new DateTimeOffset(year, month, day, hour, minute, 0, TimeSpan.Zero).ToUnixTimeSeconds();
        }

        private void StartDaily()
        {
            _bed.FinishThrough(HoleNumbers.CourseLength, 2);
            Flow.GoToTitle();
            Assert.IsTrue(Flow.TryStartDaily());
        }

        private DailyMark MarkOf(int day)
        {
            Assert.IsTrue(_bed.Diary.TryGet(day, out DailyMark mark), "그날의 기록이 없다");
            return mark;
        }

        // 정해진 타수로 끝까지. 켜 둔 것과 홀마다 껐다 켠 것의 시각은 같게 흐른다.
        private string PlayAll(bool relaunches)
        {
            _bed.Dispose();
            _bed = new ProgressBed();
            Flow.Continue();
            while (Flow.Step != FlowStep.Title)
            {
                _bed.Now += 60L;
                if (Flow.Step == FlowStep.Story)
                {
                    Flow.EndStory();
                    continue;
                }

                if (Flow.Step == FlowStep.Ending)
                {
                    Flow.EndEnding();
                    break;
                }

                int strokes = 1 + Flow.HoleNumber * 7 % 10;
                if (strokes >= 9) Flow.Skip(strokes);
                else _bed.Finish(strokes);
                if (relaunches)
                {
                    _bed.Open();
                    Flow.Continue();
                }
                else
                {
                    Flow.Next();
                }
            }

            _bed.Open();
            Assert.IsTrue(_bed.Course.IsEndingSeen);
            return _bed.ReadMain();
        }
    }
}
