using System;

namespace CatGames.CatPool.Sim
{
    /// <summary>멎은 뒤의 앞발 (M2 §3.2): 닿는 가장 가까운 빨간 공 하나를 제 앞까지 곧게 끌어온다.</summary>
    internal static class CaromPaw
    {
        /// <summary>그 자리에서 고를 공: 닿는 거리 안의 가장 가까운 빨간 공, 거리가 같으면 번호가 작은 공. 없으면 None 이다.</summary>
        /// <param name="except">남이 이미 고른 공.</param>
        public static int Pick(CaromSetup setup, CaromBalls balls, int seat, int except)
        {
            if (seat == CaromMatch.NoSeat) return CaromBalls.None;
            double best = setup.Tuning.PawReach * setup.Tuning.PawReach;
            int nearest = CaromBalls.None;
            for (int ball = CaromBalls.FirstRed; ball < balls.Count; ball++)
            {
                if (ball == except) continue;
                double dx = balls.Xs[ball] - setup.Table.SeatX(seat);
                double dy = balls.Ys[ball] - setup.Table.SeatY(seat);
                double squared = dx * dx + dy * dy;
                if (squared >= best) continue;
                best = squared;
                nearest = ball;
            }

            return nearest;
        }

        /// <summary>고른 공을 끌어온다. 가는 길의 공 앞과 난간에서 멈춘다.</summary>
        public static CaromPull Pull(CaromSetup setup, CaromBalls balls, int seat, int ball)
        {
            if (ball == CaromBalls.None) return CaromPull.Nothing;
            CaromTuning tuning = setup.Tuning;
            double fromX = balls.Xs[ball];
            double fromY = balls.Ys[ball];
            double x = setup.Table.SeatX(seat) - fromX;
            double y = setup.Table.SeatY(seat) - fromY;
            double distance = Math.Sqrt(x * x + y * y);
            var still = new CaromPull(ball, fromX, fromY, fromX, fromY);
            double run = distance - tuning.PawHold;
            if (run <= tuning.PawLeast) return still;
            x /= distance;
            y /= distance;
            run = Math.Min(run, ToCushion(fromX, x, tuning.BallRadius, setup.Table.Width));
            run = Math.Min(run, ToCushion(fromY, y, tuning.BallRadius, setup.Table.Length));
            double apart = 2.0 * tuning.BallRadius + tuning.PawGap;
            for (int other = 0; other < balls.Count; other++)
            {
                if (other != ball) run = Math.Min(run, ToBall(balls.Xs[other] - fromX, balls.Ys[other] - fromY, x, y, apart));
            }

            if (run < tuning.PawLeast) return still;
            balls.Put(ball, fromX + x * run, fromY + y * run);
            return new CaromPull(ball, fromX, fromY, balls.Xs[ball], balls.Ys[ball]);
        }

        private static double ToCushion(double at, double direction, double radius, double length)
        {
            if (direction < 0.0) return Math.Max(0.0, (radius - at) / direction);
            return direction > 0.0 ? Math.Max(0.0, (length - radius - at) / direction) : double.PositiveInfinity;
        }

        // (dx, dy) 만큼 떨어진 공에서 apart 만큼 앞까지의 거리. 이미 그보다 가까우면 다가갈 수 없고 멀어질 수는 있다
        private static double ToBall(double dx, double dy, double x, double y, double apart)
        {
            double along = dx * x + dy * y;
            if (along <= 0.0) return double.PositiveInfinity;
            double inside = along * along - (dx * dx + dy * dy) + apart * apart;
            return inside <= 0.0 ? double.PositiveInfinity : Math.Max(0.0, along - Math.Sqrt(inside));
        }
    }
}
