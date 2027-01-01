using System;
using NUnit.Framework;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.Sim
{
    /// <summary>득점 판정의 경우마다 (M2 §3.3, §3.4, §8 S1).</summary>
    public sealed class CaromJudgeTests
    {
        private const double Hair = 1e-6;

        [Test]
        public void Four_BothReds_IsAPoint_InEitherOrder([Values(CaromBed.Red, CaromBed.OtherRed)] int first)
        {
            CaromJudge judge = Four();
            judge.TouchBall(first);
            Assert.AreEqual(CaromMiss.OneBall, judge.Miss);
            judge.TouchBall(first);
            Assert.AreEqual(CaromMiss.OneBall, judge.Miss, "같은 공을 두 번 맞힌 것은 하나다");
            judge.TouchBall(CaromBed.Red + CaromBed.OtherRed - first);

            Assert.IsTrue(judge.IsPoint);
            Assert.AreEqual(first, judge.First);
            Assert.IsFalse(judge.IsDecided, "상대 공을 나중에 건드릴 수 있다");
        }

        [Test]
        public void Four_TouchingTheRivalBall_IsNoPoint_Whenever([Values(0, 1, 2)] int after)
        {
            var balls = new[] { CaromBed.Red, CaromBed.OtherRed };
            CaromJudge judge = Four();
            for (int i = 0; i <= balls.Length; i++)
            {
                if (i == after) judge.TouchBall(CaromBed.Rival);
                if (i < balls.Length) judge.TouchBall(balls[i]);
            }

            Assert.AreEqual(CaromMiss.RivalBall, judge.Miss);
            Assert.IsTrue(judge.IsDecided);
        }

        [Test]
        public void Four_TheSecondSideShoots_TheFirstSidesBallIsTheRivals()
        {
            CaromJudge judge = Four(1);
            judge.TouchBall(CaromBed.Red);
            judge.TouchBall(CaromBed.Mine);

            Assert.AreEqual(CaromMiss.RivalBall, judge.Miss);
        }

        [Test]
        public void Four_HeldBallFirst_IsAPoint_HeldBallSecond_IsNot()
        {
            CaromJudge judge = Four(0, CaromBed.Red);
            judge.TouchBall(CaromBed.Red);
            judge.TouchBall(CaromBed.OtherRed);
            Assert.IsTrue(judge.IsPoint);

            judge = Four(0, CaromBed.Red);
            judge.TouchBall(CaromBed.OtherRed);
            judge.TouchBall(CaromBed.Red);
            Assert.AreEqual(CaromMiss.HeldBall, judge.Miss);
            Assert.IsTrue(judge.IsDecided);

            judge.TouchBall(CaromBed.Rival);
            Assert.AreEqual(CaromMiss.HeldBall, judge.Miss, "까닭은 먼저 일어난 것이다");
        }

        [Test]
        public void Four_NoRed_IsNoBall()
        {
            CaromJudge judge = Four();
            judge.TouchCushion(0.04, 0.5, true);

            Assert.AreEqual(CaromMiss.NoBall, judge.Miss);
        }

        [Test]
        public void Three_TheRivalBallCounts_LikeTheRed([Values] bool isRivalFirst)
        {
            CaromJudge judge = Three(CaromMatch.NoSeat);
            judge.TouchBall(isRivalFirst ? CaromBed.Rival : CaromBed.Red);
            for (int i = 0; i < 3; i++) judge.TouchCushion(0.5, 0.04, false);
            judge.TouchBall(isRivalFirst ? CaromBed.Red : CaromBed.Rival);

            Assert.IsTrue(judge.IsPoint);
            Assert.IsTrue(judge.IsDecided);
        }

        [Test]
        public void Three_CushionsCount_BeforeTheFirstBallToo_ButNotAfterTheSecond()
        {
            CaromJudge judge = Three(CaromMatch.NoSeat);
            judge.TouchCushion(0.5, 0.04, false);
            judge.TouchCushion(0.5, 0.04, false);
            judge.TouchBall(CaromBed.Red);
            judge.TouchCushion(0.5, 0.04, false);
            judge.TouchBall(CaromBed.Rival);
            Assert.IsTrue(judge.IsPoint);

            judge = Three(CaromMatch.NoSeat);
            judge.TouchCushion(0.5, 0.04, false);
            judge.TouchBall(CaromBed.Red);
            judge.TouchCushion(0.5, 0.04, false);
            judge.TouchBall(CaromBed.Rival);
            Assert.AreEqual(0, judge.TouchCushion(0.5, 0.04, false));
            Assert.AreEqual(CaromMiss.FewCushions, judge.Miss);
            Assert.AreEqual(2, judge.Cushions);
        }

        [Test]
        public void Three_TheFrontOfMyCat_IsTwo_UpToItsEdges([Range(0, 5)] int seat)
        {
            CaromSetup setup = CaromBed.Setup(CaromGame.Three);
            CaromTable table = setup.Table;
            double reach = setup.Tuning.FrontReach;
            bool isSide = table.IsOnSide(seat);
            double Inward(double at, double length) => at <= 0.0 ? setup.Tuning.BallRadius : at >= length ? length - setup.Tuning.BallRadius : at;
            double x = Inward(table.SeatX(seat), table.Width);
            double y = Inward(table.SeatY(seat), table.Length);
            int WorthAt(double along) => CaromJudge.WorthAt(setup, seat, isSide ? x : x + along, isSide ? y + along : y, isSide);

            Assert.AreEqual(2, WorthAt(0.0));
            foreach (double way in new[] { -1.0, 1.0 })
            {
                Assert.AreEqual(2, WorthAt(way * (reach - Hair)));
                Assert.AreEqual(1, WorthAt(way * (reach + Hair)));
            }

            // 마주 보는 난간의 같은 높이
            Assert.AreEqual(1, CaromJudge.WorthAt(setup, seat, isSide ? table.Width - x : x, isSide ? y : table.Length - y, isSide));
            Assert.AreEqual(1, CaromJudge.WorthAt(setup, seat, x, y, !isSide), "구석에서 다른 난간에 닿은 것은 앞이 아니다");
        }

        [Test]
        public void Three_TheFrontOfTheWaitingCat_IsOne()
        {
            CaromMatch match = CaromBed.Lay(CaromGame.Three, CaromBed.LeftLow, CaromBed.RightLow, 0.5, 0.5, 0.5, 1.2, 0.5, 0.9);

            Assert.AreEqual(2, match.CushionWorthAt(0.04, match.Setup.Table.SeatY(CaromBed.LeftLow), true));
            Assert.AreEqual(1, match.CushionWorthAt(0.96, match.Setup.Table.SeatY(CaromBed.RightLow), true));
        }

        [Test]
        public void Four_TheFrontOfMyCat_IsNotDouble()
        {
            Assert.AreEqual(1, CaromJudge.WorthAt(CaromBed.Setup(CaromGame.Four), CaromBed.LeftLow, 0.04, 0.486, true));
        }

        [Test]
        public void Three_TwoFrontsOrOneAndAPlain_AreEnough()
        {
            CaromJudge judge = Three(CaromBed.Bottom);
            judge.TouchBall(CaromBed.Red);
            Assert.AreEqual(2, judge.TouchCushion(0.5, 0.04, false));
            judge.TouchBall(CaromBed.Rival);
            Assert.AreEqual(CaromMiss.FewCushions, judge.Miss);

            judge = Three(CaromBed.Bottom);
            judge.TouchBall(CaromBed.Red);
            judge.TouchCushion(0.5, 0.04, false);
            judge.TouchCushion(0.04, 0.5, true);
            judge.TouchBall(CaromBed.Rival);
            Assert.IsTrue(judge.IsPoint);
        }

        [Test]
        public void Shoot_AllAroundTheBoard_TheHeldBallSecond_IsTheOnlyThingTheWaitingCatTakes()
        {
            // 상대가 오른쪽 아래에서 2번을 잡은 배치 (사구의 셋째 연습). 같은 샷을 상대 고양이 없이도 쳐 본다
            const int Aims = 1440;
            double[] at = { 0.52, 0.66, 0.06, 1.74, 0.83, 0.49, 0.76, 0.74 };
            int taken = 0;
            int kept = 0;
            for (int i = 0; i < Aims; i++)
            {
                double angle = 2.0 * Math.PI * i / Aims;
                CaromShot shot = CaromShot.Toward(Math.Cos(angle), Math.Sin(angle), 0.6);
                CaromMatch free = CaromBed.Lay(CaromGame.Four, CaromBed.LeftHigh, CaromMatch.NoSeat, at);
                CaromMatch held = CaromBed.Lay(CaromGame.Four, CaromBed.LeftHigh, CaromBed.RightLow, at);
                Assert.AreEqual(CaromBed.Red, held.HeldBy(1), "전제");
                free.Shoot(shot);
                held.Shoot(shot);

                bool isTaken = free.LastShot.IsPoint && free.LastShot.Second == CaromBed.Red;
                Assert.AreEqual(isTaken ? CaromMiss.HeldBall : free.LastShot.Miss, held.LastShot.Miss, $"겨눔 {i}");
                Assert.AreEqual(held.LastShot.IsPoint ? 1 : 0, held.ScoreOf(0), $"겨눔 {i}");
                if (isTaken) taken++;
                else if (held.LastShot.IsPoint) kept++;
            }

            Assert.Greater(taken, 0);
            Assert.Greater(kept, 0);
        }

        private static CaromJudge Four(int side = 0, int held = CaromBalls.None)
        {
            var judge = new CaromJudge(CaromBed.Setup(CaromGame.Four));
            judge.Begin(side, held, CaromBed.LeftLow);
            return judge;
        }

        private static CaromJudge Three(int seat)
        {
            var judge = new CaromJudge(CaromBed.Setup(CaromGame.Three));
            judge.Begin(0, CaromBalls.None, seat);
            return judge;
        }
    }
}
