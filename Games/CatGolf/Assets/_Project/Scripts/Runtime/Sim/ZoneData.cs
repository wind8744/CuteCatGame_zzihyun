namespace CatGames.CatGolf.Sim
{
    /// <summary>바닥의 한 구역. 네모이거나 동그라미다.</summary>
    public readonly struct ZoneData
    {
        private ZoneData(ZoneKind kind, bool isCircle, double x1, double y1, double x2, double y2, double pullX, double pullY)
        {
            Kind = kind;
            IsCircle = isCircle;
            X1 = x1;
            Y1 = y1;
            X2 = x2;
            Y2 = y2;
            PullX = pullX;
            PullY = pullY;
        }

        public ZoneKind Kind { get; }
        public bool IsCircle { get; }

        /// <summary>네모의 왼쪽, 동그라미의 가운데 x.</summary>
        public double X1 { get; }

        /// <summary>네모의 아래, 동그라미의 가운데 y.</summary>
        public double Y1 { get; }

        /// <summary>네모의 오른쪽, 동그라미의 반지름.</summary>
        public double X2 { get; }

        /// <summary>네모의 위. 동그라미는 쓰지 않는다.</summary>
        public double Y2 { get; }

        /// <summary>비탈이 공을 끄는 가속도 (u/s²).</summary>
        public double PullX { get; }
        public double PullY { get; }

        /// <summary>고양이가 달려서는 들어가지 않는 곳인가 (물, 은박지).</summary>
        public bool IsForbiddenToCat => Kind == ZoneKind.Water || Kind == ZoneKind.Foil;

        public static ZoneData Rect(ZoneKind kind, double left, double bottom, double right, double top, double pullX = 0.0, double pullY = 0.0)
        {
            return new ZoneData(kind, false, left, bottom, right, top, pullX, pullY);
        }

        public static ZoneData Circle(ZoneKind kind, double x, double y, double radius, double pullX = 0.0, double pullY = 0.0)
        {
            return new ZoneData(kind, true, x, y, radius, 0.0, pullX, pullY);
        }

        /// <summary>점이 구역 안인가. 가장자리도 안이다.</summary>
        public bool Contains(double x, double y)
        {
            if (!IsCircle) return x >= X1 && x <= X2 && y >= Y1 && y <= Y2;
            double dx = x - X1;
            double dy = y - Y1;
            return dx * dx + dy * dy <= X2 * X2;
        }

        /// <summary>
        /// 곧은 선이 구역의 속을 지나는가. 가장자리를 스치는 것은 지나는 것이 아니다.
        /// 점을 찍어 보지 않고 식으로 푼다: 지나지 않는 선은 그 일부도 지나지 않아야, 걷던 고양이의 길이 도중에 막히지 않는다.
        /// </summary>
        public bool Crosses(double ax, double ay, double bx, double by)
        {
            if (IsCircle) return Geometry.PointToSegmentSquared(X1, Y1, ax, ay, bx, by) < X2 * X2;
            double enter = 0.0;
            double leave = 1.0;
            return Clip(ax, bx - ax, X1, X2, ref enter, ref leave) && Clip(ay, by - ay, Y1, Y2, ref enter, ref leave) && enter < leave;
        }

        private static bool Clip(double start, double delta, double min, double max, ref double enter, ref double leave)
        {
            if (delta == 0.0) return start > min && start < max;
            double t1 = (min - start) / delta;
            double t2 = (max - start) / delta;
            if (t1 > t2) (t1, t2) = (t2, t1);
            if (t1 > enter) enter = t1;
            if (t2 < leave) leave = t2;
            return true;
        }
    }
}
