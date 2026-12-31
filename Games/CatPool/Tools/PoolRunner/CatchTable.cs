using System;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.PoolRunner
{
    /// <summary>공 하나와 흰 공만 두고 왼아래 구멍을 겨눠 세기만 바꾼다: 거기 내 고양이가 앉았을 때와 열렸을 때 (M1 §7.4 의 받기).</summary>
    internal static class CatchTable
    {
        private const int Times = 20000;
        private const int Hole = 0;
        private const int FarSeat = 3;
        private const int Colour = 1;

        private static readonly double[] s_travels = { 0.8, 1.0, 1.25, 1.6, 2.2, 3.2, 100.0 };

        public static void Print(PoolData data)
        {
            foreach (string person in new[] { "Novice", "Normal" })
            {
                foreach (bool isOpen in new[] { false, true })
                {
                    string row = person + (isOpen ? " 열린 구멍에 바로 |" : " 내 고양이 앞에 |");
                    foreach (double travel in s_travels) row += $" {(travel > 50.0 ? "최대" : travel + "배")} {Rate(data, data.Hand(person), travel, isOpen):F0}";
                    Console.WriteLine(row);
                }
            }
        }

        private static double Rate(PoolData data, Hand hand, double travel, bool isOpen)
        {
            MatchSetup setup = data.Setup(PoolData.PlainTable, "Jelly");
            var match = new PoolMatch(setup);
            var sight = new Sight(setup);
            var random = new PoolRandom(5);
            double radius = setup.Tuning.BallRadius;
            int done = 0;
            int good = 0;
            while (done < Times)
            {
                match.Open(0, 0);
                for (int ball = 2; ball < match.Balls.Count; ball++) match.Balls.Remove(ball);
                match.Balls.Put(Colour, 0.1 + 0.8 * random.Next(), 0.45 + random.Next());
                match.Balls.Put(BallSet.Cue, 0.1 + 0.8 * random.Next(), 0.1 + 1.4 * random.Next());
                if (!sight.TryAim(match.Balls, Colour, Hole, out AimLine line) || line.CueDistance < 0.15 || line.Cut < 0.5 || !sight.CanStandAt(line.GhostX, line.GhostY)) continue;
                double x = match.Balls.X(0) - match.Balls.X(1);
                double y = match.Balls.Y(0) - match.Balls.Y(1);
                if (x * x + y * y < 4.0 * radius * radius) continue;
                match.Arrange(0, isOpen ? PoolMatch.NoSeat : Hole, FarSeat);
                Shot shot = Shot.Toward(line.AimX, line.AimY, sight.SpeedToSend(line, line.BallDistance * travel));
                double sideways = hand.AimError(line.CueDistance, radius) * random.NextGauss();
                match.Shoot(shot.Trembled(sideways, hand.Power * random.NextGauss(), setup.Tuning));
                done++;
                ShotOutcome outcome = match.LastShot;
                if (isOpen ? outcome.Direct > 0 && outcome.CueLoss != CueLoss.Pocket : outcome.OwnPawBall == Colour) good++;
            }

            return 100.0 * good / Times;
        }
    }
}
