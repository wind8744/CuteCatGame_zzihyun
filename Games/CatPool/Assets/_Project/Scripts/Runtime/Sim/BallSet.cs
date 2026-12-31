using System;

namespace CatGames.CatPool.Sim
{
    /// <summary>천 위의 공들. 0 이 흰 공이고 나머지가 색 공이다. 게임 코드는 읽기만 한다.</summary>
    public sealed class BallSet
    {
        public const int Cue = 0;
        public const int None = -1;

        internal BallSet(int count)
        {
            Xs = new double[count];
            Ys = new double[count];
            Ons = new bool[count];
        }

        /// <summary>흰 공까지 센 수. 떨어진 공도 센다.</summary>
        public int Count => Xs.Length;

        internal double[] Xs { get; }
        internal double[] Ys { get; }
        internal bool[] Ons { get; }

        public double X(int ball) => Xs[ball];

        public double Y(int ball) => Ys[ball];

        /// <summary>아직 천 위에 있나.</summary>
        public bool IsOn(int ball) => Ons[ball];

        /// <summary>구멍 하나의 앞발이 집을 공: 닿는 거리 안에서 가장 가까운 공, 거리가 같으면 번호가 작은 공. 없으면 None 이다.</summary>
        public int NearestTo(in Pocket pocket, double reach)
        {
            double best = double.PositiveInfinity;
            int nearest = None;
            for (int i = 0; i < Xs.Length; i++)
            {
                if (!Ons[i]) continue;
                double dx = Xs[i] - pocket.X;
                double dy = Ys[i] - pocket.Y;
                double squared = dx * dx + dy * dy;
                if (squared > reach * reach || squared >= best) continue;
                best = squared;
                nearest = i;
            }

            return nearest;
        }

        /// <summary>그 공이 그 앞발이 닿는 거리 안인가. NearestTo 가 고르는 공은 이 가운데 하나다.</summary>
        public bool IsWithin(int ball, in Pocket pocket, double reach) => Ons[ball] && pocket.IsWithin(Xs[ball], Ys[ball], reach);

        internal void CopyFrom(BallSet other)
        {
            Array.Copy(other.Xs, Xs, Xs.Length);
            Array.Copy(other.Ys, Ys, Ys.Length);
            Array.Copy(other.Ons, Ons, Ons.Length);
        }

        internal void Put(int ball, double x, double y)
        {
            Xs[ball] = x;
            Ys[ball] = y;
            Ons[ball] = true;
        }

        internal void Remove(int ball)
        {
            Ons[ball] = false;
        }
    }
}
