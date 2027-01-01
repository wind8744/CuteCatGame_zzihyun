using System;

namespace CatGames.CatPool.Sim
{
    /// <summary>옆 당구대의 공들. 0번이 0번 편의 공, 1번이 1번 편의 공이고 2번부터 빨간 공이다. 떨어지는 공은 없다. 게임 코드는 읽기만 한다.</summary>
    public sealed class CaromBalls
    {
        public const int None = -1;
        public const int FirstRed = 2;

        internal CaromBalls(int count)
        {
            Xs = new double[count];
            Ys = new double[count];
        }

        public int Count => Xs.Length;

        internal double[] Xs { get; }
        internal double[] Ys { get; }

        public double X(int ball) => Xs[ball];

        public double Y(int ball) => Ys[ball];

        /// <summary>그 편이 치는 공.</summary>
        public static int OwnOf(int side) => side;

        public static bool IsRed(int ball) => ball >= FirstRed;

        internal void CopyFrom(CaromBalls other)
        {
            Array.Copy(other.Xs, Xs, Xs.Length);
            Array.Copy(other.Ys, Ys, Ys.Length);
        }

        internal void Put(int ball, double x, double y)
        {
            Xs[ball] = x;
            Ys[ball] = y;
        }
    }
}
