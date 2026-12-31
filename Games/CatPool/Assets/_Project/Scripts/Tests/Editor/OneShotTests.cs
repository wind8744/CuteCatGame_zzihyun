using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Data;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>한 수 서른여섯과 오늘의 한 수 364 (허브 §9): 정말 풀리고, 도장이 지금의 문제와 수치의 것이고, 비슷한 짝이 가까이 없다.</summary>
    public sealed class OneShotTests
    {
        private const string Hint = "수치나 규칙, 문제가 바뀌었다. Tools/PoolRunner/run.sh oneshots stamp 로 다시 잰다. 기준을 벗어나면 문제를 다시 굽는다 (허브 §9)";
        private static readonly PoolData s_data = new PoolData(PoolPaths.DataSources);

        private static string[] Names => s_data.NamesOf(PoolDataKind.OneShots);

        [Test]
        public void Lessons_StandBeforeTheSixHours()
        {
            var night = AssetDatabase.LoadAssetAtPath<NightAsset>(PoolPaths.Night);
            CollectionAssert.AreEquivalent(new[] { 9, 10, 11, 1, 2, 4 }, night.Lessons.Select(lesson => lesson.Hour));
            CollectionAssert.AreEquivalent(new[] { 1, 7, 13, 19, 25, 31 }, night.Lessons.Select(lesson => lesson.ToOneShot().Number));
            Assert.IsFalse(night.TryGetLesson(12, out _));
        }

        [Test]
        public void Stamp_IsOfTheseProblemsNumbersAndRules()
        {
            Assert.AreEqual(OneShotStamp.Read(PoolPaths.OneShotStamps).Print, OneShotStamp.PrintOf(s_data, s_data.AllOneShots()), Hint);
        }

        [Test]
        public void Stamp_OfEveryProblem_IsWithinTheLimits()
        {
            IReadOnlyDictionary<int, OneShotMeasure> measures = OneShotStamp.Read(PoolPaths.OneShotStamps).Measures;
            List<OneShot> problems = s_data.AllOneShots();
            CollectionAssert.AreEqual(problems.Select(problem => problem.Number), measures.Keys);
            CollectionAssert.IsEmpty(problems.SelectMany(problem => OneShotLimits.FindFaults(problem.Kind, problem.IsLesson, measures[problem.Number]).Select(fault => problem.Number + ": " + fault)));
            for (int first = 1; first <= OneShot.BookCount; first += OneShot.PerKind)
            {
                if (!OneShotLimits.AsksSeat(problems[first - 1].Kind)) continue;
                Assert.GreaterOrEqual(Enumerable.Range(first, OneShot.PerKind).Count(number => measures[number].Seats == 1) * 2, OneShot.PerKind, problems[first - 1].Kind + " 의 절반은 되는 자리가 하나다");
            }

            foreach (IGrouping<OneShotKind, OneShot> weekday in problems.Skip(OneShot.BookCount).GroupBy(problem => problem.Kind))
            {
                Assert.GreaterOrEqual(weekday.Count(problem => measures[problem.Number].Seats == 1) * 2, weekday.Count(), weekday.Key + " 의 요일도 절반은 하나다");
            }
        }

        [Test]
        public void Stamp_OfAChangedProblem_IsAnother()
        {
            // 도장이 늘 맞는 것은 아닌지 본다
            const string Line = "9 Mochi 0.2 Plain 1 0 4 1 0.62115 0.78369 0.643 0.5 0.363 0.704 0.677";
            string PrintOf(string line) => OneShotStamp.PrintOf(s_data, new[] { OneShotText.ParseLine(line, 1) });
            Assert.AreEqual(PrintOf(Line), PrintOf(Line));
            Assert.AreNotEqual(PrintOf(Line), PrintOf(Line.Replace("0.677", "0.678")));
            Assert.AreNotEqual(PrintOf(Line), PrintOf(Line.Replace("0.643", "0.644")));
        }

        /// <summary>앱이 여는 에셋에서 꺼낸 문제마다: 답과 그 이웃 여덟이 앱의 Sim 에서 풀리고, 눈으로 따라갈 수 있다.</summary>
        [Test]
        public void EveryProblem_FromTheAssets_IsSolvedByItsAnswer()
        {
            PoolTuning tuning = AssetDatabase.LoadAssetAtPath<PoolTuningAsset>(PoolPaths.PoolTuning).ToTuning();
            var faults = new List<int>();
            List<OneShot> problems = FromTheShelf(out OneShotShelfAsset shelf);
            foreach (OneShot problem in problems)
            {
                var check = new OneShotCheck(problem, tuning, shelf.ToTable(problem));
                if (!check.IsAnswerRobust() || !problem.IsSolvedBy(check.PlayAnswer())) faults.Add(problem.Number);
            }

            CollectionAssert.IsEmpty(faults);
            CollectionAssert.AreEqual(s_data.AllOneShots().Select(OneShotWriter.ToLine), problems.Select(OneShotWriter.ToLine), "에셋이 글과 다르다. 빌더를 돌린다");
        }

        [Test]
        public void NearProblems_AreNotAlike()
        {
            List<OneShot> problems = FromTheShelf(out OneShotShelfAsset shelf);
            int[] hits = problems.Select(problem => new OneShotCheck(problem, s_data.Tuning, shelf.ToTable(problem)).PlayAnswer().FirstHit).ToArray();
            bool AreAlike(int one, int other) => OneShotLimits.AreAlike(problems[one], hits[one], problems[other], hits[other]);
            var pairs = new List<string>();
            for (int i = 0; i < OneShot.BookCount; i++)
            {
                for (int j = i + 1; j < OneShot.BookCount && problems[j].Kind == problems[i].Kind; j++) if (AreAlike(i, j)) pairs.Add($"{i + 1}, {j + 1}");
            }

            // 한 해가 돌아 다시 월요일이 와도 이어서 본다
            for (int day = 0; day < OneShotDays.Count; day++)
            {
                for (int apart = 1; apart <= OneShotLimits.AlikeDays; apart++)
                {
                    int later = (day + apart) % OneShotDays.Count;
                    if (AreAlike(OneShot.BookCount + day, OneShot.BookCount + later)) pairs.Add($"날 {day}, {later}");
                }
            }

            CollectionAssert.IsEmpty(pairs);
            CollectionAssert.AllItemsAreUnique(problems.Select(problem => { string line = OneShotWriter.ToLine(problem); return line.Substring(line.IndexOf(problem.Table, StringComparison.Ordinal)); }));
        }

        [Test]
        public void Days_AskWhatTheirWeekdayAsks_ForAHundredYears()
        {
            var weekdays = new Dictionary<DayOfWeek, OneShotKind>
            {
                [DayOfWeek.Monday] = OneShotKind.Pot,
                [DayOfWeek.Tuesday] = OneShotKind.Catch,
                [DayOfWeek.Wednesday] = OneShotKind.CueBall,
                [DayOfWeek.Thursday] = OneShotKind.Sleeper,
                [DayOfWeek.Friday] = OneShotKind.Steal,
                [DayOfWeek.Saturday] = OneShotKind.Two,
                [DayOfWeek.Sunday] = OneShotKind.MouseHole,
            };
            var shelf = AssetDatabase.LoadAssetAtPath<OneShotShelfAsset>(PoolPaths.OneShotShelf);
            Assert.AreEqual(OneShotDays.Count, shelf.DayCount);
            var zero = new DateTime(2000, 1, 1);
            for (int day = -400; day < 36600; day++)
            {
                int index = OneShotDays.IndexOf(day);
                Assert.AreEqual(weekdays[zero.AddDays(day).DayOfWeek], OneShotDays.KindOf(index), day.ToString());
                Assert.AreEqual(index, OneShotDays.IndexOf(day + OneShotDays.Count));
            }

            OneShot today = shelf.OfDay(9861);
            Assert.AreEqual(weekdays[zero.AddDays(9861).DayOfWeek], today.Kind);
            Assert.AreEqual(OneShotDays.NumberOf(OneShotDays.IndexOf(9861)), today.Number);
            Assert.Throws<ArgumentOutOfRangeException>(() => OneShotDays.KindOf(OneShotDays.Count));
            foreach (int day in new[] { int.MinValue, int.MaxValue }) Assert.That(OneShotDays.IndexOf(day), Is.InRange(0, OneShotDays.Count - 1));
        }

        [Test]
        public void Pose_ThenTheAnswer_IsSolved([ValueSource(nameof(Names))] string name)
        {
            OneShot problem = s_data.OneShot(name);
            MatchPlay play = Posed(problem);
            var told = new List<PlayMomentKind>();
            play.Happened += moment => told.Add(moment.Kind);
            Answer(play, problem);
            RunUntil(play, () => play.Stage == PlayStage.Over);
            Assert.IsTrue(play.IsSolved);
            CollectionAssert.Contains(told, PlayMomentKind.Solved);
            for (int i = 0; i < 100; i++) play.Tick(0.05);
            Assert.AreEqual(PlayStage.Over, play.Stage, "푼 것은 다시 놓이지 않는다");
        }

        [Test]
        public void Pose_AfterAMiss_IsLaidAgainWhereISat_WithMyLine([ValueSource(nameof(Names))] string name)
        {
            OneShot problem = s_data.OneShot(name);
            MatchPlay play = Posed(problem);
            Assert.AreEqual(problem.AsksSeat ? PlayStage.Seat : PlayStage.Aim, play.Stage, "처음에는 자리부터 묻는다");
            if (problem.AsksSeat) Assert.IsTrue(play.Sit(problem.AnswerSeat));
            int seat = play.Match.SeatOf(MatchPlay.Me);
            ulong laid = play.Match.Fingerprint();
            for (int i = 0; i < 3; i++)
            {
                Miss(play);
                Assert.AreEqual(laid, play.Match.Fingerprint(), "처음과 같은 그림");
                Assert.AreEqual(seat, play.Match.SeatOf(MatchPlay.Me));
                Assert.AreEqual(0, play.Match.ScoreOf(MatchPlay.Me));
            }

            Assert.AreEqual(-1.0, play.AimY, 1e-9, "방금 친 선이 남아 있다");
            play.Pose(problem);
            Assert.AreEqual(problem.AsksSeat ? PlayStage.Seat : PlayStage.Aim, play.Stage, "다시 들어오면 처음부터다");
        }

        [Test]
        public void MoveSeat_BeforeTheShot_KeepsTheAimAndTheBalls()
        {
            OneShot problem = s_data.OneShot(Names.First(name => s_data.OneShot(name).AsksSeat));
            MatchPlay play = Posed(problem);
            Assert.IsFalse(play.MoveSeat(problem.AnswerSeat), "첫 자리는 앉아서 고른다");
            Assert.IsTrue(play.Sit(problem.Seat));
            Miss(play);
            play.Aim(0.6, 0.8);
            Assert.IsTrue(play.MoveSeat(problem.AnswerSeat));
            Assert.AreEqual(PlayStage.Aim, play.Stage);
            Assert.AreEqual(problem.AnswerSeat, play.Match.SeatOf(MatchPlay.Me));
            Assert.AreEqual(0.6, play.AimX, 1e-9);
            Assert.AreEqual(0.8, play.AimY, 1e-9);
            foreach (int pocket in new[] { problem.AnswerSeat, problem.RivalSeat, -1, play.Setup.Table.PocketCount }) Assert.IsFalse(play.MoveSeat(pocket), pocket.ToString());

            // 옮긴 자리에서 친 것이 풀이로 선다. 구르는 동안과 푼 뒤에는 못 옮긴다.
            play.Aim(problem.AnswerX, problem.AnswerY);
            play.Shoot(problem.AnswerPower);
            Assert.IsFalse(play.MoveSeat(problem.Seat));
            RunUntil(play, () => play.Stage == PlayStage.Over);
            Assert.IsTrue(play.IsSolved);
            Assert.IsFalse(play.MoveSeat(problem.Seat));
        }

        [Test]
        public void MissOf_SaysTheReasonOnlyWhenABallWentDown()
        {
            const int Directions = 24;
            var seen = new HashSet<OneShotMiss>();
            foreach (OneShot problem in s_data.NamesOf(PoolDataKind.OneShots).Select(s_data.OneShot).Concat(FromTheShelf(out _).Take(OneShot.BookCount)))
            {
                MatchSetup setup = problem.ToSetup(s_data.Tuning, s_data.Table(problem.Table));
                var match = new PoolMatch(setup);
                for (int i = 0; i < Directions; i++)
                {
                    double angle = 2.0 * Math.PI * i / Directions;
                    var shot = Shot.Toward(Math.Cos(angle), Math.Sin(angle), problem.AnswerPower * setup.Tuning.MaxSpeed);
                    bool isSolved = problem.IsSolvedBy(match, problem.Lay(problem.AnswerSeat, false), shot);
                    ShotOutcome outcome = match.LastShot;
                    OneShotMiss miss = problem.MissOf(outcome);
                    seen.Add(miss);
                    string where = problem.Number + " / " + i + " / " + miss;
                    if (isSolved || outcome.OwnPoints + outcome.RivalPoints == 0) Assert.AreEqual(OneShotMiss.None, miss, where);
                    else Assert.AreNotEqual(OneShotMiss.None, miss, where);
                    if (miss == OneShotMiss.RivalTook) Assert.Greater(outcome.RivalPoints, 0, where);
                    if (miss == OneShotMiss.CueLost) Assert.AreNotEqual(CueLoss.None, outcome.CueLoss, where);
                    if (miss == OneShotMiss.OneLeft) Assert.AreEqual(OneShotKind.Two, problem.Kind, where);
                }
            }

            CollectionAssert.AreEquivalent(Enum.GetValues(typeof(OneShotMiss)), seen);
        }

        [TestCase("number 1", "")]
        [TestCase("number 1", "number 0")]
        [TestCase("hour 9", "hour 아홉")]
        [TestCase("asks 0", "asks 2")]
        [TestCase("seat 1", "seat 4")]
        [TestCase("ball 0.704 0.677", "")]
        [TestCase("cue 0.5 0.363", "cue 0.5")]
        [TestCase("answer 1 0.62115 0.78369 0.643", "answer 1 0.62115 0.78369")]
        [TestCase("answer 1 0.62115 0.78369 0.643", "answer 1 0 0 0.6")]
        [TestCase("rival 4", "rivul 4")]
        public void Parse_UnusableText_Throws(string good, string bad)
        {
            const string Whole = "number 1\nhour 9\ncat Mochi\nreach 0.20\ntable Plain\nseat 1\nasks 0\nrival 4\ncue 0.5 0.363\nball 0.704 0.677\nanswer 1 0.62115 0.78369 0.643\n";
            Assert.AreEqual(1, OneShotText.Parse(Whole).Number);
            StringAssert.Contains(good, Whole);
            Assert.Throws<FormatException>(() => OneShotText.Parse(Whole.Replace(good, bad)));
        }

        [TestCase("")]
        [TestCase("9 Mochi 0.2 Plain 1 0 4 1 0.62115 0.78369 0.643 0.5 0.363")]
        [TestCase("9 Mochi 0.2 Plain 1 0 4 1 0.62115 0.78369 0.643 0.5 0.363 0.704")]
        [TestCase("9 Mochi 0.2 Plain 1 2 4 1 0.62115 0.78369 0.643 0.5 0.363 0.704 0.677")]
        [TestCase("9 Mochi 0.2 Plain 4 0 4 1 0.62115 0.78369 0.643 0.5 0.363 0.704 0.677")]
        public void ParseLine_UnusableText_Throws(string line)
        {
            Assert.Throws<FormatException>(() => OneShotText.ParseLine(line, OneShotDays.NumberOf(0)));
        }

        // 앱이 꺼내는 길 그대로: 서른여섯은 에셋에서, 오늘의 한 수는 날에서
        private static List<OneShot> FromTheShelf(out OneShotShelfAsset shelf)
        {
            const int FirstMonday = 2;
            shelf = AssetDatabase.LoadAssetAtPath<OneShotShelfAsset>(PoolPaths.OneShotShelf);
            List<OneShot> problems = shelf.Problems.Select(asset => asset.ToOneShot()).ToList();
            for (int day = 0; day < shelf.DayCount; day++) problems.Add(shelf.OfDay(FirstMonday + day));
            return problems;
        }

        private static MatchPlay Posed(OneShot problem)
        {
            MatchSetup setup = problem.ToSetup(s_data.Tuning, s_data.Table(problem.Table));
            var mind = new RivalMind(setup, Rival.Watching(problem.Cat, problem.Reach, problem.Table), s_data.Hand(PoolData.NormalHand), false);
            var play = new MatchPlay(setup, mind, AssetDatabase.LoadAssetAtPath<PoolFeelAsset>(PoolPaths.PoolFeel));
            play.Pose(problem);
            return play;
        }

        private static void Answer(MatchPlay play, OneShot problem)
        {
            if (problem.AsksSeat) Assert.IsTrue(play.Sit(problem.AnswerSeat));
            play.Aim(problem.AnswerX, problem.AnswerY);
            play.Shoot(problem.AnswerPower);
        }

        // 살살 아래로 친다. 못 풀고 다시 겨눌 때까지 간다.
        private static void Miss(MatchPlay play)
        {
            bool isMissed = false;
            void Hear(PlayMoment moment) => isMissed |= moment.Kind == PlayMomentKind.Unsolved;
            play.Happened += Hear;
            play.Aim(0.0, -1.0);
            play.Shoot(0.1);
            RunUntil(play, () => isMissed);
            RunUntil(play, () => play.Stage == PlayStage.Aim);
            play.Happened -= Hear;
        }

        private static void RunUntil(MatchPlay play, Func<bool> isDone)
        {
            for (int i = 0; i < 2000 && !isDone(); i++) play.Tick(0.05);
            Assert.IsTrue(isDone(), play.Stage + " 에서 멈췄다");
        }
    }
}
