using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.Sim
{
    /// <summary>아무렇게나 놓인 판과 아무 샷. 판에서 나올 수 있는 모습만 만든다: 공끼리, 자는 고양이와 겹치지 않고 열린 구멍에 들지 않는다.</summary>
    internal static class ScatteredBoard
    {
        private const double LeastOn = 0.3;

        /// <summary>공을 다시 놓고 두 고양이를 아무 구멍에 앉힌다. 공이 고양이 몸과 겹칠 수는 있다 (들어앉을 때 밀지 않는다).</summary>
        public static void Lay(PoolMatch match, ref PoolRandom random)
        {
            PoolTable table = match.Setup.Table;
            double radius = match.Setup.Tuning.BallRadius;
            match.Open(0, 0);
            int mine = random.Next(table.PocketCount);
            int rivals = (mine + 1 + random.Next(table.PocketCount - 1)) % table.PocketCount;
            match.Arrange(0, mine, rivals);
            for (int ball = 0; ball < match.Balls.Count; ball++) match.Balls.Remove(ball);
            for (int ball = 0; ball < match.Balls.Count; ball++)
            {
                if (ball != BallSet.Cue && random.Next() < LeastOn) continue;
                double x;
                double y;
                do
                {
                    x = radius + (table.Width - 2.0 * radius) * random.Next();
                    y = radius + (table.Length - 2.0 * radius) * random.Next();
                }
                while (!IsFree(match, x, y));
                match.Balls.Put(ball, x, y);
            }
        }

        public static Shot AnyShot(ref PoolRandom random, double speed)
        {
            double x = random.NextSigned();
            double y = random.NextSigned();
            return Shot.Toward(x, x == 0.0 && y == 0.0 ? 1.0 : y, speed);
        }

        private static bool IsFree(PoolMatch match, double x, double y)
        {
            PoolTable table = match.Setup.Table;
            double radius = match.Setup.Tuning.BallRadius;
            for (int i = 0; i < match.Balls.Count; i++)
            {
                if (match.Balls.IsOn(i) && Squared(match.Balls.X(i) - x, match.Balls.Y(i) - y) < 4.0 * radius * radius) return false;
            }

            for (int i = 0; i < table.SleeperCount; i++)
            {
                double touching = table.SleeperAt(i).Radius + radius;
                if (Squared(table.SleeperAt(i).X - x, table.SleeperAt(i).Y - y) < touching * touching) return false;
            }

            for (int i = 0; i < table.PocketCount; i++)
            {
                bool isSeated = i == match.SeatOf(0) || i == match.SeatOf(1);
                double hole = table.PocketAt(i).Radius;
                if (!isSeated && Squared(table.PocketAt(i).X - x, table.PocketAt(i).Y - y) <= hole * hole) return false;
            }

            return true;
        }

        private static double Squared(double x, double y) => x * x + y * y;
    }
}
