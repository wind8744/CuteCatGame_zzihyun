using System;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Data;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Play
{
    /// <summary>
    /// 옆 당구대의 한 판을 때에 맞춰 튼다 (M2 §5.7). 치는 순간 결과는 이미 CaromMatch 에 다 있고, 여기서는 그 기록을 흘리며 화면이 지금 보일 것(공, 점수, 앞발)을 준다.
    /// 연습(M2 §5.8)도 이것이 튼다: 상대가 없고, 가르치지 않는 것은 잠겨 있고, 못 맞히면 같은 배치가 다시 놓인다.
    /// 둘이서 (M2 §5.11) 도 이것이 튼다: 상대의 머리가 없고, 차례가 바뀔 때마다 폰을 넘긴다.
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

        // 세기를 이만큼 나누어 올려 본다
        private const int SoftLooks = 3;

        private const CaromControl AllControls = CaromControl.Aim | CaromControl.Power | CaromControl.Tip | CaromControl.Seat;

        private readonly CaromFeelAsset _feel;
        private readonly PoolFeelAsset _hurry;
        private readonly int[] _scores = new int[CaromMatch.Sides];
        private readonly bool[] _hasPawed = new bool[CaromMatch.Sides];
        private readonly CaromMatch _trial;

        // 내가 놓친 샷을 세기만 올려 다시 굴려 보는 판: 치기 바로 앞의 판이다
        private readonly CaromMatch _struckOn;
        private readonly CaromTrial _stronger;
        private CaromShot _struck;
        private int _softLooksLeft;
        private bool _showsRecord;
        private int _nextEvent;
        private int _first;
        private int _second;
        private bool _hasTouchedRival;
        private bool _hasRivalSat;

        // 적어 둔 판을 이었고 아직 아무도 앉지 않았다
        private bool _isBack;

        // 삼구의 상대가 이번 샷을 겨누며 자리를 옮겼나
        private bool _isHopping;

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
            _struckOn = new CaromMatch(setup);
            _stronger = new CaromTrial(setup);
        }

        /// <summary>연습 하나. 상대는 없다.</summary>
        public CaromPlay(CaromSetup setup, CaromLesson lesson, CaromFeelAsset feel, PoolFeelAsset hurry)
            : this(setup, (CaromRivalMind)null, feel, hurry)
        {
            Lesson = lesson;
        }

        /// <summary>일이 일어난 바로 그때 온다.</summary>
        public event Action<CaromMoment> Happened;

        public CaromSetup Setup { get; }

        /// <summary>상대의 머리. 연습과 둘이서면 null 이다.</summary>
        public CaromRivalMind Mind { get; }

        /// <summary>한 기기에서 둘이 친다. 둘째 편도 사람이라 눈길과 상대의 때가 없다.</summary>
        public bool IsDuo => Mind == null && Lesson == null;

        /// <summary>지금 폰을 쥔 (넘기는 때면 받을) 편: 띠와 당점과 자리가 이 편의 것이다. 둘이서가 아니면 늘 나다.</summary>
        public int Holder => IsDuo ? Match.Shooter : Me;

        /// <summary>지금 배우는 연습. 판이면 null 이다.</summary>
        public CaromLesson Lesson { get; }

        /// <summary>이 연습을 못 맞힌 수.</summary>
        public int Tries { get; private set; }

        /// <summary>방금 놓친 사람의 샷이 세기만 조금 (Feel 의 SoftMore 까지) 더 셌으면 점수였나. 정말로 굴려 본 결과이고, 공이 멎은 때(Hushed)에는 정해져 있다.</summary>
        public bool WasSoft { get; private set; }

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

        /// <summary>내가 지금 그것을 바꿀 수 있나. 겨누는 때가 아니거나 연습이 잠근 것이면 아니다.</summary>
        public bool CanUse(CaromControl control) => Stage == CaromStage.Aim && ((Lesson == null ? AllControls : Lesson.Controls) & control) != 0;

        /// <summary>겨누며 그 자리로 옮겨 앉을 수 있나 (삼구). 지금 자리는 아니다.</summary>
        public bool CanMoveTo(int seat) => Setup.Game == CaromGame.Three && CanUse(CaromControl.Seat) && seat != Match.SeatOf(Holder) && Match.CanSit(seat);

        /// <summary>그 편은 사람이 친다.</summary>
        public bool IsByHand(int side) => side == Me || IsDuo;

        /// <summary>상대가 겨누기 전에 아직 옮겨 앉는 중인가 (삼구).</summary>
        public bool IsHopping => Stage == CaromStage.RivalAim && _isHopping && StageTime < _hurry.Hop;

        /// <summary>구르는 동안과 멎은 바로 뒤, 친 공이 지금까지 센 쿠션.</summary>
        public int CushionsNow { get; private set; }

        /// <summary>자리를 고르며 누르고 있는 자리. 없으면 NoSeat 다.</summary>
        public int HeldSeat { get; private set; } = CaromMatch.NoSeat;

        /// <summary>적어 둔 판을 이은 뒤 처음 고르는 자리인가. 그 판을 연 톡의 둘째가 자리를 골라 버리지 않게 손이 본다.</summary>
        public bool IsBackAtSeat => _isBack && Stage == CaromStage.Seat;

        /// <summary>누르고 있는 자리에 앉으면 되는 판. HeldSeat 가 있을 때만 뜻이 있다.</summary>
        public CaromMatch Trial => _trial;

        /// <summary>지금 화면에 보일 점수.</summary>
        public int ScoreOf(int side) => _scores[side];

        /// <summary>화면에서 그 편이 앉아 있는 자리. 자리를 누르고 있으면 그 자리다.</summary>
        public int SeatOf(int side) => side == Holder && HeldSeat != CaromMatch.NoSeat ? HeldSeat : Match.SeatOf(side);

        /// <summary>겨누는 동안 기다리는 고양이가 잡은 공 (사구). 먼저 맞혀야 한다. 겨누는 때가 아니거나 없으면 None 이다.</summary>
        public int HeldBall => HasLine || Stage == CaromStage.RivalThink || Stage == CaromStage.Pass ? Match.HeldBy(1 - Match.Shooter) : CaromBalls.None;

        /// <summary>자리를 누르고 있을 때, 거기 앉으면 앉은 쪽이 잡을 공 (사구). 다음에 칠 쪽은 그 공부터 맞혀야 한다. 없으면 None 이다.</summary>
        public int HeldIfSeated => Stage == CaromStage.Seat && HeldSeat != CaromMatch.NoSeat ? _trial.HeldBy(Holder) : CaromBalls.None;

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
            if (Stage == CaromStage.Seat && Mind != null) return Mind.TryGetLook(SeatOf(Me), out look);
            return Stage == CaromStage.RivalAim;
        }

        /// <summary>판을 연다.</summary>
        public void Open(ulong seed, int first)
        {
            Match.Open(seed, first);
            Begin();
            Foresee();
            Tell(new CaromMoment(CaromMomentKind.Opened, first));
        }

        /// <summary>적어 둔 판을 이어 간다. 구르던 샷과 앞발은 다시 보이지 않고 그 뒤의 멎은 판에서 시작한다. 이 약속에 맞지 않는 판이면 false 다.</summary>
        public bool TryResume(CaromState state)
        {
            if (!Match.TryRestore(state)) return false;
            Begin();
            if (Match.Phase == CaromPhase.Over)
            {
                Enter(CaromStage.Over);
                Tell(new CaromMoment(CaromMomentKind.Won, Match.Winner));
                return true;
            }

            Foresee();
            _isBack = true;
            if (Match.Phase == CaromPhase.Seat && !IsDuo) AskSeat();
            else if (Match.Phase == CaromPhase.Seat || Match.ShotCount > 0) BeginTurn(true);
            return true;
        }

        /// <summary>폰을 받았다: 이제 이 편이 겨눈다. 자리를 고르던 때에 떠난 판이면 자리부터 고른다. 넘기는 때가 아니면 false 다.</summary>
        public bool TakeOver()
        {
            if (Stage != CaromStage.Pass) return false;
            if (Match.Phase == CaromPhase.Seat) AskSeat();
            else StartTurn();
            return true;
        }

        /// <summary>연습의 배치를 처음 놓는다.</summary>
        public void OpenLesson()
        {
            Tries = 0;
            Match.Lay(Lesson);
            Begin();
            Tell(new CaromMoment(CaromMomentKind.Opened, Me));
        }

        /// <summary>때를 흘린다. isFast 면 구르는 동안과 상대의 차례가 빨라진다.</summary>
        public void Tick(double seconds, bool isFast = false)
        {
            bool isMine = Stage == CaromStage.Aim || Stage == CaromStage.Seat || Stage == CaromStage.Pass;
            if (!isMine && Stage != CaromStage.Over) WatchTime += seconds;
            double passed = seconds * RateOf(isFast);
            StageTime += passed;
            Rolled = Stage == CaromStage.Roll ? passed : 0.0;
            switch (Stage)
            {
                case CaromStage.Opening:
                    if (StageTime >= (Lesson == null ? _feel.Opening : _hurry.LayAgain)) AskPaws();
                    break;
                case CaromStage.Roll:
                    LookIfSoft();
                    TellRolled();
                    if (StageTime < Record.Duration) break;
                    while (_softLooksLeft > 0) LookIfSoft();
                    Enter(CaromStage.Hush);
                    Tell(new CaromMoment(CaromMomentKind.Hushed, Match.LastShot.Shooter));
                    break;
                case CaromStage.Hush:
                    if (StageTime >= HushSeconds) FinishShot();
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
                    if (StageTime >= _feel.Paws) BeginTurn();
                    break;
                case CaromStage.RivalThink:
                    if (!Mind.TryGetShot(out _chosen, out _rivalShot, out int place)) break;

                    // 삼구의 상대는 겨누면서 옮긴다. 뛰는 동안은 겨눔의 때에 든다 (M2 §5.7).
                    _isHopping = place != CaromMatch.NoSeat && place != Match.SeatOf(Rival);
                    if (_isHopping) TakeSeat(place);

                    // 선은 고른 샷이다. 떨린 손의 샷을 그리면 손의 오차가 "예고와 다른 데를 겨눈다" 로 보인다. 빗나가는 것은 친 뒤에 보인다.
                    AimX = _chosen.Shot.DirectionX;
                    AimY = _chosen.Shot.DirectionY;
                    Preview.Compute(Match, _chosen.Shot);
                    Enter(CaromStage.RivalAim);
                    Tell(new CaromMoment(CaromMomentKind.RivalAimed, Rival));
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
            if (!CanUse(CaromControl.Aim) || !(length > 0.0)) return;
            PointAt(x / length, y / length);
        }

        /// <summary>당점을 정한다 (원판 안의 두 수). 선이 바로 휜다.</summary>
        public void SetTip(double x, double y)
        {
            if (!CanUse(CaromControl.Tip) || (x == _tipX && y == _tipY)) return;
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
            Strike(CaromShot.Toward(AimX, AimY, PowerOf(power), _tipX, _tipY));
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

        /// <summary>앉는다. 사구에서는 차례가 넘어가고, 삼구에서는 겨누던 것이 그대로 이어진다.</summary>
        public bool Sit(int seat)
        {
            if (CanMoveTo(seat))
            {
                TakeSeat(seat);
                return true;
            }

            if (Stage != CaromStage.Seat || !Match.CanSit(seat)) return false;
            HeldSeat = CaromMatch.NoSeat;
            TakeSeat(seat);
            AskPaws();
            return true;
        }

        private void Begin()
        {
            WatchTime = 0.0;
            HeldSeat = CaromMatch.NoSeat;
            _isBack = false;
            _showsRecord = false;
            _heldAtShot = CaromBalls.None;
            _isHopping = false;
            ForgetTouches();
            for (int side = 0; side < CaromMatch.Sides; side++) _scores[side] = Match.ScoreOf(side);
            Enter(CaromStage.Opening);
        }

        private void PointAt(double x, double y)
        {
            AimX = x;
            AimY = y;
            Look();
        }

        // 세기를 가르치지 않는 연습에서는 얼마를 당기든 되는 세기 안이다: 바뀌는 것이 하나뿐이라야 그것을 배운다
        private double PowerOf(double pulled)
        {
            double power = Math.Max(Setup.Tuning.LeastPower, pulled);
            if (Lesson == null || (Lesson.Controls & CaromControl.Power) != 0) return power;
            return Math.Max(Lesson.Answer.Power, Math.Min(Lesson.MostPower, power));
        }

        private double RecordTime => Stage == CaromStage.Roll ? Math.Min(StageTime, Record.Duration) : Record.Duration;

        /// <summary>지금 때가 몇 배로 흐르나. 상대의 샷은 점수가 정해진 뒤에는 볼 것이 없어 빨라진다 (M2 §5.7). 사람의 샷은 끝까지 제 빠르기다.</summary>
        /// <param name="isFast">빨리 감는 중인가.</param>
        public double RateOf(bool isFast)
        {
            switch (Stage)
            {
                case CaromStage.Aim:
                case CaromStage.Seat:
                case CaromStage.Pass:
                case CaromStage.Over:
                    return 1.0;
                case CaromStage.Hush:
                case CaromStage.Paws:
                    return isFast ? _hurry.FastRest : 1.0;
                case CaromStage.Roll:
                    bool isDecided = !IsByHand(Match.LastShot.Shooter) && StageTime >= Match.LastShot.DecidedAt;
                    return Math.Max(isFast ? _hurry.Fast : 1.0, isDecided ? _feel.DecidedFast : 1.0);
                default:
                    return isFast ? _hurry.Fast : 1.0;
            }
        }

        // 삼구에서 놓치면 자리 고르기 없이 바로 상대가 겨눈다. 까닭을 읽을 만큼 더 쉰다.
        private double HushSeconds => Lesson == null && Setup.Game == CaromGame.Three && IsByHand(Match.LastShot.Shooter) && !Match.LastShot.IsPoint ? _feel.ReasonHush : _feel.Hush;

        // 상대의 공을 건드렸거나 잡힌 공을 나중에 맞힌 것은 세기의 탓이 아니다. 세기를 안 배우는 연습에서는 얼마를 당기든 되는 세기다.
        private bool CanBeSoft(CaromMiss miss)
        {
            bool isPowerMine = Lesson == null || (Lesson.Controls & CaromControl.Power) != 0;
            return isPowerMine && (miss == CaromMiss.NoBall || miss == CaromMiss.OneBall || miss == CaromMiss.FewCushions);
        }

        // 구르는 동안 한 프레임에 한 번씩만 굴려 본다: 미리보기 한 번의 값이라 화면이 끊기지 않는다
        private void LookIfSoft()
        {
            if (_softLooksLeft == 0) return;
            double more = 1.0 + _feel.SoftMore * (SoftLooks - _softLooksLeft + 1) / SoftLooks;
            _softLooksLeft--;
            if (!_stronger.Scores(_struckOn, CaromShot.Toward(_struck.DirectionX, _struck.DirectionY, _struck.Power * more, _struck.TipX, _struck.TipY))) return;
            WasSoft = true;
            _softLooksLeft = 0;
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
            _struckOn.CopyFrom(Match);
            _struck = shot;
            _isBack = false;
            Match.Shoot(shot, Record);
            WasSoft = false;
            _softLooksLeft = IsByHand(side) && CanBeSoft(Match.LastShot.Miss) ? SoftLooks : 0;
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
            CushionsNow = 0;
        }

        // 다음에 필요한 답을 구르는 동안 미리 묻는다. 그래서 상대의 생각이 기다림이 되지 않는다.
        private void Foresee()
        {
            if (Mind == null) return;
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
                if (isCushion) CountCushion(side, happened);
                if (!isCushion && (happened.Ball == Record.Cue || happened.Other == Record.Cue)) TellTouch(side, happened.Ball == Record.Cue ? happened.Other : happened.Ball, x, y);
            }
        }

        // 사구에서는 쿠션을 세지 않는다
        private void CountCushion(int side, in CaromEvent happened)
        {
            if (happened.Worth == 0 || Setup.Game != CaromGame.Three) return;
            CushionsNow = happened.Cushions;
            Tell(new CaromMoment(CaromMomentKind.CushionCounted, side, happened.Ball, CaromBalls.None, happened.X, happened.Y, happened.Speed, happened.Worth, happened.Cushions));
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
            if (Match.LastShot.Miss == CaromMiss.FewCushions) Tell(new CaromMoment(CaromMomentKind.CameShort, side, ball, CaromBalls.None, x, y));
            if (!Match.LastShot.IsPoint) return;
            _scores[side]++;
            Tell(new CaromMoment(CaromMomentKind.Scored, side, ball, CaromBalls.None, x, y));
        }

        private void FinishShot()
        {
            _showsRecord = false;
            if (Lesson != null)
            {
                FinishTry();
                return;
            }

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

            AskSeat();
        }

        private void AskSeat()
        {
            bool isMine = IsByHand(Match.Shooter);
            _hasRivalSat = false;
            Enter(isMine ? CaromStage.Seat : CaromStage.RivalSeat);
            if (isMine) Tell(new CaromMoment(CaromMomentKind.SeatAsked, Match.Shooter));
        }

        private void FinishTry()
        {
            if (Match.LastShot.IsPoint)
            {
                Enter(CaromStage.Over);
                Tell(new CaromMoment(CaromMomentKind.Solved, Me));
                return;
            }

            Tries++;
            Match.Lay(Lesson);
            Enter(CaromStage.Opening);
            Tell(new CaromMoment(CaromMomentKind.LaidAgain, Me));
        }

        private void TakeSeat(int seat)
        {
            int side = Match.Shooter;
            int before = Match.SeatOf(side);
            _isBack = false;
            Match.Sit(seat);

            // 사구에서는 차례가 넘어갔다. 삼구에서는 치는 쪽이 그대로라 쿠션의 수만 달라진다.
            if (Setup.Game == CaromGame.Four) Foresee();
            else if (Stage == CaromStage.Aim) Look();
            Tell(new CaromMoment(CaromMomentKind.Seated, side, CaromBalls.None, before));
        }

        private void AskPaws()
        {
            Array.Clear(_hasPawed, 0, _hasPawed.Length);
            if (HasPaws) Enter(CaromStage.Paws);
            else BeginTurn();
        }

        // 안 끌려온 공도 잡은 것은 보여야 한다. 삼구에는 앞발이 없다.
        private bool HasPaws => HasPaw(Me) || HasPaw(Rival);

        private bool HasPaw(int side) => Match.PullOf(side).Ball != CaromBalls.None;

        private void TellPaws()
        {
            for (int side = 0; side < CaromMatch.Sides; side++)
            {
                if (_hasPawed[side] || PawOf(side) < PawTouch) continue;
                _hasPawed[side] = true;
                CaromPull pull = Match.PullOf(side);
                if (HasPaw(side)) Tell(new CaromMoment(CaromMomentKind.Pawed, side, pull.Ball, CaromBalls.None, pull.FromX, pull.FromY));
            }
        }

        // 이 편이 칠 때가 됐다. 둘이서면 폰부터 넘긴다. 이어 치는 것은 같은 손이라 넘기지 않는다. 껐다 켠 판은 누가 폰을 들고 있는지 모르니 늘 넘긴다.
        private void BeginTurn(bool isResumed = false)
        {
            if (!IsDuo || (Match.RunLength > 0 && !isResumed))
            {
                StartTurn();
                return;
            }

            Enter(CaromStage.Pass);
            Tell(new CaromMoment(CaromMomentKind.PassAsked, Match.Shooter));
        }

        private void StartTurn()
        {
            if (!IsByHand(Match.Shooter))
            {
                Enter(CaromStage.RivalThink);
                return;
            }

            Enter(CaromStage.Aim);
            _power = 0.0;
            _tipX = 0.0;
            _tipY = 0.0;
            if (Lesson == null) AimAtNearest();
            else PointAt(Lesson.Start.DirectionX, Lesson.Start.DirectionY);
            Tell(new CaromMoment(CaromMomentKind.AimAsked, Match.Shooter));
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

            double length = Math.Sqrt(aimX * aimX + aimY * aimY);
            PointAt(aimX / length, aimY / length);
        }

        private void Look()
        {
            Preview.Compute(Match, CaromShot.Toward(AimX, AimY, PowerOf(_power > 0.0 ? _power : RestingPower), _tipX, _tipY));
        }

        private void Tell(in CaromMoment moment)
        {
            Happened?.Invoke(moment);
        }
    }
}
