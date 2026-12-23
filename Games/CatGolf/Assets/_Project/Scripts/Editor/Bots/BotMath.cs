using System;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Bots
{
    /// <summary>봇들이 함께 쓰는 어림: 곧은 길이 보이나, 거기까지 갔을 때의 빠르기, 오차 안에 들어갈 확률.</summary>
    internal static class BotMath
    {
        // 컵에 걸치기만 해서는 안 들어가므로 컵을 조금 작게 본다
        private const double CupMargin = 0.05;

        // 컵 앞 이만큼에서의 빠르기로 떨어질지를 본다
        private const double CupLead = 0.3;
        private const double CupSpeedMargin = 0.95;
        private const double RadiusMargin = 0.95;
        private const double WaterStep = 0.2;
        private const double Sqrt2 = 1.41421356;

        public static double Speed(in BallState ball)
        {
            return Math.Sqrt(ball.VelocityX * ball.VelocityX + ball.VelocityY * ball.VelocityY);
        }

        public static double WrapAngle(double angle)
        {
            while (angle > Math.PI) angle -= 2.0 * Math.PI;
            while (angle < -Math.PI) angle += 2.0 * Math.PI;
            return angle;
        }

        /// <summary>덮쳐 친 공이 distance 만큼 갔을 때의 빠르기. 못 가면 음수다.</summary>
        public static double SpeedAfter(Field field, double speed, double distance)
        {
            double rolled = distance - speed * field.Tuning.BatAirTime;
            if (rolled <= 0.0) return speed;
            double squared = speed * speed - 2.0 * field.Tuning.RollDecel * rolled;
            return squared <= 0.0 ? -1.0 : Math.Sqrt(squared);
        }

        /// <summary>그 빠르기로 치면 컵에서 떨어질 만큼 느려지고, 닿기는 하는가.</summary>
        public static bool ArrivesAtCup(Field field, double speed, double distance)
        {
            double arriving = SpeedAfter(field, speed, Math.Max(0.0, distance - CupLead));
            return arriving >= 0.0 && arriving < field.Tuning.CupSpeed * CupSpeedMargin;
        }

        /// <summary>방향 오차 sigma 로 곧게 쳐서 컵에 걸릴 확률.</summary>
        public static double CupChance(Field field, double distance, double sigma, double nearest)
        {
            double half = Math.Asin(Math.Min(1.0, (field.Tuning.CupRadius - CupMargin) / Math.Max(distance, nearest)));
            return Erf(half / (sigma * Sqrt2));
        }

        /// <summary>공이 폭을 갖고 곧게 굴러갈 수 있는가. 낮은 것과 물도 막는다.</summary>
        public static bool HasClearRoll(Field field, double ax, double ay, double bx, double by)
        {
            double dx = bx - ax;
            double dy = by - ay;
            double length = Math.Sqrt(dx * dx + dy * dy);
            if (length < 1e-6) return true;
            double side = field.Tuning.BallRadius * RadiusMargin + field.Tuning.WallHalfThickness;
            double nx = -dy / length * side;
            double ny = dx / length * side;
            foreach (WallSegment wall in field.Hole.Walls)
            {
                if (Geometry.Intersects(ax + nx, ay + ny, bx + nx, by + ny, wall) || Geometry.Intersects(ax - nx, ay - ny, bx - nx, by - ny, wall)) return false;
            }

            foreach (MochiData mochi in field.Hole.Mochis)
            {
                double reach = mochi.Radius + field.Tuning.BallRadius;
                if (Geometry.PointToSegmentSquared(mochi.X, mochi.Y, ax, ay, bx, by) < reach * reach) return false;
            }

            int steps = (int)(length / WaterStep) + 1;
            for (int i = 0; i <= steps; i++)
            {
                if (field.IsOn(ZoneKind.Water, ax + dx * i / steps, ay + dy * i / steps)) return false;
            }

            return true;
        }

        /// <summary>
        /// 덮쳐 친 공이 컵까지 곧게 가서 떨어지는가. 뜬 동안은 낮은 것과 물을 넘고, 모래를 많이 지나면 못 간다.
        /// </summary>
        public static bool HasClearBat(Field field, double x, double y, double speed)
        {
            const double Near = 0.05;
            const double MostSand = 0.7;
            HoleData hole = field.Hole;
            double dx = hole.CupX - x;
            double dy = hole.CupY - y;
            double length = Math.Sqrt(dx * dx + dy * dy);
            if (length < Near) return true;
            if (!ArrivesAtCup(field, speed, length)) return false;
            dx /= length;
            dy /= length;
            double air = speed * field.Tuning.BatAirTime;
            double side = field.Tuning.BallRadius * RadiusMargin + field.Tuning.WallHalfThickness;
            foreach (WallSegment wall in hole.Walls)
            {
                if (!wall.IsHigh && length <= air) continue;
                double skip = wall.IsHigh ? 0.0 : air;
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    double ox = -dy * side * sign;
                    double oy = dx * side * sign;
                    if (Geometry.Intersects(x + ox + dx * skip, y + oy + dy * skip, hole.CupX + ox, hole.CupY + oy, wall)) return false;
                }
            }

            foreach (MochiData mochi in hole.Mochis)
            {
                double reach = mochi.Radius + field.Tuning.BallRadius;
                if (Geometry.PointToSegmentSquared(mochi.X, mochi.Y, x, y, hole.CupX, hole.CupY) < reach * reach) return false;
            }

            double sand = 0.0;
            for (double u = air; u < length; u += WaterStep)
            {
                if (field.IsOn(ZoneKind.Water, x + dx * u, y + dy * u)) return false;
                if (field.IsOn(ZoneKind.Sand, x + dx * u, y + dy * u)) sand += WaterStep;
            }

            return sand < MostSand;
        }

        /// <summary>물이 아니고 벽에서 clearance 만큼 떨어졌는가. 모찌는 보지 않는다: 품긴 공은 배에 붙어 있다.</summary>
        public static bool IsClearOfWalls(Field field, double x, double y, double clearance)
        {
            if (field.IsOn(ZoneKind.Water, x, y)) return false;
            double reach = clearance + field.Tuning.WallHalfThickness;
            foreach (WallSegment wall in field.Hole.Walls)
            {
                if (Geometry.PointToSegmentSquared(x, y, wall.X1, wall.Y1, wall.X2, wall.Y2) < reach * reach) return false;
            }

            return true;
        }

        /// <summary>모찌의 배에서 clearance 만큼 떨어졌는가.</summary>
        public static bool IsClearOfMochis(Field field, double x, double y, double clearance)
        {
            foreach (MochiData mochi in field.Hole.Mochis)
            {
                if (Geometry.Distance(x, y, mochi.X, mochi.Y) < mochi.Radius + clearance) return false;
            }

            return true;
        }

        private static double Erf(double x)
        {
            double t = 1.0 / (1.0 + 0.3275911 * Math.Abs(x));
            double y = 1.0 - ((((1.061405429 * t - 1.453152027) * t + 1.421413741) * t - 0.284496736) * t + 0.254829592) * t * Math.Exp(-x * x);
            return x < 0.0 ? -y : y;
        }
    }
}
