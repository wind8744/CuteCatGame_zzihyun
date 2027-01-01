using System.Collections.Generic;

namespace CatGames.CatPool.Sim
{
    /// <summary>여는 그림 하나: 색 공의 자리와 이기는 점수 (허브 §7). 바뀌지 않는다.</summary>
    public sealed class Rack
    {
        private readonly double[] _x;
        private readonly double[] _y;

        internal Rack(double height, int target, List<double> x, List<double> y)
        {
            Height = height;
            Target = target;
            _x = x.ToArray();
            _y = y.ToArray();
        }

        /// <summary>그림의 가운데가 놓이는 높이 (당구대 길이의 몫).</summary>
        public double Height { get; }

        /// <summary>먼저 이만큼 얻으면 이긴다.</summary>
        public int Target { get; }

        /// <summary>색 공의 수.</summary>
        public int BallCount => _x.Length;

        // 공의 자리는 그림의 가운데에서 잰다. 공 번호는 1 부터다 (0 은 흰 공)
        internal double OffsetX(int ball) => _x[ball - 1];

        internal double OffsetY(int ball) => _y[ball - 1];
    }
}
