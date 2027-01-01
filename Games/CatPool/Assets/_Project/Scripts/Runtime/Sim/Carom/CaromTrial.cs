using System;

namespace CatGames.CatPool.Sim
{
    /// <summary>머릿속의 샷: 본게임과 같은 SpinRoller 로 점수인지만 알 때까지 굴린다. 판은 그대로다. 만든 뒤에는 할당하지 않는다.</summary>
    public sealed class CaromTrial
    {
        private readonly CaromSetup _setup;
        private readonly SpinRoller _roller;

        public CaromTrial(CaromSetup setup)
        {
            _setup = setup;
            _roller = new SpinRoller(setup);
        }

        /// <summary>마지막에 굴린 샷이 처음, 둘째로 맞힌 공.</summary>
        public int First => _roller.Judge.First;
        public int Second => _roller.Judge.Second;

        /// <summary>마지막에 굴린 샷이 그때까지 센 쿠션.</summary>
        public int Cushions => _roller.Judge.Cushions;

        /// <summary>Look 이 그친 때의 내 공의 자리와 빠르기.</summary>
        public double X { get; private set; }
        public double Y { get; private set; }
        public double VelocityX { get; private set; }
        public double VelocityY { get; private set; }

        /// <summary>지금 판에서 Shooter 가 이렇게 치면 점수인가.</summary>
        public bool Scores(CaromMatch match, in CaromShot shot)
        {
            Strike(match, shot);
            return _roller.RunToVerdict();
        }

        /// <summary>첫 공 뒤로 내 공이 sees 만큼 갈 때까지만 굴린다. 첫 공까지는 다 본다.</summary>
        public CaromSight Look(CaromMatch match, in CaromShot shot, double sees)
        {
            Strike(match, shot);
            CaromJudge judge = _roller.Judge;
            int cue = _roller.Cue;
            double x = _roller.Balls.Xs[cue];
            double y = _roller.Balls.Ys[cue];
            double gone = 0.0;
            for (int tick = 1; tick <= _setup.MaxTicks && gone < sees && _roller.Step(tick, null); tick++)
            {
                if (judge.IsDecided || judge.IsPoint) return judge.IsPoint ? CaromSight.Made : CaromSight.Missed;
                double nextX = _roller.Balls.Xs[cue];
                double nextY = _roller.Balls.Ys[cue];
                if (judge.First != CaromBalls.None) gone += Math.Sqrt((nextX - x) * (nextX - x) + (nextY - y) * (nextY - y));
                x = nextX;
                y = nextY;
            }

            X = x;
            Y = y;
            _roller.VelocityOf(cue, out double velocityX, out double velocityY);
            VelocityX = velocityX;
            VelocityY = velocityY;
            return CaromSight.Beyond;
        }

        private void Strike(CaromMatch match, in CaromShot shot)
        {
            int side = match.Shooter;
            _roller.Balls.CopyFrom(match.Balls);
            _roller.Strike(side, shot, match.HeldBy(1 - side), match.SeatOf(side));
        }
    }
}
