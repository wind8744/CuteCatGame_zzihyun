using System;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Editor
{
    /// <summary>연습에서 이어지는 첫 판의 첫 샷 (M2 §5.8): 초보 대역이 제 눈으로 고른 샷이 되는 비율과, 처음 선 그대로 쳐서 되는 비율.</summary>
    internal sealed class CaromFirstShot
    {
        private readonly CaromHand _hand;
        private readonly CaromMatch _match;
        private readonly CaromTrial _trial;
        private readonly CaromPreview _preview;
        private readonly CaromBot _novice;
        private PoolRandom _random;

        public CaromFirstShot(CaromData data, CaromGame game, ulong seed)
        {
            CaromSetup setup = data.Setup(data.Rival("Mochi"), game, 0);
            CaromPerson novice = CaromPerson.Novice(data);
            _hand = novice.Hand;
            _novice = new CaromBot(setup, novice.StyleIn(game), _hand, data.Normal);
            _match = new CaromMatch(setup);
            _trial = new CaromTrial(setup);
            _preview = new CaromPreview(setup);
            _random = new PoolRandom(seed);
            _match.Open(seed, 0);
        }

        public CaromMatch Match => _match;
        public CaromTrial Trial => _trial;
        public CaromPreview Preview => _preview;

        /// <summary>초보 대역이 고른 샷이 그 손으로 되는 비율 (%).</summary>
        public double ByNovice(int shots) => Rate(_novice.ChooseShot(_match).Shot, shots);

        /// <summary>놓인 선 그대로 여러 세기로 쳐서 되는 비율 (%).</summary>
        public double Untouched(int shots)
        {
            const double Least = 0.2;
            (double x, double y) = Start();
            double made = 0.0;
            for (int i = 0; i < shots; i++) made += Rate(CaromShot.Toward(x, y, Least + (1.0 - Least) * _random.Next()), 1);
            return made / shots;
        }

        /// <summary>그 샷을 초보의 손으로 쳐서 되는 비율 (%).</summary>
        public double Rate(in CaromShot shot, int shots)
        {
            _preview.Compute(_match, shot);
            double x = _preview.PointX(_preview.GhostIndex) - _preview.PointX(0);
            double y = _preview.PointY(_preview.GhostIndex) - _preview.PointY(0);
            double far = Math.Sqrt(x * x + y * y);
            int made = 0;
            for (int i = 0; i < shots; i++) if (_trial.Scores(_match, _hand.Tremble(shot, far, _match.Setup.Tuning, ref _random))) made++;
            return 100.0 * made / shots;
        }

        /// <summary>판이 열릴 때의 선: 가장 가까운 빨간 공의 한가운데다 (CaromPlay 와 같다).</summary>
        public (double X, double Y) Start()
        {
            CaromBalls balls = _match.Balls;
            double least = double.PositiveInfinity;
            (double X, double Y) start = (0.0, 1.0);
            for (int ball = CaromBalls.FirstRed; ball < balls.Count; ball++)
            {
                double x = balls.X(ball) - balls.X(0);
                double y = balls.Y(ball) - balls.Y(0);
                double squared = x * x + y * y;
                if (squared >= least) continue;
                least = squared;
                start = (x, y);
            }

            return start;
        }
    }
}
