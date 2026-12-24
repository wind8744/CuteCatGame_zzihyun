using NUnit.Framework;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Tests.Sim
{
    /// <summary>턴의 시작과 끝: 준비, 완주, 시간 끝, 후반이 결과가 정해지는 순간 끝나는 것, 승패 표 (허브 §4.2, §4.3).</summary>
    public sealed class TurnRulesTests
    {
        private const int Runner = World.RunnerIndex;
        private const int Blocker = 1;
        private const float Tolerance = 1e-4f;

        [Test]
        public void Prep_RunnerTiedAndBlockersMove_ClockWaits()
        {
            var bed = new SimBed(SimBed.OpenCourse());
            bed.Begin(1);
            float blockerX = bed.Cat(Blocker).X;
            bed.SetInput(Runner, 0f, 1f, true);
            bed.SetInput(Blocker, 1f, 0f, false);

            bed.Step(SimTuning.Ticks(bed.Tuning.PrepSeconds) - 1);

            Assert.AreEqual(TurnPhase.Prep, bed.World.Phase);
            Assert.AreEqual(bed.Tuning.RunnerStartY, bed.Runner.Y, Tolerance, "깃발 고양이는 출발선에 묶여 있다");
            Assert.AreEqual(CatState.Free, bed.Runner.State, "묶인 동안은 밀치기도 나가지 않는다");
            Assert.Greater(bed.Cat(Blocker).X, blockerX, "막는 쪽은 준비 동안 자리를 잡는다");
            Assert.AreEqual(0, bed.World.ClockTicks);

            bed.Step(1);
            Assert.AreEqual(TurnPhase.Run, bed.World.Phase);
            Assert.AreEqual(1, bed.Count(SimEventType.TurnStart));
        }

        [Test]
        public void Turn_RunnerCrossesFinishLine_RecordsFinishTicks()
        {
            var bed = new SimBed(SimBed.OpenCourse());
            bed.BeginRun(0);
            bed.Place(Runner, 0f, bed.World.Course.Length - 1f);
            bed.SetInput(Runner, 0f, 1f, false);

            bed.StepSeconds(1f);

            Assert.AreEqual(TurnPhase.Done, bed.World.Phase);
            Assert.IsTrue(bed.World.Record.Finished);
            Assert.AreEqual(bed.World.ClockTicks, bed.World.Record.Ticks);
            Assert.AreEqual(1, bed.Count(SimEventType.Finish));
            int ticks = bed.World.ClockTicks;
            bed.Step(10);
            Assert.AreEqual(ticks, bed.World.ClockTicks, "끝난 턴은 더 나아가지 않는다");
        }

        [Test]
        public void Turn_RunnerNeverArrives_EndsAtTimeLimitWithDistance()
        {
            var bed = new SimBed(SimBed.OpenCourse());
            bed.BeginRun(0);
            bed.Place(Runner, 0f, 18f);

            bed.StepSeconds(bed.Tuning.TimeLimit + 1f);

            Assert.AreEqual(TurnPhase.Done, bed.World.Phase);
            Assert.AreEqual(bed.World.LimitTicks, bed.World.ClockTicks);
            Assert.IsFalse(bed.World.Record.Finished);
            Assert.AreEqual(18f / bed.World.Course.Length, bed.World.Record.Progress, Tolerance, "기록은 가장 멀리 간 거리다");
            Assert.AreEqual(1, bed.Count(SimEventType.TimeUp));
        }

        [Test]
        public void Turn_RunnerKnockedBack_ProgressKeepsFarthestPoint()
        {
            var bed = new SimBed(SimBed.OpenCourse());
            bed.BeginRun(1);
            bed.Place(Runner, 0f, 20f);
            bed.Place(Blocker, 0f, 22f);
            bed.Step(1);

            bed.Tap(Blocker, 0f, -1f);
            bed.StepSeconds(1f);

            Assert.Less(bed.Runner.Y, 19f, "전제: 깃발 고양이가 밀려났다");
            Assert.AreEqual(20f / bed.World.Course.Length, bed.World.Progress, Tolerance);
        }

        [Test]
        public void SecondHalf_FirstFinished_EndsTheMomentClockReachesThatRecord()
        {
            const int firstTicks = 600;
            var bed = new SimBed(SimBed.OpenCourse());
            bed.BeginRun(0);
            var first = new TurnRecord(true, firstTicks, 1f);
            bed.World.SetChallenge(first);

            bed.StepSeconds(bed.Tuning.TimeLimit);

            Assert.AreEqual(TurnPhase.Done, bed.World.Phase);
            Assert.AreEqual(firstTicks, bed.World.ClockTicks, "전반 기록의 시각에 결과가 정해진다");
            Assert.AreEqual(1, bed.Count(SimEventType.Decided));
            Assert.IsTrue(MatchRules.FirstTeamWins(first, bed.World.Record, false));
        }

        [Test]
        public void SecondHalf_FirstFinished_RunnerArrivingEarlierWins()
        {
            const int firstTicks = 600;
            var bed = new SimBed(SimBed.OpenCourse());
            bed.BeginRun(0);
            var first = new TurnRecord(true, firstTicks, 1f);
            bed.World.SetChallenge(first);
            bed.Place(Runner, 0f, bed.World.Course.Length - 2f);
            bed.SetInput(Runner, 0f, 1f, false);

            bed.StepSeconds(bed.Tuning.TimeLimit);

            Assert.IsTrue(bed.World.Record.Finished);
            Assert.Less(bed.World.Record.Ticks, firstTicks);
            Assert.IsFalse(MatchRules.FirstTeamWins(first, bed.World.Record, false));
        }

        [Test]
        public void SecondHalf_FirstUnfinished_EndsTheMomentRecordLineIsCrossed()
        {
            const float firstProgress = 0.25f;
            var bed = new SimBed(SimBed.OpenCourse());
            bed.BeginRun(0);
            var first = new TurnRecord(false, bed.World.LimitTicks, firstProgress);
            bed.World.SetChallenge(first);
            bed.SetInput(Runner, 0f, 1f, false);

            bed.StepSeconds(bed.Tuning.TimeLimit);

            float lineY = firstProgress * bed.World.Course.Length;
            Assert.AreEqual(TurnPhase.Done, bed.World.Phase);
            Assert.Greater(bed.Runner.Y, lineY);
            Assert.Less(bed.Runner.Y, lineY + bed.Tuning.WalkSpeed * SimTuning.Dt * 2f, "선을 넘은 바로 그 틱에 끝난다");
            Assert.IsFalse(bed.World.Record.Finished);
            Assert.AreEqual(1, bed.Count(SimEventType.Decided));
            Assert.IsFalse(MatchRules.FirstTeamWins(first, bed.World.Record, true));
        }

        [Test]
        public void SecondHalf_FirstUnfinishedAndLineNotCrossed_FirstTeamWinsAtTimeLimit()
        {
            var bed = new SimBed(SimBed.OpenCourse());
            bed.BeginRun(0);
            var first = new TurnRecord(false, bed.World.LimitTicks, 0.5f);
            bed.World.SetChallenge(first);
            bed.Place(Runner, 0f, 10f);

            bed.StepSeconds(bed.Tuning.TimeLimit + 1f);

            Assert.AreEqual(bed.World.LimitTicks, bed.World.ClockTicks);
            Assert.AreEqual(1, bed.Count(SimEventType.TimeUp));
            Assert.IsTrue(MatchRules.FirstTeamWins(first, bed.World.Record, false));
        }

        // 승패 표: 완주가 미완주를 이기고, 빠른 쪽, 멀리 간 쪽 (허브 §4.3)
        [TestCase(true, 1500, 1f, false, 2700, 0.9f, true)]
        [TestCase(false, 2700, 0.9f, true, 2699, 1f, false)]
        [TestCase(true, 1500, 1f, true, 1501, 1f, true)]
        [TestCase(true, 1501, 1f, true, 1500, 1f, false)]
        [TestCase(false, 2700, 0.6f, false, 2700, 0.5f, true)]
        [TestCase(false, 2700, 0.5f, false, 2700, 0.6f, false)]
        public void MatchRules_DifferentRecords_BetterRecordWinsWhoeverTheChallengerIs(
            bool firstFinished, int firstTicks, float firstProgress,
            bool secondFinished, int secondTicks, float secondProgress, bool firstWins)
        {
            var first = new TurnRecord(firstFinished, firstTicks, firstProgress);
            var second = new TurnRecord(secondFinished, secondTicks, secondProgress);

            Assert.AreEqual(firstWins, MatchRules.FirstTeamWins(first, second, true));
            Assert.AreEqual(firstWins, MatchRules.FirstTeamWins(first, second, false));
            Assert.IsFalse(MatchRules.IsTie(first, second));
        }

        [TestCase(true, 1500, 1f)]
        [TestCase(false, 2700, 0.5f)]
        public void MatchRules_SameRecords_ChallengerWins(bool finished, int ticks, float progress)
        {
            var record = new TurnRecord(finished, ticks, progress);

            Assert.IsTrue(MatchRules.IsTie(record, record));
            Assert.IsTrue(MatchRules.FirstTeamWins(record, record, true), "도전자가 전반을 달렸으면 전반 팀이 이긴다");
            Assert.IsFalse(MatchRules.FirstTeamWins(record, record, false), "도전자가 후반을 달렸으면 후반 팀이 이긴다");
        }

        // 온라인에는 "도전자" 가 없다 (기기마다 자기가 플레이어다). 동률은 전반 팀이 이긴다: 어느 기기에서 물어도 같은 답이다 (M2 §3.7).
        [TestCase(true, 1500, 1f)]
        [TestCase(false, 2700, 0.5f)]
        public void MatchRules_Online_SameRecords_FirstTeamWins(bool finished, int ticks, float progress)
        {
            var record = new TurnRecord(finished, ticks, progress);

            Assert.IsTrue(MatchRules.FirstTeamWinsOnline(record, record));
        }

        [TestCase(true, 1500, 1f, false, 2700, 0.9f, true)]
        [TestCase(false, 2700, 0.9f, true, 2699, 1f, false)]
        [TestCase(true, 1500, 1f, true, 1501, 1f, true)]
        [TestCase(true, 1501, 1f, true, 1500, 1f, false)]
        [TestCase(false, 2700, 0.6f, false, 2700, 0.5f, true)]
        [TestCase(false, 2700, 0.5f, false, 2700, 0.6f, false)]
        public void MatchRules_Online_DifferentRecords_AgreeWithTheOfflineTable(
            bool firstFinished, int firstTicks, float firstProgress,
            bool secondFinished, int secondTicks, float secondProgress, bool firstWins)
        {
            var first = new TurnRecord(firstFinished, firstTicks, firstProgress);
            var second = new TurnRecord(secondFinished, secondTicks, secondProgress);

            Assert.AreEqual(firstWins, MatchRules.FirstTeamWinsOnline(first, second));
            Assert.AreEqual(MatchRules.FirstTeamWins(first, second, true), MatchRules.FirstTeamWinsOnline(first, second));
        }
    }
}
