using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Progress;

namespace CatGames.CatGolf.Tests.Editor
{
    /// <summary>진행의 규칙과 공 열둘을 얻는 표 (허브 §6.5, §9, §9.2): 저장도 화면도 없이 홀의 기록만으로 셈한다.</summary>
    public sealed class ProgressRulesTests
    {
        private static BallKind[] Rewards => new[]
        {
            BallKind.Yarn, BallKind.PingPong, BallKind.Walnut, BallKind.Tomato, BallKind.Foil,
            BallKind.Mouse, BallKind.BottleCap, BallKind.Acorn, BallKind.Snowball,
        };

        [Test]
        public void Holes_OpenInOrder_ByHolingOrSkipping()
        {
            var marks = new HoleMark[ProgressRules.HoleCount];
            Assert.AreEqual(1, OpenHoles(marks));
            marks[0] = marks[0].With(new HoleResult(1, 2, 9));
            Assert.AreEqual(2, OpenHoles(marks), "도장이 하나뿐이어도 다음이 열린다");
            marks[1] = marks[1].WithSkip();
            Assert.AreEqual(3, OpenHoles(marks), "넘어가도 다음이 열린다");
            Assert.IsFalse(ProgressRules.IsOpen(marks, 0));
            Assert.IsFalse(ProgressRules.IsOpen(marks, HoleNumbers.Last + 1));
        }

        [Test]
        public void Skip_IsOfferedFromTheEighthStroke()
        {
            Assert.IsFalse(ProgressRules.CanSkip(7));
            Assert.IsTrue(ProgressRules.CanSkip(8));
            Assert.IsTrue(ProgressRules.CanSkip(30));
        }

        [Test]
        public void Mark_WorseResult_NeverReplacesTheBetter()
        {
            HoleMark best = default(HoleMark).With(new HoleResult(1, 2, 1));
            HoleMark after = best.With(new HoleResult(1, 2, 7)).WithSkip();

            Assert.AreEqual(1, after.BestStrokes);
            Assert.AreEqual(ProgressRules.StampsPerHole, after.StampCount);
            Assert.IsFalse(after.IsSkipped, "넣은 홀은 넘어간 홀이 되지 않는다");
        }

        [Test]
        public void Mark_SkippedThenHoled_IsHoled()
        {
            HoleMark mark = default(HoleMark).WithSkip();
            Assert.IsTrue(mark.IsPassed);
            Assert.AreEqual(0, mark.StampCount);

            mark = mark.With(new HoleResult(1, 2, 5));
            Assert.IsTrue(mark.IsHoled && !mark.IsSkipped);
            Assert.AreEqual(1, mark.StampCount);
        }

        [Test]
        public void TrickStamp_NeedsOneStroke_OrTwoOnALongHole()
        {
            for (int number = HoleNumbers.First; number <= HoleNumbers.Last; number++)
            {
                int most = HoleNumbers.BestStrokesOf(number);
                Assert.That(most, Is.EqualTo(1).Or.EqualTo(2));
                Assert.IsTrue(default(HoleMark).With(new HoleResult(number, 3, most)).HasTrick, "홀 " + number);
                Assert.IsFalse(default(HoleMark).With(new HoleResult(number, 3, most + 1)).HasTrick, "홀 " + number);
            }
        }

        [Test]
        public void Daily_OpensWithTheLastLivingRoomHole()
        {
            var marks = new HoleMark[ProgressRules.HoleCount];
            for (int i = 0; i < HoleNumbers.CourseLength; i++)
            {
                Assert.IsFalse(ProgressRules.IsDailyOpen(marks));
                marks[i] = marks[i].WithSkip();
            }

            Assert.IsTrue(ProgressRules.IsDailyOpen(marks));
            Assert.IsFalse(ProgressRules.IsCourseDone(marks, 1));
        }

        [Test]
        public void Balls_AtTheStart_AreTheBellOnly()
        {
            var marks = new HoleMark[ProgressRules.HoleCount];

            CollectionAssert.AreEqual(new[] { BallKind.Bell }, Owned(marks, false));
            CollectionAssert.AreEqual(new[] { BallKind.Bell, BallKind.Golf }, Owned(marks, true), "골프공은 엔딩이다");
        }

