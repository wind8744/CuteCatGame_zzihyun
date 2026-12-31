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
    /// <summary>판 앞의 수업 여섯 (허브 §9): 정말 풀리고, 떨리는 손으로도 되고, 아무렇게나 쳐서는 안 된다.</summary>
    public sealed class OneShotTests
    {
        private static readonly PoolData s_data = new PoolData(PoolPaths.DataSources);

        private static string[] Names => s_data.NamesOf(PoolDataKind.OneShots);

        [Test]
        public void Lessons_StandBeforeTheSixHours()
        {
            var night = AssetDatabase.LoadAssetAtPath<NightAsset>(PoolPaths.Night);
            CollectionAssert.AreEquivalent(new[] { 9, 10, 11, 1, 2, 4 }, night.Lessons.Select(lesson => lesson.Hour));
            CollectionAssert.AreEquivalent(Names.Select(name => s_data.OneShot(name).Number), night.Lessons.Select(lesson => lesson.ToOneShot().Number));
            foreach (OneShotAsset lesson in night.Lessons) Assert.That(lesson.ToOneShot().Number, Is.InRange(1, OneShotBook.ProblemCount));
            Assert.IsFalse(night.TryGetLesson(12, out _));
        }

        [Test]
        public void Answer_AndItsNeighbours_SolveIt([ValueSource(nameof(Names))] string name)
        {
            Assert.IsTrue(CheckOf(name).IsAnswerRobust());
        }

        [Test]
        public void KnownAnswer_WithAnOrdinaryHand_WorksMostOfTheTime([ValueSource(nameof(Names))] string name)
        {
            // 허브 §9: 답을 아는 보통 손이 70 % 를 넘긴다
            const double Least = 70.0;
            Assert.Greater(CheckOf(name).HandRate(), Least);
        }

        [Test]
        public void BlindShot_HardlyEverSolvesIt([ValueSource(nameof(Names))] string name)
        {
            const double Most = 2.0;
            Assert.Less(CheckOf(name).BlindRate(), Most);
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
        public void Pose_AfterAMiss_IsLaidAgainWithMyLine([ValueSource(nameof(Names))] string name)
        {
            OneShot problem = s_data.OneShot(name);
            MatchPlay play = Posed(problem);
            ulong laid = play.Match.Fingerprint();
            bool isMissed = false;
            play.Happened += moment => isMissed |= moment.Kind == PlayMomentKind.Unsolved;
            for (int i = 0; i < 3; i++)
            {
                isMissed = false;
                if (problem.AsksSeat) Assert.IsTrue(play.Sit(problem.Seat));
                play.Aim(0.0, -1.0);
                play.Shoot(0.1);
                RunUntil(play, () => isMissed);
                RunUntil(play, () => play.Stage == (problem.AsksSeat ? PlayStage.Seat : PlayStage.Aim));
                Assert.AreEqual(laid, play.Match.Fingerprint(), "처음과 같은 그림");
                Assert.AreEqual(0, play.Match.ScoreOf(MatchPlay.Me));
            }

            if (problem.AsksSeat) play.Sit(problem.Seat);
            Assert.AreEqual(-1.0, play.AimY, 1e-9, "방금 친 선이 남아 있다");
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

        private static OneShotCheck CheckOf(string name)
        {
            OneShot problem = s_data.OneShot(name);
            return new OneShotCheck(problem, s_data.Tuning, s_data.Table(problem.Table));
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

        private static void RunUntil(MatchPlay play, Func<bool> isDone)
        {
            for (int i = 0; i < 2000 && !isDone(); i++) play.Tick(0.05);
            Assert.IsTrue(isDone(), play.Stage + " 에서 멈췄다");
        }
    }
}
