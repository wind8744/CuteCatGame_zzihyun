using System;

namespace CatGames.CatPool.Sim
{
    /// <summary>
    /// 겨눔선 (허브 §6.4): 흰 공의 길을 첫 충돌까지, 그리고 거기서 갈라지는 두 길이나 튕긴 뒤를 짧게. 본게임과 같은 Roller 로 셈한다.
    /// 세기는 받지 않는다: 첫 충돌의 자리와 갈라지는 방향은 세기와 상관이 없고, 멎을 자리는 보여 주지 않는다.
    /// 한 번 만들어 다시 쓴다. Compute 는 할당하지 않는다.
    /// </summary>
    public sealed class ShotPreview
    {
        private readonly MatchSetup _setup;
        private readonly Roller _roller;

        public ShotPreview(MatchSetup setup)
        {
            _setup = setup;
            _roller = new Roller(setup);
        }

        /// <summary>흰 공이 처음 닿는 것. 공, 쿠션, 앉은 고양이, 자는 고양이, 열린 구멍 가운데 하나다.</summary>
        public ShotEventKind Hit { get; private set; }

        /// <summary>처음 닿는 공, 구멍, 자는 고양이의 번호.</summary>
        public int HitIndex { get; private set; }

        /// <summary>그때 흰 공의 중심 (유령 공의 자리).</summary>
        public double GhostX { get; private set; }
        public double GhostY { get; private set; }

        /// <summary>닿은 뒤 흰 공이 가는 짧은 선의 끝. 구멍에 빠지면 유령 공의 자리다.</summary>
        public double CueEndX { get; private set; }
        public double CueEndY { get; private set; }

        /// <summary>맞은 공이 가는 짧은 선의 끝. 시작은 그 공의 자리다. 공에 닿을 때만 뜻이 있다.</summary>
        public double ObjectEndX { get; private set; }
        public double ObjectEndY { get; private set; }

        /// <summary>지금 판에서 그 방향으로 칠 때의 선을 셈한다. 방향의 길이는 1 이 아니어도 된다.</summary>
        public void Compute(PoolMatch match, double directionX, double directionY)
        {
            BallSet balls = _roller.Balls;
            balls.CopyFrom(match.Balls);
            double speed = _setup.Tuning.MaxSpeed;
            _roller.Strike(Shot.Toward(directionX, directionY, speed), match.SeatOf(0), match.SeatOf(1));
            _roller.Move(_roller.FindFirst((_setup.Table.Width + _setup.Table.Length) / speed));
            Hit = _roller.FoundKind;
            HitIndex = _roller.FoundOther;
            GhostX = balls.X(BallSet.Cue);
            GhostY = balls.Y(BallSet.Cue);
            CueEndX = GhostX;
            CueEndY = GhostY;
            _roller.Resolve();
            if (Hit == ShotEventKind.Pocketed) return;
            if (Hit != ShotEventKind.Ball)
            {
                RunCue(BallSet.None, _setup.Tuning.PreviewBounce);
                return;
            }

            // 두 공이 나눠 갖는 빠르기의 비로 길이를 나눈다. 얇게 맞을수록 맞은 공의 선이 짧다.
            _roller.VelocityOf(BallSet.Cue, out double cueX, out double cueY);
            double cueSpeed = _roller.SpeedOf(BallSet.Cue);
            double objectSpeed = _roller.SpeedOf(HitIndex);
            double perSpeed = _setup.Tuning.PreviewSplit / (cueSpeed + objectSpeed);
            _roller.VelocityOf(HitIndex, out double objectX, out double objectY);
            double run = _roller.FreeRun(HitIndex, BallSet.Cue, objectSpeed * perSpeed);
            ObjectEndX = balls.X(HitIndex) + objectX / objectSpeed * run;
            ObjectEndY = balls.Y(HitIndex) + objectY / objectSpeed * run;
            if (cueSpeed <= 0.0) return;
            _roller.Strike(Shot.Toward(cueX, cueY, cueSpeed), match.SeatOf(0), match.SeatOf(1));
            RunCue(HitIndex, cueSpeed * perSpeed);
        }

        private void RunCue(int ignored, double longest)
        {
            _roller.VelocityOf(BallSet.Cue, out double x, out double y);
            double speed = _roller.SpeedOf(BallSet.Cue);
            if (speed <= 0.0) return;
            double run = _roller.FreeRun(BallSet.Cue, ignored, longest);
            CueEndX = GhostX + x / speed * run;
            CueEndY = GhostY + y / speed * run;
        }
    }
}
