using System;

namespace CatGames.CatGolf.Sim
{
    /// <summary>점과 선분의 셈.</summary>
    public static class Geometry
    {
        private const double Parallel = 1e-12;

        public static double Distance(double ax, double ay, double bx, double by)
        {
            double dx = bx - ax;
            double dy = by - ay;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>점에서 선분까지 거리의 제곱.</summary>
        public static double PointToSegmentSquared(double px, double py, double ax, double ay, double bx, double by)
        {
            double dx = bx - ax;
            double dy = by - ay;
            double lengthSquared = dx * dx + dy * dy;
            double u = lengthSquared > 0.0 ? ((px - ax) * dx + (py - ay) * dy) / lengthSquared : 0.0;
            if (u < 0.0) u = 0.0;
            else if (u > 1.0) u = 1.0;
            double qx = px - ax - u * dx;
            double qy = py - ay - u * dy;
            return qx * qx + qy * qy;
        }

        /// <summary>두 선분이 만나는가. 나란하면 만나지 않는 것으로 친다.</summary>
        public static bool Intersects(double ax, double ay, double bx, double by, in WallSegment wall)
        {
            double rx = bx - ax;
            double ry = by - ay;
            double sx = wall.X2 - wall.X1;
            double sy = wall.Y2 - wall.Y1;
            double cross = rx * sy - ry * sx;
            if (cross < Parallel && cross > -Parallel) return false;
            double qx = wall.X1 - ax;
            double qy = wall.Y1 - ay;
            double t = (qx * sy - qy * sx) / cross;
            if (t < 0.0 || t > 1.0) return false;
            double u = (qx * ry - qy * rx) / cross;
            return u >= 0.0 && u <= 1.0;
        }
    }
}