        // 홀마다 (파, 한 수) 의 되풀이. 첫 판은 도장을 홀마다 둘쯤 모은다.
        [TestCase("파·한수 파 파 -", 7)]
        [TestCase("파 파·한수", 6)]
        [TestCase("파", 7)]
        public void Balls_OnATypicalFirstRound_ComeInOrderAndEvenly(string pattern, int longestWait)
        {
            string[] steps = pattern.Split(' ');
            var marks = new HoleMark[ProgressRules.HoleCount];
            var got = new List<BallKind>();
            int last = 0;
            for (int number = HoleNumbers.First; number <= HoleNumbers.Last; number++)
            {
                string step = steps[(number - 1) % steps.Length];
                marks[number - 1] = new HoleMark(3, false, step.Contains("파"), step.Contains("한수"));
                BallKind[] balls = Owned(marks, false).Skip(1).Except(got).ToArray();
                Assert.LessOrEqual(balls.Length, 2, "한꺼번에 쏟아진다: 홀 " + number);
                got.AddRange(balls);
                if (balls.Length > 0) last = number;
                if (got.Count < Rewards.Length) Assert.LessOrEqual(number - last, longestWait, "너무 오래 새 공이 없다: 홀 " + number);
            }

            CollectionAssert.AreEqual(Rewards, got);
            Assert.That(last, Is.InRange(20, 32), "마지막 공이 너무 이르거나 늦다");
        }

        [Test]
        public void Balls_WhateverTheRound_KeepTheOrderOfTheTable()
        {
            var random = new Random(20261224);
            for (int round = 0; round < 200; round++)
            {
                var marks = new HoleMark[ProgressRules.HoleCount];
                int count = 0;
                for (int i = 0; i < 90; i++)
                {
                    int index = random.Next(marks.Length);
                    marks[index] = random.Next(4) == 0 ? marks[index].WithSkip() : marks[index].With(new HoleResult(index + 1, 2, 1 + random.Next(4)));
                    BallKind[] owned = Owned(marks, false).Where(ball => ball != BallKind.Moon).ToArray();
                    Assert.GreaterOrEqual(owned.Length, count, "얻은 공이 사라졌다");
                    count = owned.Length;
                    CollectionAssert.AreEqual(Enumerable.Range(0, count).Select(ball => (BallKind)ball), owned);
                }
            }
        }

        [Test]
        public void Moon_NeedsEveryTrickStamp()
        {
            var marks = new HoleMark[ProgressRules.HoleCount];
            for (int i = 0; i < marks.Length; i++)
            {
                Assert.IsFalse(BallRewards.Owns(BallKind.Moon, marks, true));
                marks[i] = new HoleMark(1, false, true, true);
            }

            Assert.AreEqual(Enum.GetValues(typeof(BallKind)).Length, Owned(marks, true).Length);
            Assert.IsTrue(ProgressRules.HasEveryStamp(marks));
            Assert.AreEqual(0, BallRewards.NextStampStep(marks));
        }

        [Test]
        public void NextStampStep_IsTheNextCountThatGivesABall()
        {
            var marks = new HoleMark[ProgressRules.HoleCount];
            int step = BallRewards.NextStampStep(marks);
            int before = Owned(marks, false).Length;
            int hole = 0;
            while (ProgressRules.CountStamps(marks) < step)
            {
                Assert.AreEqual(before, Owned(marks, false).Length);
                marks[hole++] = new HoleMark(3, false, false, false);
            }

            Assert.AreEqual(before + 1, Owned(marks, false).Length);
            Assert.Greater(BallRewards.NextStampStep(marks), step);
        }

        private static int OpenHoles(HoleMark[] marks)
        {
            return Enumerable.Range(HoleNumbers.First, HoleNumbers.Last).Count(number => ProgressRules.IsOpen(marks, number));
        }

        private static BallKind[] Owned(HoleMark[] marks, bool isEndingSeen)
        {
            return Enum.GetValues(typeof(BallKind)).Cast<BallKind>().Where(ball => BallRewards.Owns(ball, marks, isEndingSeen)).ToArray();
        }
    }
}
