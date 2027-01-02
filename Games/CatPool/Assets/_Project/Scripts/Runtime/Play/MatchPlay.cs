using System;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Data;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Play
{
    /// <summary>
    /// 한 판을 때에 맞춰 튼다 (허브 §4.1). 치는 순간 결과는 이미 PoolMatch 에 다 있고, 여기서는 그 기록을 흘리며 화면이 지금 보일 것(공, 점수, 앞발)을 준다.
    /// 규칙은 하나도 셈하지 않는다. Unity 의 화면을 몰라서 화면 없이도 끝까지 돈다. Tick 은 할당하지 않는다.
    /// 상대의 머리가 없으면 둘이서 치는 판이다 (허브 §10.3): 두 편 다 손가락으로 겨누고 앉고, 차례가 넘어갈 때마다 폰을 받은 쪽이 누르기를 기다린다.
    /// </summary>
    public sealed class MatchPlay
    {
        public const int Me = 0;
        public const int Rival = 1;

        private readonly PoolFeelAsset _feel;
        private readonly int[] _scores = new int[PoolMatch.Sides];
        private readonly bool[] _isTapped;
        private bool _showsRecord;
        private int _nextEvent;
        private int _tapIndex;
        private bool _hasTouched;
        private BotShot _chosen;
        private Shot _rivalShot;
        private double _triedX;
        private double _triedY;

        // 한 수에서 내가 고른 자리. 못 풀어도 여기 그대로 앉아 다시 겨눈다.
        private int _solvingSeat = PoolMatch.NoSeat;

        // 적어 둔 판을 잇고 아직 앉지 않았다
        private bool _isBack;

        /// <param name="mind">상대의 머리. 둘이서 치는 판이면 null 이다.</param>
        public MatchPlay(MatchSetup setup, RivalMind mind, PoolFeelAsset feel)
        {
            Setup = setup;
            Mind = mind;
            _feel = feel;
            Match = new PoolMatch(setup);
            Record = new ShotRecord(setup);
            Preview = new ShotPreview(setup);
            _isTapped = new bool[setup.BallCount];
        }

        /// <summary>일이 일어난 바로 그때 온다.</summary>
        public event Action<PlayMoment> Happened;

        public MatchSetup Setup { get; }

        /// <summary>상대의 머리. 둘이서 치는 판이면 null 이다.</summary>
        public RivalMind Mind { get; }

        /// <summary>한 폰으로 둘이서 치는 판인가.</summary>
        public bool IsDuo => Mind == null;

        /// <summary>지금 손가락이 정하는 편. 혼자면 늘 나고, 둘이서면 차례인 편이다.</summary>
        public int Holder => IsDuo ? Match.Shooter : Me;

        /// <summary>규칙의 판. 샷을 치는 순간 멎은 뒤까지 가 있다. 화면은 공과 점수를 여기가 아니라 아래에서 읽는다.</summary>
        public PoolMatch Match { get; }
        public ShotRecord Record { get; }

        /// <summary>지금의 겨눔선. HasLine 일 때만 뜻이 있다.</summary>
        public ShotPreview Preview { get; }
        public PlayStage Stage { get; private set; }

        /// <summary>이 때가 시작하고 흐른 초.</summary>
        public double StageTime { get; private set; }

        /// <summary>풀고 있는 한 수. 판이면 null 이다.</summary>
        public OneShot Problem { get; private set; }

        /// <summary>한 수를 풀었다.</summary>
        public bool IsSolved { get; private set; }

        /// <summary>보기만 한 초: 겨누기와 자리 고르기가 아닌 때를 모두 더한 것.</summary>
        public double WatchTime { get; private set; }
        public bool HasLine => Stage == PlayStage.Aim || Stage == PlayStage.RivalAim;
        public double AimX { get; private set; }
        public double AimY { get; private set; }

        /// <summary>지금 누구의 차례인가. 상대가 옮겨 앉는 동안은 아직 상대의 차례다.</summary>
        public int Turn => Stage == PlayStage.RivalSeat ? Rival : Match.Shooter;

        /// <summary>자리를 고르며 누르고 있는 구멍. 없으면 NoSeat 다.</summary>
        public int HeldSeat { get; private set; } = PoolMatch.NoSeat;

        /// <summary>적어 둔 판을 이은 뒤 처음 고르는 자리인가. 그 판을 연 톡의 둘째가 자리를 골라 버리지 않게 손이 본다.</summary>
        public bool IsBackAtSeat => _isBack && Stage == PlayStage.Seat;

        /// <summary>내가 마지막으로 자리를 정하려 할 때 눈길이 가리키고 있던 구멍. 앉으면 막을 수 있던 데만 센다: 감추는 상대, 앞발로 받으려던 때, 아직 몰랐던 때면 NoSeat 다.</summary>
        public int WarnedPocket { get; private set; } = PoolMatch.NoSeat;

        /// <summary>앞발을 뻗은 편. Tap 일 때만 뜻이 있다.</summary>
        public int TapSide { get; private set; }

        /// <summary>앞발이 떨어뜨리는 공.</summary>
        public int TapBall { get; private set; }

        /// <summary>앞발이 TapBall 에 닿지 않아 허공을 젓고 거두는 것인가 (허브 §13 의 "안 닿음").</summary>
        public bool IsTapInVain { get; private set; }

        /// <summary>앞발을 뻗기 시작해서 다 거둘 때까지 0–1.</summary>
        public double TapProgress => Math.Min(1.0, StageTime / _feel.Tap);

        /// <summary>차례인 쪽에 아직 안 친 샷이 있나. 치면 없어지고, 바로 넣어 한 번 더가 되면 다시 생긴다.</summary>
        public bool HasShot => Stage == PlayStage.Aim || Stage == PlayStage.RivalThink || Stage == PlayStage.RivalAim || (Stage == PlayStage.Pass && Match.Phase == MatchPhase.Shot);

        /// <summary>앞발이 흰 공을 떨어뜨리면 바로 넣어 번 한 번 더가 없어지는가. 멎은 뒤부터 앞발이 다 거둘 때까지만 뜻이 있다.</summary>
        public bool IsAgainAtStake => (Stage == PlayStage.Hush || Stage == PlayStage.Tap) && Match.LastShot.IsAgainLost;

        /// <summary>그 편을 사람이 치나.</summary>
        public bool IsByHand(int side) => side == Me || IsDuo;

        /// <summary>지금 화면에 보일 점수.</summary>
        public int ScoreOf(int side) => _scores[side];

        /// <summary>지금 화면의 천 위에 있는 공인가.</summary>
        public bool IsBallShown(int ball)
        {
            if (!_showsRecord) return Match.Balls.IsOn(ball);
            return !_isTapped[ball] && Record.IsRolling(ball, RecordTime);
        }

        public void BallAt(int ball, out double x, out double y)
        {
            if (_showsRecord)
            {
                Record.PositionAt(ball, RecordTime, out x, out y);
                return;
            }

            x = Match.Balls.X(ball);
            y = Match.Balls.Y(ball);
        }

        /// <summary>
        /// 그 편의 앞발이 지금 이대로면 떨어뜨릴 공. 구르는 동안에는 없다. 자리를 누르고 있으면 거기 앉았을 때의 것이다.
        /// 흰 공은 멎은 뒤 앞발이 나올 때까지만 답한다: 그 밖에는 다음 샷이 흰 공부터 옮기므로 "이대로면" 이 없다.
        /// </summary>
        public int DropOf(int side)
        {
            switch (Stage)
            {
                case PlayStage.Roll:
                case PlayStage.Over:
                    return BallSet.None;
                case PlayStage.Hush:
                case PlayStage.Tap:
                    int ball = side == Match.LastShot.Shooter ? Match.LastShot.OwnPawBall : Match.LastShot.RivalPawBall;
                    return ball != BallSet.None && !_isTapped[ball] ? ball : BallSet.None;
                default:
                    int next = side == Holder && HeldSeat != PoolMatch.NoSeat ? Match.InReachFrom(side, HeldSeat) : Match.InReachOf(side);
                    return next != BallSet.Cue ? next : BallSet.None;
            }
        }

        /// <summary>화면에서 그 편이 앉아 있는 구멍. 자리를 누르고 있으면 그 자리다.</summary>
        public int SeatOf(int side)
        {
            return side == Holder && HeldSeat != PoolMatch.NoSeat ? HeldSeat : Match.SeatOf(side);
        }

        /// <summary>상대의 눈길: 다음에 칠 공과 넣을 구멍 (노리는 데가 없거나 감추는 상대면 None). 보여 줄 때가 아니거나 아직 모르거나 둘이서면 false 다.</summary>
        public bool TryGetLook(out int ball, out int pocket)
        {
            ball = BallSet.None;
            pocket = BallSet.None;
            if (Problem != null || IsDuo) return false;
            BotShot look = _chosen;
            bool isKnown = Stage == PlayStage.RivalThink && Mind.TryGetShot(out look, out _) || Stage == PlayStage.RivalAim;
            if (Stage == PlayStage.Seat) isKnown = Mind.TryGetLook(SeatOf(Me), out look);
            ball = look.Ball;
            pocket = Mind.ShowsPocket ? look.Pocket : BallSet.None;
            return isKnown;
        }

        public void Open(ulong seed, int first)
        {
            Match.Open(seed, first);
            Begin();
            Enter(PlayStage.Opening);
            Foresee();
            Tell(new PlayMoment(PlayMomentKind.Opened, first));
        }

        /// <summary>한 수를 놓는다 (허브 §9). 상대는 앉아만 있고, 못 풀면 저절로 그대로 다시 놓인다.</summary>
        public void Pose(OneShot problem)
        {
            Problem = problem;
            IsSolved = false;
            _solvingSeat = PoolMatch.NoSeat;
            Lay();
        }

        /// <summary>적어 둔 판을 이어 간다. 구르던 샷과 앞발은 다시 보이지 않고 그 뒤의 멎은 판에서 시작한다. 이 약속에 맞지 않는 판이면 false 다.</summary>
        public bool TryResume(MatchState state)
        {
            if (!Match.TryRestore(state)) return false;
            Begin();
            if (Match.Phase == MatchPhase.Over)
            {
                Enter(PlayStage.Over);
                Tell(new PlayMoment(PlayMomentKind.Won, Match.Winner));
                return true;
            }

            Foresee();
            _isBack = true;
            if (Match.Phase == MatchPhase.Seat && !IsDuo) AskSeat();
            else if (Match.ShotCount == 0) Enter(PlayStage.Opening);
            else BeginTurn();
            return true;
        }

        /// <summary>때를 흘린다. isFast 면 구르는 동안과 상대의 차례가 빨라진다.</summary>
        public void Tick(double seconds, bool isFast = false)
        {
            bool isMine = Stage == PlayStage.Aim || Stage == PlayStage.Seat || Stage == PlayStage.Pass;
            if (!isMine && Stage != PlayStage.Over) WatchTime += seconds;
            StageTime += isFast ? seconds * FastOf(Stage) : seconds;
            switch (Stage)
            {
                case PlayStage.Opening:
                    if (StageTime >= _feel.Opening) BeginTurn();
                    break;
                case PlayStage.Roll:
                    TellRolled();
                    if (StageTime < Record.Duration) break;
                    Enter(PlayStage.Hush);
                    Tell(new PlayMoment(PlayMomentKind.Hushed, Match.LastShot.Shooter));
                    if (Problem == null && Match.Phase != MatchPhase.Over && Match.LastShot.CueLoss != CueLoss.None && !Match.LastShot.IsAgainLost) Tell(new PlayMoment(PlayMomentKind.CueSpared, Match.LastShot.Shooter));
                    break;
                case PlayStage.Hush:
                    if (StageTime < _feel.Hush) break;
                    _tapIndex = 0;
                    NextTap();
                    break;
                case PlayStage.Tap:
                    if (!_hasTouched && TapProgress >= _feel.TapTouch) Touch();
                    if (TapProgress >= 1.0) NextTap();
                    break;
                case PlayStage.RivalThink:
                    if (StageTime < _feel.RivalThink || !Mind.TryGetShot(out _chosen, out _rivalShot)) break;

                    // 선은 고른 샷이다. 떨린 손의 샷을 그리면 손의 오차가 "예고와 다른 공을 겨눈다" 로 보인다. 빗나가는 것은 친 뒤에 보인다.
                    SetLine(_chosen.Shot.DirectionX, _chosen.Shot.DirectionY);
                    Enter(PlayStage.RivalAim);
                    break;
                case PlayStage.RivalAim:
                    if (StageTime >= _feel.RivalAim) Strike(_rivalShot);
                    break;
                case PlayStage.RivalSeat:
                    if (Match.Phase == MatchPhase.Seat && Mind.TryGetSeat(out int seat)) TakeSeat(seat);
                    if (StageTime >= _feel.RivalSeat && Match.Phase == MatchPhase.Shot) StartTurn();
                    break;
                case PlayStage.Over:
                    if (Problem != null && !IsSolved && StageTime >= _feel.LayAgain) Lay();
                    break;
            }
        }

        /// <summary>겨눔을 그쪽으로 돌린다. 내가 겨눌 때가 아니거나 길이가 없으면 그대로다.</summary>
        public void Aim(double x, double y)
        {
            double length = Math.Sqrt(x * x + y * y);
            if (Stage != PlayStage.Aim || !(length > 0.0)) return;
            SetLine(x / length, y / length);
        }

        /// <summary>지금 겨눈 쪽으로 친다. 세기는 가장 센 샷의 몫이다.</summary>
        public bool Shoot(double power)
        {
            if (Stage != PlayStage.Aim || !(power > 0.0)) return false;
            Strike(Shot.Toward(AimX, AimY, power * Setup.Tuning.MaxSpeed));
            return true;
        }

        /// <summary>그 자리를 누르고 있다: 앉으면 어떻게 될지를 보인다. 앉을 수 없는 구멍이면 놓은 것이다.</summary>
        public void HoldSeat(int pocket)
        {
            HeldSeat = Stage == PlayStage.Seat && Match.CanSit(pocket) ? pocket : PoolMatch.NoSeat;
        }

        /// <summary>앉고 차례를 넘긴다.</summary>
        public bool Sit(int pocket)
        {
            if (Stage != PlayStage.Seat || !Match.CanSit(pocket)) return false;
            HeldSeat = PoolMatch.NoSeat;
            WarnedPocket = TryGetLook(out int ball, out int aimed) && ball != BallSet.None && aimed != BallSet.None && Match.CanSit(aimed) ? aimed : PoolMatch.NoSeat;
            if (Problem == null) TakeSeat(pocket);
            else SitToSolve(pocket);
            BeginTurn();
            return true;
        }

        /// <summary>폰을 받았다: 이제 이 편이 겨눈다. 자리를 고르던 때에 떠난 판이면 자리부터 고른다. 넘기는 때가 아니면 false 다.</summary>
        public bool TakeOver()
        {
            if (Stage != PlayStage.Pass) return false;
            if (Match.Phase == MatchPhase.Seat) AskSeat();
            else StartTurn();
            return true;
        }

        /// <summary>한 수에서 치기 전에 옮겨 앉는다. 겨눔은 그대로다. 옮길 수 없는 때나 구멍이면 false 다.</summary>
        public bool MoveSeat(int pocket)
        {
            bool canMove = Stage == PlayStage.Aim && Problem != null && Problem.AsksSeat
                && pocket >= 0 && pocket < Setup.Table.PocketCount && pocket != Match.SeatOf(Me) && pocket != Match.SeatOf(Rival);
            if (!canMove) return false;
            _triedX = AimX;
            _triedY = AimY;
            SitToSolve(pocket);
            StartTurn();
            return true;
        }

        private double RecordTime => Stage == PlayStage.Roll ? Math.Min(StageTime, Record.Duration) : Record.Duration;

        private double FastOf(PlayStage stage)
        {
            switch (stage)
            {
                case PlayStage.Aim:
                case PlayStage.Seat:
                case PlayStage.Over:
                    return 1.0;
                case PlayStage.Hush:
                case PlayStage.Tap:
                    return _feel.FastRest;
                default:
                    return _feel.Fast;
            }
        }

        // 규칙의 판이 놓인 뒤 화면의 것을 거기에 맞춘다
        private void Begin()
        {
            _isBack = false;
            WatchTime = 0.0;
            HeldSeat = PoolMatch.NoSeat;
            _showsRecord = false;
            for (int side = 0; side < PoolMatch.Sides; side++) _scores[side] = Match.ScoreOf(side);
        }

        private void Lay()
        {
            // 자리는 한 번만 묻는다. 그다음은 앉은 채로 겨눔부터고, 옮기는 것은 MoveSeat 다.
            bool isAsking = Problem.AsksSeat && _solvingSeat == PoolMatch.NoSeat;
            Restore(Problem.Lay(_solvingSeat == PoolMatch.NoSeat ? Problem.Seat : _solvingSeat, isAsking));
            Begin();
            if (isAsking) AskSeat();
            else StartTurn();
        }

        // 한 수에서는 앉은 다음에 친다: 같은 공을 그 자리에 앉은 채로 다시 놓는다
        private void SitToSolve(int pocket)
        {
            int before = Match.SeatOf(Me);
            _solvingSeat = pocket;
            Restore(Problem.Lay(pocket, false));
            Tell(new PlayMoment(PlayMomentKind.Seated, Me, BallSet.None, before, hasMoved: pocket != before));
        }

        private void Restore(MatchState state)
        {
            if (!Match.TryRestore(state)) throw new InvalidOperationException("놓을 수 없는 한 수다: " + Problem.Number);
        }

        private void Enter(PlayStage stage)
        {
            Stage = stage;
            StageTime = 0.0;
        }

        private void Strike(in Shot shot)
        {
            int side = Match.Shooter;
            double x = Match.Balls.X(BallSet.Cue);
            double y = Match.Balls.Y(BallSet.Cue);
            _triedX = AimX;
            _triedY = AimY;
            _isBack = false;
            Match.Shoot(shot, Record);
            Array.Clear(_isTapped, 0, _isTapped.Length);
            _showsRecord = true;
            _nextEvent = 0;
            Enter(PlayStage.Roll);
            Foresee();
            Tell(new PlayMoment(PlayMomentKind.Struck, side, BallSet.Cue, BallSet.None, x, y, shot.Speed));
        }

        // 다음에 필요한 답을 구르는 동안 미리 묻는다. 그래서 상대의 생각이 기다림이 되지 않는다.
        private void Foresee()
        {
            if (Problem != null || IsDuo) return;
            if (Match.Phase == MatchPhase.Seat)
            {
                if (Match.Shooter == Rival) Mind.AskSeat(Match);
                else Mind.AskLooks(Match);
            }
            else if (Match.Phase == MatchPhase.Shot && Match.Shooter == Rival)
            {
                Mind.AskShot(Match);
            }
        }

        private void TellRolled()
        {
            while (_nextEvent < Record.EventCount)
            {
                ref readonly ShotEvent happened = ref Record.EventAt(_nextEvent);
                if (happened.Kind > ShotEventKind.Pocketed || happened.Time > StageTime) return;
                _nextEvent++;
                int side = Match.LastShot.Shooter;
                if (happened.Kind == ShotEventKind.Pocketed && happened.Ball != BallSet.Cue) _scores[side]++;
                Tell(new PlayMoment(KindOf(happened.Kind), side, happened.Ball, happened.Other, happened.X, happened.Y, happened.Speed));
            }
        }

        private static PlayMomentKind KindOf(ShotEventKind kind)
        {
            switch (kind)
            {
                case ShotEventKind.Ball:
                    return PlayMomentKind.BallHit;
                case ShotEventKind.Cushion:
                    return PlayMomentKind.CushionHit;
                case ShotEventKind.Pocketed:
                    return PlayMomentKind.Pocketed;
                default:
                    return PlayMomentKind.SoftHit;
            }
        }

        // 친 쪽의 앞발, 상대의 앞발, 그다음 차례. 닿는 공이 없는 고양이는 건너뛴다.
        private void NextTap()
        {
            ShotOutcome outcome = Match.LastShot;
            while (_tapIndex < PoolMatch.Sides)
            {
                bool isShooter = _tapIndex++ == 0;
                int side = isShooter ? outcome.Shooter : 1 - outcome.Shooter;
                int ball = isShooter ? outcome.OwnPawBall : outcome.RivalPawBall;
                bool isInVain = ball == BallSet.None;
                if (isInVain) ball = FindBarelyOut(side);
                if (ball == BallSet.None) continue;
                TapSide = side;
                TapBall = ball;
                IsTapInVain = isInVain;
                _hasTouched = false;
                Enter(PlayStage.Tap);
                return;
            }

            FinishShot();
        }

        // 이번 샷에 굴러와 앞발 끝에 가까스로 모자라게 멎은 색 공. 판이 끝났으면 찾지 않는다. 가만히 있던 공을 샷마다 다시 젓지 않는다.
        // 흰 공은 놓쳐도 잃은 점수가 없어, 저으면 왜 뻗었는지 읽히지 않는다.
        private int FindBarelyOut(int side)
        {
            if (Match.Phase == MatchPhase.Over) return BallSet.None;
            ref readonly Pocket hole = ref Setup.Table.PocketAt(Match.SeatOf(side));
            double least = Setup.ReachOf(side) * (1.0 + _feel.MissShare);
            int nearest = BallSet.None;
            for (int ball = BallSet.Cue + 1; ball < Setup.BallCount; ball++)
            {
                if (_isTapped[ball] || !Record.IsRolling(ball, Record.Duration)) continue;
                Record.PositionAt(ball, Record.Duration, out double x, out double y);
                Record.PositionAt(ball, 0.0, out double fromX, out double fromY);
                double distance = Math.Sqrt((x - hole.X) * (x - hole.X) + (y - hole.Y) * (y - hole.Y));
                if (distance >= least || (x == fromX && y == fromY)) continue;
                least = distance;
                nearest = ball;
            }

            return nearest;
        }

        private void Touch()
        {
            _hasTouched = true;
            if (IsTapInVain)
            {
                Tell(new PlayMoment(PlayMomentKind.Missed, TapSide, TapBall, Match.SeatOf(TapSide)));
                return;
            }

            _isTapped[TapBall] = true;
            if (TapBall != BallSet.Cue) _scores[TapSide]++;
            Record.PositionAt(TapBall, Record.Duration, out double x, out double y);
            Tell(new PlayMoment(PlayMomentKind.Tapped, TapSide, TapBall, Match.SeatOf(TapSide), x, y));
        }

        private void FinishShot()
        {
            _showsRecord = false;
            if (Problem != null)
            {
                IsSolved = Problem.IsSolvedBy(Match.LastShot);
                Enter(PlayStage.Over);
                Tell(new PlayMoment(IsSolved ? PlayMomentKind.Solved : PlayMomentKind.Unsolved, Me));
                return;
            }

            if (Match.Phase == MatchPhase.Over)
            {
                Enter(PlayStage.Over);
                Tell(new PlayMoment(PlayMomentKind.Won, Match.Winner));
                return;
            }

            if (Match.LastShot.IsAgainLost) Tell(new PlayMoment(PlayMomentKind.AgainLost, Match.LastShot.Shooter));
            else if (Match.LastShot.Direct > 0 && !Match.LastShot.IsAgain) Tell(new PlayMoment(PlayMomentKind.TurnSpent, Match.LastShot.Shooter));
            if (Match.LastShot.CueLoss != CueLoss.None)
            {
                Tell(new PlayMoment(PlayMomentKind.CueReturned, Match.LastShot.Shooter, BallSet.Cue, BallSet.None, Match.Balls.X(BallSet.Cue), Match.Balls.Y(BallSet.Cue)));
            }

            if (Match.Phase == MatchPhase.Shot)
            {
                ref readonly ShotEvent potted = ref Record.EventAt(FindPot());
                Tell(new PlayMoment(PlayMomentKind.Again, Match.Shooter, potted.Ball, potted.Other, potted.X, potted.Y));
                StartTurn();
                return;
            }

            AskSeat();
        }

        private void AskSeat()
        {
            bool isMine = IsByHand(Match.Shooter);
            Enter(isMine ? PlayStage.Seat : PlayStage.RivalSeat);
            if (isMine) Tell(new PlayMoment(PlayMomentKind.SeatAsked, Match.Shooter));
        }

        // 한 번 더 치는 것은 색 공을 바로 넣었을 때뿐이라 늘 있다
        private int FindPot()
        {
            int i = 0;
            while (i < Record.EventCount - 1 && (Record.EventAt(i).Kind != ShotEventKind.Pocketed || Record.EventAt(i).Ball == BallSet.Cue)) i++;
            return i;
        }

        private void TakeSeat(int pocket)
        {
            int side = Match.Shooter;
            int before = Match.SeatOf(side);
            _isBack = false;
            Match.Sit(pocket);
            Foresee();
            Tell(new PlayMoment(PlayMomentKind.Seated, side, BallSet.None, before, hasMoved: pocket != before));
        }

        // 차례가 이 편으로 왔다. 둘이서면 폰부터 넘긴다. 한 번 더 치는 것은 같은 손이라 여기를 지나지 않는다.
        // 껐다 켠 판은 누가 폰을 들고 있는지 모르니 자리를 고르던 때였어도 여기부터다.
        private void BeginTurn()
        {
            if (!IsDuo)
            {
                StartTurn();
                return;
            }

            Enter(PlayStage.Pass);
            Tell(new PlayMoment(PlayMomentKind.PassAsked, Match.Shooter));
        }

        private void StartTurn()
        {
            if (!IsByHand(Match.Shooter))
            {
                Enter(PlayStage.RivalThink);
                return;
            }

            Enter(PlayStage.Aim);

            // 한 수를 다시 놓으면 방금 친 선에서 시작한다: 조금만 고쳐 보면 되게
            if (Problem != null && (_triedX != 0.0 || _triedY != 0.0)) Aim(_triedX, _triedY);
            else AimAtNearest();
            Tell(new PlayMoment(PlayMomentKind.AimAsked, Match.Shooter));
        }

        // 선은 늘 어딘가를 가리키고 있다. 가장 가까운 색 공에서 시작한다.
        private void AimAtNearest()
        {
            BallSet balls = Match.Balls;
            double least = double.PositiveInfinity;
            double aimX = 0.0;
            double aimY = 1.0;
            for (int ball = 1; ball < balls.Count; ball++)
            {
                if (!balls.IsOn(ball)) continue;
                double dx = balls.X(ball) - balls.X(BallSet.Cue);
                double dy = balls.Y(ball) - balls.Y(BallSet.Cue);
                double squared = dx * dx + dy * dy;
                if (squared >= least) continue;
                least = squared;
                aimX = dx;
                aimY = dy;
            }

            Aim(aimX, aimY);
        }

        private void SetLine(double x, double y)
        {
            AimX = x;
            AimY = y;
            Preview.Compute(Match, x, y);
        }

        private void Tell(in PlayMoment moment)
        {
            Happened?.Invoke(moment);
        }
    }
}
