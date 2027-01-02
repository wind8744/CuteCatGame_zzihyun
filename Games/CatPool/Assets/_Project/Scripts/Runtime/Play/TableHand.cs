using System;
using UnityEngine;
using CatGames.CatPool.Data;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Play
{
    /// <summary>
    /// 손가락 하나가 하는 일 (허브 §5). 누른 때와 자리가 뜻을 정하고, 뗄 때까지 바뀌지 않는다: 겨누기, 띠 당기기, 자리 누르기, 빨리 감기.
    /// 각도와 세기는 따로다: 띠를 당기는 동안에는 방향을 돌릴 길이 없다. 때가 넘어가면 쥐고 있던 손가락은 아무 일도 하지 않는다. 자리는 화면 픽셀이고, 할당하지 않는다.
    /// </summary>
    public sealed class TableHand
    {
        // 구멍을 이보다 오래 누르고 있던 손가락은 겨누려다 만 것이거나, 거기 앉으면 어떻게 될지 들여다본 것이다. 앉지 않는다 (초).
        private const double TapSeconds = 0.5;

        // 자리를 두 번 두드린 앞 사람이 폰을 받아 버리지 않게, 넘기는 때가 되고 잠깐은 누름을 듣지 않는다 (초).
        // 이어 한 판이 자리 고르기로 열릴 때도 같다: 이어 하기나 폰을 받은 톡의 둘째다.
        private const double PassGuard = 0.4;

        private readonly PoolFeelAsset _feel;
        private readonly TableLayout _layout;
        private readonly AimTurn _turn;
        private readonly BandPull _pull;
        private MatchPlay _play;
        private Grip _grip;
        private Vector2 _start;
        private double _pressed;

        public TableHand(PoolFeelAsset feel, TableLayout layout)
        {
            _feel = feel;
            _layout = layout;
            _turn = new AimTurn(feel, layout);
            _pull = new BandPull(feel, layout);
        }

        private enum Grip
        {
            None,

            /// <summary>눌렀지만 아직 톡인지 끌기인지 모른다.</summary>
            Touching,
            Turning,
            Pulling,
            Seating,
            Hurrying,

            /// <summary>둘이서: 폰을 받는다.</summary>
            Taking,
        }

        /// <summary>고양이를 톡 했다 (편). 앞발 호가 또렷해진다.</summary>
        public event Action<int> Peeked;

        /// <summary>띠를 당겨 쳤다 (세기).</summary>
        public event Action<double> Shot;

        /// <summary>띠를 당기고 있나.</summary>
        public bool IsPulling => _grip == Grip.Pulling;

        /// <summary>손가락이 닿아 있나.</summary>
        public bool IsTouched => _grip != Grip.None;

        /// <summary>당긴 세기 0–1.</summary>
        public double Power => _pull.Power;

        /// <summary>당기고 있지만 지금 떼면 치지 않는가: 거의 안 당겼거나, 손가락이 띠에서 위나 아래로 멀리 벗어나 있다. 돌아오면 다시 살아난다.</summary>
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

        /// <summary>이 판을 만진다. 쥐고 있던 손가락은 잊는다.</summary>
        public void Take(MatchPlay play)
        {
            Drop();
            _play = play;
        }

        public void Press(Vector2 point, double time)
        {
            Drop();
            if (_play == null || _play.Stage == PlayStage.Over) return;
            _start = point;
            _pressed = time;
            if (_play.Stage == PlayStage.Seat)
            {
                if (_play.IsBackAtSeat && _play.StageTime < PassGuard) return;
                _grip = Grip.Seating;
                _play.HoldSeat(SeatNear(point));
            }
            else if (_play.Stage == PlayStage.Pass)
            {
                if (_play.StageTime >= PassGuard) _grip = Grip.Taking;
            }
            else if (_play.Stage != PlayStage.Aim)
            {
                _grip = Grip.Hurrying;
            }
            else if (point.y < _layout.Safe.yMin)
            {
                // 홈 막대를 쓸어 올리려던 손가락이다. 띠를 쥔 것이 아니다.
                return;
            }
            else if (point.y < _layout.BandTop)
            {
                _grip = Grip.Pulling;
                _pull.Begin(point, time);
            }
            else
            {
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
                    _grip = Grip.Turning;
                    _turn.Begin(_play.AimX, _play.AimY, time);
                    Turn(point, time);
                    return;
                case Grip.Turning:
                    Turn(point, time);
                    return;
                case Grip.Pulling:
                    _pull.Pull(point, time);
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
                    if (_pull.TryLetGo(time, out double power)) Shot?.Invoke(power);
                    return;
                case Grip.Seating:
                    int seat = _play.HeldSeat;
                    if (time - _pressed > TapSeconds) _play.HoldSeat(PoolMatch.NoSeat);
                    else if (seat != PoolMatch.NoSeat) _play.Sit(seat);
                    return;
                case Grip.Taking:
                    _play.TakeOver();
                    return;
            }
        }

        /// <summary>손가락을 잃었다 (전화, 뒤로 간 앱). 아무 일도 없던 것이 된다.</summary>
        public void Drop()
        {
            if (_grip == Grip.Seating) _play?.HoldSeat(PoolMatch.NoSeat);
            _grip = Grip.None;
            _pull.Drop();
        }

        // 누른 때가 지나갔으면 그 손가락은 죽은 것이다
        private bool IsAlive()
        {
            if (_grip == Grip.None || _play == null) return false;
            bool isRight = _grip == Grip.Seating ? _play.Stage == PlayStage.Seat
                : _grip == Grip.Hurrying ? !IsMine(_play.Stage)
                : _grip == Grip.Taking ? _play.Stage == PlayStage.Pass
                : _play.Stage == PlayStage.Aim;
            if (!isRight) Drop();
            return isRight;
        }

        private static bool IsMine(PlayStage stage)
        {
            return stage == PlayStage.Aim || stage == PlayStage.Seat || stage == PlayStage.Pass || stage == PlayStage.Over;
        }

        /// <summary>흰 공에서 그만큼 (pt) 떨어진 손가락이 돈 각도 가운데 선이 도는 몫.</summary>
        internal double ShareAt(double points) => _turn.ShareAt(points);

        private void Turn(Vector2 point, double time)
        {
            if (_turn.TryTurn(point, CuePixel(), time)) _play.Aim(_turn.X, _turn.Y);
        }

        // 공을 톡 하면 한가운데를 겨누고, 고양이를 톡 하면 앞발을 들여다보고, 한 수에서 빈 구멍을 톡 하면 옮겨 앉는다. 겹치면 가까운 것이 이긴다.
        private void Tap(Vector2 point, bool isShort)
        {
            BallSet balls = _play.Match.Balls;
            float reach = Mathf.Max(_feel.TouchRadius * _layout.PixelsPerPoint, (float)_play.Setup.Tuning.BallRadius * _layout.PixelsPerUnit);
            float least = reach;
            int nearest = BallSet.None;
            for (int ball = 1; ball < balls.Count; ball++)
            {
                if (!balls.IsOn(ball)) continue;
                float distance = (_layout.ToPixel(balls.X(ball), balls.Y(ball)) - point).magnitude;
                if (distance >= least) continue;
                least = distance;
                nearest = ball;
            }

            for (int side = 0; side < PoolMatch.Sides; side++)
            {
                if (SeatDistance(_play.Match.SeatOf(side), point) >= least) continue;
                Peeked?.Invoke(side);
                return;
            }

            for (int pocket = 0; isShort && pocket < _play.Setup.Table.PocketCount; pocket++)
            {
                if (SeatDistance(pocket, point) < least && _play.MoveSeat(pocket)) return;
            }

            if (nearest != BallSet.None) _play.Aim(balls.X(nearest) - balls.X(BallSet.Cue), balls.Y(nearest) - balls.Y(BallSet.Cue));
        }

        private int SeatNear(Vector2 point)
        {
            float least = Mathf.Max(_feel.TouchRadius * _layout.PixelsPerPoint, _feel.SeatRadius * _layout.PixelsPerUnit);
            int nearest = PoolMatch.NoSeat;
            for (int pocket = 0; pocket < _play.Setup.Table.PocketCount; pocket++)
            {
                float distance = SeatDistance(pocket, point);
                if (distance >= least || !_play.Match.CanSit(pocket)) continue;
                least = distance;
                nearest = pocket;
            }

            return nearest;
        }

        private float SeatDistance(int pocket, Vector2 point)
        {
            ref readonly Pocket hole = ref _play.Setup.Table.PocketAt(pocket);
            return (_layout.ToPixel(hole.X, hole.Y) - point).magnitude;
        }

        private Vector2 CuePixel()
        {
            BallSet balls = _play.Match.Balls;
            return _layout.ToPixel(balls.X(BallSet.Cue), balls.Y(BallSet.Cue));
        }
    }
}
