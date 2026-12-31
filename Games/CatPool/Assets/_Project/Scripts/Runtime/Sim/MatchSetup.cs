using System;

namespace CatGames.CatPool.Sim
{
    /// <summary>한 판의 약속: 수치, 당구대, 여는 그림, 두 편의 앞발 길이. 바뀌지 않아서 판과 봇, 미리보기가 함께 쓴다.</summary>
    public sealed class MatchSetup
    {
        private readonly double[] _reaches;

        /// <summary>앞발 길이는 편마다 준다. hasCats 를 끄면 고양이가 없는 당구다 (고양이의 몫을 재는 데만 쓴다).</summary>
        public MatchSetup(PoolTuning tuning, PoolTable table, Rack rack, double reach0, double reach1, bool hasCats = true)
        {
            Tuning = tuning;
            Table = table;
            Rack = rack;
            HasCats = hasCats;
            _reaches = new[] { reach0, reach1 };
            TickTime = 1.0 / tuning.TicksPerSecond;

            // 모든 공의 빠르기 제곱의 합의 제곱근은 감속보다 느리게 줄지 않는다. 그러니 가장 센 샷도 이 안에 멎는다.
            MaxTicks = (int)Math.Floor(tuning.MaxSpeed / tuning.RollDecel * tuning.TicksPerSecond) + 2;
        }

        public PoolTuning Tuning { get; }
        public PoolTable Table { get; }
        public Rack Rack { get; }
        public bool HasCats { get; }

        /// <summary>흰 공까지 센 공의 수.</summary>
        public int BallCount => Rack.BallCount + 1;

        /// <summary>한 틱의 초.</summary>
        public double TickTime { get; }

        /// <summary>한 샷이 구를 수 있는 가장 많은 틱.</summary>
        public int MaxTicks { get; }

        public double ReachOf(int side) => _reaches[side];
    }
}
