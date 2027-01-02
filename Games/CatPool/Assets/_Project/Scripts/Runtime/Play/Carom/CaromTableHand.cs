using System;
using UnityEngine;
using CatGames.CatPool.Data;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Play
{
    /// <summary>
    /// 옆 당구대에서 손가락 하나가 하는 일 (M2 §5.4). 겨누기와 당기기의 셈은 포켓볼의 TableHand 와 같은 것이고, 당점이 더 있다.
    /// 누른 때와 자리가 무엇을 쥐었는지를 정하고 뗄 때까지 바뀌지 않는다: 당점을 쥔 손가락은 어디로 가도 샷을 내지 않고, 띠를 쥔 손가락은 당점을 바꾸지 않는다.
    /// 자리는 화면 픽셀이고, 할당하지 않는다.
    /// </summary>
    public sealed class CaromTableHand
    {
        // 자리를 이보다 오래 누르고 있던 손가락은 거기 앉으면 어떻게 될지 들여다본 것이다. 앉지 않는다 (초).
        private const double TapSeconds = 0.5;

        // 고양이는 난간 바깥의 방석에 앉는다. 누르는 자리의 한가운데는 난간과 방석의 사이다 (당구대의 단위).
        private const float SeatAside = 0.07f;

        // 자리를 두 번 두드린 앞 사람이 폰을 받아 버리지 않게, 넘기는 때가 되고 잠깐은 누름을 듣지 않는다 (초). TableHand 와 같다.
        // 이어 한 판이 자리 고르기로 열릴 때도 같다: 이어 하기나 폰을 받은 톡의 둘째다.
        private const double PassGuard = 0.4;

        private readonly PoolFeelAsset _feel;
        private readonly TableLayout _layout;
        private readonly TipLayout _place;
        private readonly AimTurn _turn;
        private readonly BandPull _pull;
        private readonly TipGrip _tip;
        private CaromPlay _play;
        private Grip _grip;
        private Vector2 _start;
        private double _pressed;

        public CaromTableHand(PoolFeelAsset feel, CaromFeelAsset carom, TableLayout layout, TipLayout place)
        {
            _feel = feel;
            _layout = layout;
            _place = place;
            _turn = new AimTurn(feel, layout);
            _pull = new BandPull(feel, layout);
            _tip = new TipGrip(carom, feel, layout);
        }

        private enum Grip
        {
            None,

            /// <summary>눌렀지만 아직 톡인지 끌기인지 모른다.</summary>
            Touching,
            Turning,
            Pulling,

            /// <summary>당점 단추에서 시작해 끈다.</summary>
            Tipping,

            /// <summary>열린 큰 공 위를 눌렀다.</summary>
            Picking,
            Seating,
            Hurrying,

            /// <summary>연습이 잠근 것을 쥐었다. 뗄 때까지 아무 일도 없다.</summary>
            Locked,

            /// <summary>둘이서: 폰을 받는다.</summary>
            Taking,
        }

        /// <summary>띠를 당겨 쳤다 (세기).</summary>
        public event Action<double> Shot;

        /// <summary>당점이 가운데에 막 붙었다.</summary>
        public event Action Centred;

        /// <summary>연습이 잠근 것을 만졌다. 무엇을 만져야 하는지 보일 때다.</summary>
        public event Action Refused;

        /// <summary>띠를 당기고 있나.</summary>
        public bool IsPulling => _grip == Grip.Pulling;

        /// <summary>손가락이 닿아 있나.</summary>
        public bool IsTouched => _grip != Grip.None;

        /// <summary>손가락이 잠긴 것을 쥐고 있나.</summary>
        public bool IsRefused => _grip == Grip.Locked;

        /// <summary>띠 자리에 큰 공이 서 있나: 당점을 끌고 있거나, 단추를 톡 해서 열어 두었다.</summary>
        public bool IsTipOpen { get; private set; }

        /// <summary>지금의 당점과 지난 샷의 당점. 원판 안의 두 수고 끝이 1 이다.</summary>
        public Vector2 Tip => _tip.Tip;
        public Vector2 LastTip => _tip.Last;

        /// <summary>당긴 세기 0–1.</summary>
        public double Power => _pull.Power;

        /// <summary>당기고 있지만 지금 떼면 치지 않는가.</summary>
        public bool IsCalledOff => IsPulling && !_pull.WouldShoot;

        /// <summary>겨눔을 더 곱게 (허브 §16).</summary>
        public bool IsFine
        {
            get => _turn.IsFine;
            set => _turn.IsFine = value;
        }

        /// <summary>누르지 않아도 빨리 감는다 (허브 §16).</summary>
        public bool IsAlwaysFast { get; set; }

        /// <summary>화면을 누르고 있거나 늘 켜 두어 빨리 감는 중인가.</summary>
        public bool IsHurrying => (_grip == Grip.Hurrying || IsAlwaysFast) && _play != null && !IsMine(_play.Stage);

        /// <summary>이 판을 만진다. 쥐고 있던 손가락과 앞 판의 당점은 잊는다.</summary>
        public void Take(CaromPlay play)
        {
            Drop();
            IsTipOpen = false;
            _tip.Clear();
            _play = play;
        }

        public void Press(Vector2 point, double time)
        {
            Drop();
            if (_play == null || _play.Stage == CaromStage.Over) return;
            _start = point;
            _pressed = time;
            if (_play.Stage == CaromStage.Seat)
            {
                if (_play.IsBackAtSeat && _play.StageTime < PassGuard) return;
                _grip = Grip.Seating;
                _play.HoldSeat(SeatNear(point));
            }
            else if (_play.Stage == CaromStage.Pass)
            {
                if (_play.StageTime >= PassGuard) _grip = Grip.Taking;
            }
            else if (_play.Stage != CaromStage.Aim)
            {
                _grip = Grip.Hurrying;
            }
            else if (point.y < _layout.Safe.yMin)
            {
                // 홈 막대를 쓸어 올리려던 손가락이다
                return;
            }
            else if (point.y < _layout.BandTop)
            {
                PressBand(point, time);
            }
            else
            {
                IsTipOpen = false;
                _grip = Grip.Touching;
            }
        }

        public void Move(Vector2 point, double time)
        {
            if (!IsAlive()) return;
            switch (_grip)
            {
                case Grip.Touching:
                    if ((point - _start).magnitude < _feel.TapSlop * _layout.PixelsPerPoint) return;
                    if (!_play.CanUse(CaromControl.Aim))
                    {
                        Refuse();
                        return;
                    }

                    _grip = Grip.Turning;
                    _turn.Begin(_play.AimX, _play.AimY, time);
                    Turn(point, time);
                    return;
                case Grip.Turning:
                    Turn(point, time);
                    return;
                case Grip.Pulling:
                    _pull.Pull(point, time);
                    _play.SetPower(_pull.WouldShoot ? _pull.Power : 0.0);
                    return;
                case Grip.Tipping:
                case Grip.Picking:
                    if (_tip.Drag(point, time)) Centred?.Invoke();
                    ShowTip();
                    return;
                case Grip.Seating:
                    _play.HoldSeat(SeatNear(point));
                    return;
            }
        }

        public void Release(Vector2 point, double time)
        {
            if (!IsAlive()) return;
            Move(point, time);
            Grip grip = _grip;
            _grip = Grip.None;
            switch (grip)
            {
                case Grip.Touching:
                    Tap(point, time - _pressed <= TapSeconds);
                    return;
                case Grip.Turning:
                    if (_turn.TrySettle(point, CuePixel(), time)) _play.Aim(_turn.X, _turn.Y);
                    return;
                case Grip.Pulling:
                    bool isShot = _pull.TryLetGo(time, out double power);
                    _play.SetPower(0.0);
                    if (!isShot) return;
                    Shot?.Invoke(power);
                    return;
                case Grip.Tipping:
                    IsTipOpen = _tip.LetGo(time);
                    ShowTip();
                    return;
                case Grip.Picking:
                    _tip.LetGo(time);
                    IsTipOpen = false;
                    ShowTip();
                    return;
                case Grip.Seating:
                    int seat = _play.HeldSeat;
                    if (time - _pressed > TapSeconds) _play.HoldSeat(CaromMatch.NoSeat);
                    else if (seat != CaromMatch.NoSeat) _play.Sit(seat);
                    return;
                case Grip.Taking:
                    // 지난 당점의 점은 앞 사람의 것이다
                    _tip.Clear();
                    _play.TakeOver();
                    return;
            }
        }

        /// <summary>손가락을 잃었다 (전화, 뒤로 간 앱). 당기던 것은 없던 일이 되고, 끌던 당점은 거기서 멈춘다.</summary>
        public void Drop()
        {
            if (_grip == Grip.Seating) _play?.HoldSeat(CaromMatch.NoSeat);
            if (_grip == Grip.Pulling) _play?.SetPower(0.0);
            if (_grip == Grip.Tipping || _grip == Grip.Picking) IsTipOpen = false;
            _grip = Grip.None;
            _pull.Drop();
        }

        /// <summary>샷이 나갔다: 당점이 가운데로 돌아가고 친 것은 흐린 점으로 남는다.</summary>
        public void ForgetTip()
        {
            IsTipOpen = false;
            _tip.Reset(true);
        }

        /// <summary>손가락 없이 당점을 그리로 옮긴다 (말로 치는 창구).</summary>
        internal void PutTip(Vector2 tip)
        {
            _tip.Put(tip);
            ShowTip();
        }

        /// <summary>내 공에서 그만큼 (pt) 떨어진 손가락이 돈 각도 가운데 선이 도는 몫.</summary>
        internal double ShareAt(double points) => _turn.ShareAt(points);

        /// <summary>그 자리를 누르는 곳의 한가운데.</summary>
        internal Vector2 SeatPixel(int seat)
        {
            CaromTable table = _play.Setup.Table;
            double x = table.SeatX(seat) + (table.IsOnSide(seat) ? (table.SeatX(seat) > 0.0 ? SeatAside : -SeatAside) : 0.0);
            double y = table.SeatY(seat) + (table.IsOnSide(seat) ? 0.0 : table.SeatY(seat) > 0.0 ? SeatAside : -SeatAside);
            return _layout.ToPixel(x, y);
        }

        private void Refuse()
        {
            _grip = Grip.Locked;
            Refused?.Invoke();
        }

        // 띠의 높이를 눌렀다. 큰 공이 열려 있으면 그 위만 뜻이 있다: 안 보이는 띠를 당겨 샷이 나가지 않게 한다.
        private void PressBand(Vector2 point, double time)
        {
            if (!IsTipOpen)
            {
                // 당점을 아직 안 배운 연습에는 단추가 없다. 그 자리도 띠다.
                if (_place.IsOnButton(point) && _play.CanUse(CaromControl.Tip))
                {
                    _grip = Grip.Tipping;
                    IsTipOpen = true;
                    _tip.Begin(point, time);
                    return;
                }

                _grip = Grip.Pulling;
                _pull.Begin(point, time);
                return;
            }

            if (_place.IsOnBigBall(point))
            {
                _grip = Grip.Picking;
                _tip.Begin(point, time, (point - _place.BigBall) / _place.EdgeOf(_place.BigRadius));
                ShowTip();
                return;
            }

            if (_place.IsOnButton(point))
            {
                _grip = Grip.Tipping;
                _tip.Begin(point, time);
                return;
            }

            IsTipOpen = false;
        }

        // 누른 때가 지나갔으면 그 손가락은 죽은 것이다
        private bool IsAlive()
        {
            if (_grip == Grip.None || _play == null) return false;
            bool isRight = _grip == Grip.Seating ? _play.Stage == CaromStage.Seat
                : _grip == Grip.Hurrying ? !IsMine(_play.Stage)
                : _grip == Grip.Taking ? _play.Stage == CaromStage.Pass
                : _play.Stage == CaromStage.Aim;
            if (!isRight) Drop();
            return isRight;
        }

        private static bool IsMine(CaromStage stage) => stage == CaromStage.Aim || stage == CaromStage.Seat || stage == CaromStage.Pass || stage == CaromStage.Over;

        private void ShowTip() => _play.SetTip(_tip.Tip.x, _tip.Tip.y);

        private void Turn(Vector2 point, double time)
        {
            if (_turn.TryTurn(point, CuePixel(), time)) _play.Aim(_turn.X, _turn.Y);
        }

        // 공을 톡 하면 한가운데를 겨눈다. 삼구에서는 겨누다가 빈 자리를 톡 하면 옮겨 앉고, 겹치면 가까운 쪽이다.
        private void Tap(Vector2 point, bool isShort)
        {
            CaromBalls balls = _play.Match.Balls;
            int cue = CaromBalls.OwnOf(_play.Match.Shooter);
            float least = Mathf.Max(_feel.TouchRadius * _layout.PixelsPerPoint, (float)_play.Setup.Tuning.BallRadius * _layout.PixelsPerUnit);
            int nearest = CaromBalls.None;
            for (int ball = 0; ball < balls.Count; ball++)
            {
                if (ball == cue) continue;
                float distance = (_layout.ToPixel(balls.X(ball), balls.Y(ball)) - point).magnitude;
                if (distance >= least) continue;
                least = distance;
                nearest = ball;
            }

            int seat = SeatNear(point);
            bool isSeat = seat != CaromMatch.NoSeat && (nearest == CaromBalls.None || (SeatPixel(seat) - point).magnitude < least);
            if (isSeat)
            {
                if (isShort) _play.Sit(seat);
                return;
            }

            if (nearest == CaromBalls.None) return;
            if (_play.CanUse(CaromControl.Aim)) _play.Aim(balls.X(nearest) - balls.X(cue), balls.Y(nearest) - balls.Y(cue));
            else Refused?.Invoke();
        }

        private int SeatNear(Vector2 point)
        {
            float least = Mathf.Max(_feel.TouchRadius * _layout.PixelsPerPoint, _feel.SeatRadius * _layout.PixelsPerUnit);
            int nearest = CaromMatch.NoSeat;
            for (int seat = 0; seat < _play.Setup.Table.SeatCount; seat++)
            {
                float distance = (SeatPixel(seat) - point).magnitude;
                if (distance >= least || !(_play.Stage == CaromStage.Aim ? _play.CanMoveTo(seat) : _play.Match.CanSit(seat))) continue;
                least = distance;
                nearest = seat;
            }

            return nearest;
        }

        private Vector2 CuePixel()
        {
            CaromBalls balls = _play.Match.Balls;
            int cue = CaromBalls.OwnOf(_play.Match.Shooter);
            return _layout.ToPixel(balls.X(cue), balls.Y(cue));
        }
    }
}
