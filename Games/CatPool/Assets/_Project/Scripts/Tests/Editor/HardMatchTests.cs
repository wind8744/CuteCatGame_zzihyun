using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>진심 판의 셈 (허브 §8.3): 별만 남기고 밤의 이김, 연패, 시각을 건드리지 않는다. 저장까지 거쳐 본다.</summary>
    public sealed class HardMatchTests
    {
        private static readonly Footprint[] s_none = Array.Empty<Footprint>();

        private SaveBed _bed;

        [SetUp]
        public void SetUp()
        {
            _bed = new SaveBed();

            // 9시는 이겼고 10시는 두고 왔고 11시에서 두 번 졌다: 이김, 넘김, 연패가 다 있는 밤
            _bed.Night.Finish(9, true, s_none);
            for (int i = 0; i < NightBook.LossesToSkip; i++) _bed.Night.Finish(10, false, s_none);
            Assert.IsTrue(_bed.Night.Skip());
            for (int i = 1; i < NightBook.LossesToSkip; i++) _bed.Night.Finish(11, false, s_none);
        }

        [TearDown]
        public void TearDown()
        {
            _bed.Dispose();
        }

        [Test]
        public void Finished_ChangesNothingButTheStar([Values(9, 10, 11, 12)] int hour, [Values] bool isWon)
        {
            string[] before = MarksWithoutStars();
            int now = _bed.Night.Now;
            Assert.AreEqual(11, now, "전제");

            FinishHard(hour, isWon);
            _bed.Open();

            CollectionAssert.AreEqual(before, MarksWithoutStars(), "보통 판으로 셈했다");
            Assert.AreEqual(now, _bed.Night.Now, "밤의 시각이 움직였다");
            Assert.IsFalse(_bed.Night.CanSkip, "진심에 지고 시각을 넘길 수 있게 됐다");
            Assert.IsFalse(_bed.Book.HasMoved);
            for (int i = 0; i < NightHours.Count; i++) Assert.AreEqual(isWon && NightHours.At(i) == hour, _bed.Night.MarkOf(NightHours.At(i)).IsHardWon);
        }

        [Test]
        public void Star_StaysAfterEverythingThatComesLater()
        {
            FinishHard(11, true);
            _bed.Night.Finish(11, false, s_none);
            AgreeOnTheStar("보통 판에 졌다");
            Assert.IsTrue(_bed.Night.Skip());
            AgreeOnTheStar("시각을 두고 왔다");
            _bed.Night.Finish(11, true, s_none);
            AgreeOnTheStar("보통 판을 이겼다");
            FinishHard(11, false);
            AgreeOnTheStar("진심에 졌다");
        }

        [Test]
        public void First_AfterAHardMatch_IsTheLoser([Values] bool isWon)
        {
            FinishHard(12, isWon);
            _bed.Open();
            int loser = isWon ? MatchPlay.Rival : MatchPlay.Me;
            Assert.AreEqual(loser, _bed.Night.First);
            Assert.AreEqual(loser, _bed.Night.FirstOf(12, true));
            Assert.AreEqual(loser, _bed.Night.FirstOf(9, false), "보통 9시는 여느 판과 같다");
            _bed.OpenMatch(12, 1);
            Assert.AreEqual(loser, _bed.Play.Match.Shooter);
        }

        /// <summary>진심의 9시만 늘 내가 먼저 친다. 그 뒤에 먼저 칠 편을 바꾸지는 않는다.</summary>
        [Test]
        public void First_InEarnestAtNine_IsAlwaysMe()
        {
            _bed.Night.Finish(9, true, s_none);
            Assert.AreEqual(MatchPlay.Rival, _bed.Night.First, "전제");
            for (int i = 0; i < NightHours.Count; i++)
            {
                int hour = NightHours.At(i);
                Assert.AreEqual(hour == 9 ? MatchPlay.Me : MatchPlay.Rival, _bed.Night.FirstOf(hour, true), hour + "시");
            }

            Assert.AreEqual(MatchPlay.Rival, _bed.Night.First);
        }

        [Test]
        public void Folded_CountsNoLoss()
        {
            string[] before = MarksWithoutStars();
            _bed.OpenMatch(11, 3, true);
            while (!_bed.Book.HasShot) _bed.Step();
            _bed.Keeper.Fold();
            CollectionAssert.AreEqual(before, MarksWithoutStars());
        }

        private void FinishHard(int hour, bool isWon)
        {
            for (ulong seed = 1; seed < 60; seed++)
            {
                // 바라던 대로 끝나지 않은 판은 없던 것으로 한다
                string night = _bed.Night.CaptureState();
                _bed.OpenMatch(hour, seed, true);
                _bed.PlayToTheEnd();
                if (_bed.Play.Match.Winner == MatchPlay.Me == isWon) return;
                _bed.Night.RestoreState(NightBook.Version, night);
            }

            Assert.Fail("그렇게 끝나는 판이 없다");
        }

        private string[] MarksWithoutStars()
        {
            IEnumerable<HourMark> marks = Enumerable.Range(0, NightHours.Count).Select(i => _bed.Night.MarkOf(NightHours.At(i)));
            return marks.Select(mark => mark.IsWon + " " + mark.IsSkipped + " " + mark.Losses).ToArray();
        }

        private void AgreeOnTheStar(string after)
        {
            _bed.Saves.Save();
            _bed.Open();
            Assert.IsTrue(_bed.Night.MarkOf(11).IsHardWon, after);
        }
    }
}
