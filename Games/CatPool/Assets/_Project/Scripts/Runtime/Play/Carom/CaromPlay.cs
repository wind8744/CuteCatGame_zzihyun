using System;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Data;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Play
{
    /// <summary>
    /// 옆 당구대의 한 판을 때에 맞춰 튼다 (M2 §5.7). 치는 순간 결과는 이미 CaromMatch 에 다 있고, 여기서는 그 기록을 흘리며 화면이 지금 보일 것(공, 점수, 앞발)을 준다.
    /// 규칙은 하나도 셈하지 않는다. Unity 의 화면을 몰라서 화면 없이도 끝까지 돈다. Tick 은 할당하지 않는다.
    /// </summary>
    public sealed class CaromPlay
    {
        public const int Me = 0;
        public const int Rival = 1;

        // 당기기 전의 선은 이 세기로 굴린 길이다 (M2 §5.5)
        private const double RestingPower = 0.5;

        // 앞발이 공에 닿는 때와 공을 다 끌어온 때 (한 앞발이 나와 있는 동안의 몫)
        private const double PawTouch = 0.35;
        private const double PawDone = 0.8;

        // 상대가 놓친 뒤 이만큼 (그 때의 몫) 은 그대로 있다가 옮긴다. 남은 때가 옮겨 앉는 움직임이다.
        private const double SitShare = 0.4;

        private readonly CaromFeelAsset _feel;
        private readonly PoolFeelAsset _hurry;
        private readonly int[] _scores = new int[CaromMatch.Sides];
        private readonly bool[] _hasPawed = new bool[CaromMatch.Sides];
        private readonly CaromMatch _trial;
        private bool _showsRecord;
        private int _nextEvent;
        private int _first;
        private int _second;
        private bool _hasTouchedRival;
        private bool _hasRivalSat;

        // 치는 순간에 기다리던 고양이가 잡고 있던 공. 친 뒤의 판은 이미 다음 앞발까지 가 있다.
        private int _heldAtShot;
        private CaromBotShot _chosen;
        private CaromShot _rivalShot;
        private double _power;
        private double _tipX;
        private double _tipY;

        public CaromPlay(CaromSetup setup, CaromRivalMind mind, CaromFeelAsset feel, PoolFeelAsset hurry)
        {
            Setup = setup;
            Mind = mind;
            _feel = feel;
            _hurry = hurry;
            Match = new CaromMatch(setup);
            Record = new CaromRecord(setup);
            Preview = new CaromPreview(setup);
            _trial = new CaromMatch(setup);
        }

        /// <summary>일이 일어난 바로 그때 온다.</summary>
        public event Action<CaromMoment> Happened;

        public CaromSetup Setup { get; }
        public CaromRivalMind Mind { get; }

        /// <summary>규칙의 판. 샷을 치는 순간 멎은 뒤까지 가 있다. 화면은 공과 점수를 여기가 아니라 아래에서 읽는다.</summary>
        public CaromMatch Match { get; }
        public CaromRecord Record { get; }

        /// <summary>지금의 겨눔선. HasLine 일 때만 뜻이 있다.</summary>
        public CaromPreview Preview { get; }
        public CaromStage Stage { get; private set; }

        /// <summary>이 때가 시작하고 흐른 초.</summary>
        public double StageTime { get; private set; }

        /// <summary>보기만 한 초: 겨누기와 자리 고르기가 아닌 때를 모두 더한 것.</summary>
        public double WatchTime { get; private set; }

        /// <summary>마지막 Tick 에서 공이 구른 초. 빨리 감으면 길다. 구르는 때가 아니면 0 이다.</summary>
        public double Rolled { get; private set; }
        public bool HasLine => Stage == CaromStage.Aim || Stage == CaromStage.RivalAim;
        public double AimX { get; private set; }
        public double AimY { get; private set; }

        /// <summary>지금 누구의 차례인가. 구르고 멎고 옮겨 앉는 동안은 아직 친 쪽의 차례다.</summary>
        public int Turn => Stage == CaromStage.Roll || Stage == CaromStage.Hush ? Match.LastShot.Shooter : Stage == CaromStage.RivalSeat ? Rival : Match.Shooter;

        /// <summary>자리를 고르며 누르고 있는 자리. 없으면 NoSeat 다.</summary>
        public int HeldSeat { get; private set; } = CaromMatch.NoSeat;

        /// <summary>누르고 있는 자리에 앉으면 되는 판. HeldSeat 가 있을 때만 뜻이 있다.</summary>
        public CaromMatch Trial => _trial;

        /// <summary>지금 화면에 보일 점수.</summary>
        public int ScoreOf(int side) => _scores[side];

        /// <summary>화면에서 그 편이 앉아 있는 자리. 자리를 누르고 있으면 그 자리다.</summary>
        public int SeatOf(int side) => side == Me && HeldSeat != CaromMatch.NoSeat ? HeldSeat : Match.SeatOf(side);

        /// <summary>겨누는 동안 기다리는 고양이가 잡은 공 (사구). 먼저 맞혀야 한다. 겨누는 때가 아니거나 없으면 None 이다.</summary>
        public int HeldBall => HasLine || Stage == CaromStage.RivalThink ? Match.HeldBy(1 - Match.Shooter) : CaromBalls.None;

        /// <summary>구르는 동안, 치는 순간에 잡혀 있던 공.</summary>
        public int HeldAtShot => _heldAtShot;

        /// <summary>구르는 동안 친 공이 닿은 첫 공과 둘째 공 (지금까지). 없으면 None 이다.</summary>
        public int FirstTouched => _first;
        public int SecondTouched => _second;

        public void BallAt(int ball, out double x, out double y)
        {
            if (_showsRecord)
            {
                Record.PositionAt(ball, RecordTime, out x, out y);
                return;
            }

            CaromMatch shown = Stage == CaromStage.Seat && HeldSeat != CaromMatch.NoSeat ? _trial : Match;
            x = shown.Balls.X(ball);
            y = shown.Balls.Y(ball);
            bool isPulled = Stage == CaromStage.Opening || Stage == CaromStage.Paws || (Stage == CaromStage.RivalSeat && _hasRivalSat);
            if (!isPulled) return;

            // 판의 공은 이미 끌려온 자리에 있다. 앞발이 아직 못 끈 만큼을 뺀다.
            for (int side = 0; side < CaromMatch.Sides; side++)
            {
                CaromPull pull = Match.PullOf(side);
                if (pull.Ball != ball) continue;
                double left = 1.0 - DragOf(side);
                x -= (pull.ToX - pull.FromX) * left;
                y -= (pull.ToY - pull.FromY) * left;
            }
        }

        /// <summary>그때의 도는 빠르기 (rad/s, CaromRecord.SpinAt 과 같은 축). 구르는 때가 아니면 0 이다.</summary>
        public void SpinOf(int ball, out double x, out double y, out double z)
        {
            x = 0.0;
            y = 0.0;
            z = 0.0;
            if (Stage == CaromStage.Roll) Record.SpinAt(ball, RecordTime, out x, out y, out z);
        }

        /// <summary>그 편의 앞발이 나와서 거둘 때까지 0–1. 앞발의 때가 아니면 0 이다.</summary>
        public double PawOf(int side)
        {
            if (Stage != CaromStage.Paws) return 0.0;
            double lag = side == Match.FirstPaw ? 0.0 : _feel.PawLag;
            return Math.Max(0.0, Math.Min(1.0, (StageTime - lag) / (_feel.Paws - _feel.PawLag)));
        }

        /// <summary>그 편의 앞발이 공을 끌어온 몫 0–1.</summary>
        public double DragOf(int side)
        {
            double share = Math.Max(0.0, Math.Min(1.0, (PawOf(side) - PawTouch) / (PawDone - PawTouch)));
            return share * share * (3.0 - 2.0 * share);
        }

        /// <summary>앞발을 다 뻗어 공에 닿기까지의 몫 0–1. 닿은 뒤에는 1 이다.</summary>
        public double ReachOf(int side) => Math.Min(1.0, PawOf(side) / PawTouch);

        /// <summary>상대의 눈길: 다음에 정말 칠 샷. 첫 공과 둘째 공이 거기 있다. 보여 줄 때가 아니거나 아직 모르면 false 다.</summary>
        public bool TryGetLook(out CaromBotShot look)
        {
            look = _chosen;
            if (Stage == CaromStage.Seat) return Mind.TryGetLook(SeatOf(Me), out look);
            return Stage == CaromStage.RivalAim;
        }

        public void Open(ulong seed, int first)
        {
            Match.Open(seed, first);
            WatchTime = 0.0;
            HeldSeat = CaromMatch.NoSeat;
            _showsRecord = false;
            _heldAtShot = CaromBalls.None;
            ForgetTouches();
            for (int side = 0; side < CaromMatch.Sides; side++) _scores[side] = Match.ScoreOf(side);
            Enter(CaromStage.Opening);
            Foresee();
            Tell(new CaromMoment(CaromMomentKind.Opened, first));
        }

        /// <summary>때를 흘린다. isFast 면 구르는 동안과 상대의 차례가 빨라진다.</summary>
        public void Tick(double seconds, bool isFast = false)
        {
            bool isMine = Stage == CaromStage.Aim || Stage == CaromStage.Seat;
            if (!isMine && Stage != CaromStage.Over) WatchTime += seconds;
            double passed = seconds * RateOf(isFast);
            StageTime += passed;
            Rolled = Stage == CaromStage.Roll ? passed : 0.0;
            switch (Stage)
            {
                case CaromStage.Opening:
                    if (StageTime >= _feel.Opening) AskPaws();
                    break;
                case CaromStage.Roll:
                    TellRolled();
                    if (StageTime < Record.Duration) break;
                    Enter(CaromStage.Hush);
                    Tell(new CaromMoment(CaromMomentKind.Hushed, Match.LastShot.Shooter));
                    break;
                case CaromStage.Hush:
                    if (StageTime >= _feel.Hush) FinishShot();
                    break;
                case CaromStage.RivalSeat:
                    if (!_hasRivalSat && StageTime >= _feel.RivalSeat * SitShare && Mind.TryGetSeat(out int seat))
                    {
                        _hasRivalSat = true;
                        TakeSeat(seat);
                    }

                    if (_hasRivalSat && StageTime >= _feel.RivalSeat) AskPaws();
                    break;
                case CaromStage.Paws:
                    TellPaws();
                    if (StageTime >= _feel.Paws) StartTurn();
                    break;
                case CaromStage.RivalThink:
                    if (!Mind.TryGetShot(out _chosen, out _rivalShot)) break;

                    // 선은 고른 샷이다. 떨린 손의 샷을 그리면 손의 오차가 "예고와 다른 데를 겨눈다" 로 보인다. 빗나가는 것은 친 뒤에 보인다.
                    AimX = _chosen.Shot.DirectionX;
                    AimY = _chosen.Shot.DirectionY;
                    Preview.Compute(Match, _chosen.Shot);
                    Enter(CaromStage.RivalAim);
                    break;
                case CaromStage.RivalAim:
                    if (StageTime >= _feel.RivalAim) Strike(_rivalShot);
                    break;
            }
        }

        /// <summary>겨눔을 그쪽으로 돌린다. 내가 겨눌 때가 아니거나 길이가 없으면 그대로다.</summary>
        public void Aim(double x, double y)
        {
            double length = Math.Sqrt(x * x + y * y);
            if (Stage != CaromStage.Aim || !(length > 0.0)) return;
            AimX = x / length;
            AimY = y / length;
            Look();
        }

        /// <summary>당점을 정한다 (원판 안의 두 수). 선이 바로 휜다.</summary>
        public void SetTip(double x, double y)
        {
            if (Stage != CaromStage.Aim || (x == _tipX && y == _tipY)) return;
            _tipX = x;
            _tipY = y;
            Look();
        }

        /// <summary>지금 당긴 세기. 0 이면 당기지 않는 것이고 선은 보통 세기의 길이다.</summary>
        public void SetPower(double power)
        {
            if (Stage != CaromStage.Aim || power == _power) return;
            _power = power;
            Look();
        }

        /// <summary>지금 겨눈 쪽으로, 지금의 당점으로 친다.</summary>
        public bool Shoot(double power)
        {
            if (Stage != CaromStage.Aim || !(power > 0.0)) return false;
            Strike(CaromShot.Toward(AimX, AimY, Math.Max(Setup.Tuning.LeastPower, power), _tipX, _tipY));
            return true;
        }

        /// <summary>그 자리를 누르고 있다: 앉으면 어떻게 될지를 보인다. 앉을 수 없는 자리면 놓은 것이다.</summary>
        public void HoldSeat(int seat)
        {
            int held = Stage == CaromStage.Seat && Match.CanSit(seat) ? seat : CaromMatch.NoSeat;
            if (held == HeldSeat) return;
            HeldSeat = held;
            if (held == CaromMatch.NoSeat) return;
            _trial.CopyFrom(Match);
            _trial.Sit(held);
        }

        /// <summary>앉고 차례를 넘긴다.</summary>
        public bool Sit(int seat)
        {
            if (Stage != CaromStage.Seat || !Match.CanSit(seat)) return false;
            HeldSeat = CaromMatch.NoSeat;
            TakeSeat(seat);
            AskPaws();
            return true;
        }

        private double RecordTime => Stage == CaromStage.Roll ? Math.Min(StageTime, Record.Duration) : Record.Duration;

        // 상대의 샷은 점수가 정해진 뒤에는 볼 것이 없다 (M2 §5.7). 내 샷은 끝까지 제 빠르기다.
        private double RateOf(bool isFast)
        {
            switch (Stage)
            {
                case CaromStage.Aim:
                case CaromStage.Seat:
                case CaromStage.Over:
                    return 1.0;
                case CaromStage.Hush:
                case CaromStage.Paws:
                    return isFast ? _hurry.FastRest : 1.0;
                case CaromStage.Roll:
                    bool isDecided = Match.LastShot.Shooter == Rival && StageTime >= Match.LastShot.DecidedAt;
                    return Math.Max(isFast ? _hurry.Fast : 1.0, isDecided ? _feel.DecidedFast : 1.0);
                default:
                    return isFast ? _hurry.Fast : 1.0;
            }
        }

        private void Enter(CaromStage stage)
        {
            Stage = stage;
            StageTime = 0.0;
        }

        private void Strike(in CaromShot shot)
        {
            int side = Match.Shooter;
            int ball = CaromBalls.OwnOf(side);
            double x = Match.Balls.X(ball);
            double y = Match.Balls.Y(ball);
            _heldAtShot = Match.HeldBy(1 - side);
            Match.Shoot(shot, Record);
            _showsRecord = true;
            _nextEvent = 0;
            ForgetTouches();
            Enter(CaromStage.Roll);
            Foresee();
            Tell(new CaromMoment(CaromMomentKind.Struck, side, ball, CaromBalls.None, x, y, shot.Power * Setup.Tuning.TopSpeed));
        }

        private void ForgetTouches()
        {
            _first = CaromBalls.None;
            _second = CaromBalls.None;
            _hasTouchedRival = false;
        }

        // 다음에 필요한 답을 구르는 동안 미리 묻는다. 그래서 상대의 생각이 기다림이 되지 않는다.
        private void Foresee()
        {
            if (Match.Phase == CaromPhase.Seat)
            {
                if (Match.Shooter == Rival) Mind.AskSeat(Match);
                else Mind.AskLooks(Match);
            }
            else if (Match.Phase == CaromPhase.Shot && Match.Shooter == Rival)
            {
                Mind.AskShot(Match);
            }
        }

        private void TellRolled()
        {
            while (_nextEvent < Record.EventCount)
            {
                ref readonly CaromEvent happened = ref Record.EventAt(_nextEvent);
                if (happened.Time > StageTime) return;
                _nextEvent++;
                int side = Match.LastShot.Shooter;
                bool isCushion = happened.Kind == CaromEventKind.Cushion;
                double x = isCushion ? happened.X : (happened.X + happened.OtherX) * 0.5;
                double y = isCushion ? happened.Y : (happened.Y + happened.OtherY) * 0.5;
                Tell(new CaromMoment(isCushion ? CaromMomentKind.CushionHit : CaromMomentKind.BallHit, side, happened.Ball, happened.Other, x, y, happened.Speed));
                if (!isCushion && (happened.Ball == Record.Cue || happened.Other == Record.Cue)) TellTouch(side, happened.Ball == Record.Cue ? happened.Other : happened.Ball, x, y);
            }
        }

        // 친 공이 다른 공에 닿았다. 점수는 규칙이 이미 정했고, 여기서는 그것이 눈에 보이는 때를 고른다.
        // 둘 다 맞혔어도 그 뒤에 상대 공을 건드릴 샷이면 점수가 났다고 말하지 않는다.
        private void TellTouch(int side, int ball, double x, double y)
        {
            if (!CaromBalls.IsRed(ball) && Setup.Game == CaromGame.Four)
            {
                if (_hasTouchedRival) return;
                _hasTouchedRival = true;
                Tell(new CaromMoment(CaromMomentKind.RivalTouched, side, ball, CaromBalls.None, x, y));
                return;
            }

            if (_first == CaromBalls.None)
            {
                _first = ball;
                bool isWrong = _heldAtShot != CaromBalls.None && ball != _heldAtShot;
                Tell(new CaromMoment(isWrong ? CaromMomentKind.WrongFirst : CaromMomentKind.First, side, ball, CaromBalls.None, x, y));
                return;
            }

            if (_second != CaromBalls.None || ball == _first) return;
            _second = ball;
            if (!Match.LastShot.IsPoint) return;
            _scores[side]++;
            Tell(new CaromMoment(CaromMomentKind.Scored, side, ball, CaromBalls.None, x, y));
        }

        private void FinishShot()
        {
            _showsRecord = false;
            if (Match.Phase == CaromPhase.Over)
            {
                Enter(CaromStage.Over);
                Tell(new CaromMoment(CaromMomentKind.Won, Match.Winner));
                return;
            }

            if (Match.Phase != CaromPhase.Seat)
            {
                AskPaws();
                return;
            }

            bool isMine = Match.Shooter == Me;
            _hasRivalSat = false;
            Enter(isMine ? CaromStage.Seat : CaromStage.RivalSeat);
            if (isMine) Tell(new CaromMoment(CaromMomentKind.SeatAsked, Me));
        }

        private void TakeSeat(int seat)
        {
            int side = Match.Shooter;
            int before = Match.SeatOf(side);
            Match.Sit(seat);
            Foresee();
            Tell(new CaromMoment(CaromMomentKind.Seated, side, CaromBalls.None, before));
        }

        private void AskPaws()
        {
            Array.Clear(_hasPawed, 0, _hasPawed.Length);
            Enter(CaromStage.Paws);
        }

        private void TellPaws()
        {
            for (int side = 0; side < CaromMatch.Sides; side++)
            {
                if (_hasPawed[side] || PawOf(side) < PawTouch) continue;
                _hasPawed[side] = true;
                CaromPull pull = Match.PullOf(side);
                if (pull.Ball != CaromBalls.None) Tell(new CaromMoment(CaromMomentKind.Pawed, side, pull.Ball, CaromBalls.None, pull.FromX, pull.FromY));
            }
        }

        private void StartTurn()
        {
            if (Match.Shooter == Rival)
            {
                Enter(CaromStage.RivalThink);
                return;
            }

            Enter(CaromStage.Aim);
            _power = 0.0;
            _tipX = 0.0;
            _tipY = 0.0;
            AimAtNearest();
            Tell(new CaromMoment(CaromMomentKind.AimAsked, Me));
        }

        // 선은 늘 어딘가를 가리키고 있다. 가장 가까운 빨간 공에서 시작한다.
        private void AimAtNearest()
        {
            CaromBalls balls = Match.Balls;
            int cue = CaromBalls.OwnOf(Match.Shooter);
            double least = double.PositiveInfinity;
            double aimX = 0.0;
            double aimY = 1.0;
            for (int ball = CaromBalls.FirstRed; ball < balls.Count; ball++)
            {
                double dx = balls.X(ball) - balls.X(cue);
                double dy = balls.Y(ball) - balls.Y(cue);
                double squared = dx * dx + dy * dy;
                if (squared >= least) continue;
                least = squared;
                aimX = dx;
                aimY = dy;
            }

            Aim(aimX, aimY);
        }

        private void Look()
        {
            double power = _power > 0.0 ? Math.Max(Setup.Tuning.LeastPower, _power) : RestingPower;
            Preview.Compute(Match, CaromShot.Toward(AimX, AimY, power, _tipX, _tipY));
        }

        private void Tell(in CaromMoment moment)
        {
            Happened?.Invoke(moment);
        }
    }
}
