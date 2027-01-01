using System;

namespace CatGames.CatPool.Sim
{
    /// <summary>옆 당구대 한 판의 약속: 수치, 당구대, 놀이, 편마다의 목표 점수, 삼구의 쿠션 수. 바뀌지 않아서 판과 봇, 미리보기가 함께 쓴다.</summary>
    public sealed class CaromSetup
    {
        private const int FourBalls = 4;
        private const int ThreeBalls = 3;

        // 위아래 회전까지 넣은 가장 큰 힘이 모두 구름이 되면 친 빠르기보다 이만큼은 더 빠르지 않다
        private const double MostRollShare = 1.1;

        private readonly int[] _targets;

        /// <param name="cushions">삼구에서 둘째 공까지 맞힐 쿠션의 수. 사구에서는 쓰지 않는다.</param>
        public CaromSetup(CaromTuning tuning, CaromTable table, CaromGame game, int target0, int target1, int cushions)
        {
            if (target0 <= 0 || target1 <= 0) throw new ArgumentException("목표 점수는 1 부터다");
            if (game == CaromGame.Three && cushions <= 0) throw new ArgumentException("삼구에는 쿠션 수가 있어야 한다");
            Tuning = tuning;
            Table = table;
            Game = game;
            Cushions = game == CaromGame.Three ? cushions : 0;
            _targets = new[] { target0, target1 };
            TickTime = 1.0 / tuning.TicksPerSecond;

            // 구르는 공은 구름 마찰보다 느리게 줄지 않는다. 그러니 가장 센 샷도 이 안에 멎는다.
            MaxTicks = (int)Math.Floor(MostRollShare * tuning.TopSpeed / (tuning.RollFriction * tuning.Gravity) * tuning.TicksPerSecond) + 2;
        }

        public CaromTuning Tuning { get; }
        public CaromTable Table { get; }
        public CaromGame Game { get; }

        /// <summary>둘째 공까지 맞힐 쿠션의 수. 사구면 0 이다.</summary>
        public int Cushions { get; }
        public int BallCount => Game == CaromGame.Four ? FourBalls : ThreeBalls;

        /// <summary>한 틱의 초.</summary>
        public double TickTime { get; }

        /// <summary>한 샷이 구를 수 있는 가장 많은 틱.</summary>
        public int MaxTicks { get; }

        public int TargetOf(int side) => _targets[side];
    }
}
