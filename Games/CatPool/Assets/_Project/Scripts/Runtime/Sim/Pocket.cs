using System;

namespace CatGames.CatPool.Sim
{
    /// <summary>
    /// 구멍 하나. 공의 중심이 반지름 안에 들면 빠진다. 어귀(Mouth) 안에서는 난간이 없다: 거기서 난간에 닿은 공도 빠진다.
    /// 고양이가 앉으면 막히고 어귀의 난간도 돌아온다.
    /// </summary>
    public readonly struct Pocket
    {
        internal Pocket(double x, double y, double radius, double mouth, bool facesX, bool facesY)
        {
            X = x;
            Y = y;
            Radius = radius;
            Mouth = mouth;
            FacesX = facesX;
            FacesY = facesY;
        }

        public double X { get; }
        public double Y { get; }
        public double Radius { get; }

        /// <summary>난간에 닿은 공의 중심이 구멍의 중심에서 이 안이면 빠진다. 반지름과 같으면 어귀가 없는 것이다.</summary>
        public double Mouth { get; }

        /// <summary>양옆 난간 한가운데의 구멍이다: 옆으로 온 공만 들어간다.</summary>
        public bool FacesX { get; }

        /// <summary>먼 난간이나 앞 난간 한가운데의 구멍이다: 위아래로 온 공만 들어간다.</summary>
        public bool FacesY { get; }

        /// <summary>중심이 거기 있는 공이 이 구멍에서 그 거리 안인가.</summary>
        public bool IsWithin(double x, double y, double reach)
        {
            double dx = x - X;
            double dy = y - Y;
            return dx * dx + dy * dy <= reach * reach;
        }

        /// <summary>그 방향(단위 벡터)으로 온 공이 보는 구멍의 정면 성분. 모서리 구멍은 늘 1 이다.</summary>
        public double Frontal(double directionX, double directionY)
        {
            return FacesX ? Math.Abs(directionX) : FacesY ? Math.Abs(directionY) : 1.0;
        }
    }
}
