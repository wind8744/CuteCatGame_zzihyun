using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Bots
{
    /// <summary>옆 당구대의 상대 하나 (M2 §4): 고양이, 손의 배율, 놀이마다의 버릇과 목표, 내 목표의 세 칸. 바뀌지 않는다.</summary>
    public sealed class CaromRival
    {
        /// <summary>놀이마다의 칸의 수: 한 점 받고, 똑같이, 한 점 접어 주고.</summary>
        public const int Steps = 3;

        private readonly CaromStyle[] _styles;
        private readonly int[] _targets;
        private readonly int[][] _steps;

        internal CaromRival(string cat, double handScale, CaromStyle[] styles, int[] targets, int[][] steps, int cushions)
        {
            Cat = cat;
            HandScale = handScale;
            _styles = styles;
            _targets = targets;
            _steps = steps;
            Cushions = cushions;
        }

        /// <summary>로스터의 이름.</summary>
        public string Cat { get; }

        /// <summary>보통 손의 오차에 곱하는 배율. 난이도는 이것 하나로 맞춘다.</summary>
        public double HandScale { get; }

        /// <summary>삼구에서 둘째 공까지 맞힐 쿠션의 수. 둘 다에게 같다.</summary>
        public int Cushions { get; }

        public CaromStyle StyleIn(CaromGame game) => _styles[(int)game];

        /// <summary>이 상대의 목표 점수.</summary>
        public int TargetIn(CaromGame game) => _targets[(int)game];

        /// <summary>그 칸에서 나의 목표 점수. 칸은 0부터다.</summary>
        public int MyTargetIn(CaromGame game, int step) => _steps[(int)game][step];

        /// <summary>사람이 0번, 이 상대가 1번 편인 판의 약속.</summary>
        public CaromSetup ToSetup(CaromTuning tuning, CaromTable table, CaromGame game, int step)
        {
            return new CaromSetup(tuning, table, game, MyTargetIn(game, step), TargetIn(game), Cushions);
        }
    }
}
