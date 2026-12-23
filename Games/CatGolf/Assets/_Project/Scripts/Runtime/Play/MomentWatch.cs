using System;
using UnityEngine;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Play
{
    /// <summary>
    /// 지난번에 본 뒤로 지나간 틱을 훑어 일어난 일을 알린다. 상태를 읽기만 하므로 켜도 꺼도 결과가 같다.
    /// 프레임마다 시간이 흐른 뒤에 한 번 부른다: 누른 프레임에 그림과 소리가 시작한다. 할당하지 않는다.
    /// </summary>
    public sealed class MomentWatch
    {
        // 당김 10 % 마다 똑딱 (허브 §12)
        private const int AimSteps = 10;

        private readonly HolePlay _play;
        private int _restarts;
        private int _strokes;
        private int _tick;
        private int _aimStep;
        private bool _wasReady;
        private bool _hasLeaped;
        private Vector2 _lastBall;

        public MomentWatch(HolePlay play)
        {
            _play = play;
            _restarts = play.Restarts;
            _strokes = play.Session.Strokes;
            _tick = play.Session.Stroke.CurrentTick;
            _lastBall = new Vector2((float)play.Session.BallX, (float)play.Session.BallY);
        }

        public event Action<GolfMoment> Happened;

        /// <summary>지난번 뒤로 일어난 일을 차례로 알린다.</summary>
        public void Step()
        {
            HoleSession session = _play.Session;
            if (_play.Restarts != _restarts)
            {
                int thrown = _strokes;
                _restarts = _play.Restarts;
                _strokes = 0;
                Tell(MomentKind.Restarted, _lastBall, Vector2.zero, thrown);
            }

            StepAim();
            if (session.Strokes != _strokes) Begin(session);
            if (session.Strokes == 0)
            {
                _lastBall = new Vector2((float)session.BallX, (float)session.BallY);
                return;
            }

            Stroke stroke = session.Stroke;
            while (_tick < stroke.CurrentTick) Look(stroke, ++_tick);

            // 뛰는 것은 틱이 아니라 손가락의 일이다: 놓은 그 프레임에 알린다
            if (!_hasLeaped && stroke.HasPounced && _play.Session.IsRolling) Leap(stroke);
            _lastBall = PlaceOf(stroke.BallAt(_tick));
        }

        private void StepAim()
        {
            int step = _play.IsAiming && _play.HasShot ? Mathf.FloorToInt(_play.Strength * AimSteps) + 1 : 0;
            if (step == _aimStep) return;
            _aimStep = step;
            if (step > 0) Tell(MomentKind.AimTicked, _lastBall, Vector2.zero, _play.Strength);
        }

        private void Begin(HoleSession session)
        {
            _strokes = session.Strokes;
            _tick = 0;
            _wasReady = false;
            _hasLeaped = false;
            ref readonly BallState ball = ref session.Stroke.BallAt(0);
            Tell(MomentKind.Tapped, PlaceOf(ball), DirectionOf(ball), _play.Strength);
        }

        private void Leap(Stroke stroke)
        {
            _hasLeaped = true;
            Tell(MomentKind.Leaped, PlaceOf(stroke.Ball), DirectionOf(stroke.Ball), 0f);
        }

        private void Look(Stroke stroke, int tick)
        {
            ref readonly BallState before = ref stroke.BallAt(tick - 1);
            ref readonly BallState ball = ref stroke.BallAt(tick);
            bool isLast = tick == stroke.LastTick;
            bool isHoled = isLast && stroke.Outcome == BallEnd.Holed;
            if (!_wasReady && stroke.CanPounceAt(tick))
            {
                _wasReady = true;
                Tell(MomentKind.PounceReady, PlaceOf(ball), DirectionOf(ball), 0f);
            }

            bool isContact = tick == stroke.ContactTick;
            if (isContact)
            {
                if (!_hasLeaped) Leap(stroke);
                TellContact(before, ball, isHoled);
            }
            else
            {
                TellTouch(before, ball);
            }

            TellCat(stroke.CatAt(tick - 1), stroke.CatAt(tick));

            if (!isHoled && ball.AirTicks == 0 && _play.Field.IsOverCup(before.X, before.Y) && !_play.Field.IsOverCup(ball.X, ball.Y))
            {
                Tell(MomentKind.LippedOut, PlaceOf(ball), DirectionOf(ball), SpeedOf(ball));
            }

            if (!isLast) return;
            if (stroke.Outcome == BallEnd.Water) Tell(MomentKind.Splashed, PlaceOf(ball), DirectionOf(before), SpeedOf(before));
            else if (!isHoled) Tell(MomentKind.Stopped, PlaceOf(ball), Vector2.zero, 0f);
            else if (!isContact) Tell(MomentKind.Holed, PlaceOf(ball), Vector2.zero, 0f);
        }

        private void TellContact(in BallState before, in BallState ball, bool isHoled)
        {
            if (_play.Pounce.Kind == PounceKind.Catch)
            {
                Tell(isHoled ? MomentKind.Dunked : MomentKind.BallCaught, PlaceOf(ball), Vector2.zero, 0f);
                return;
            }

            Tell(before.HoldTicks > 0 ? MomentKind.BellyHit : MomentKind.BallHit, PlaceOf(ball), DirectionOf(ball), SpeedOf(ball));
        }

        private void TellTouch(in BallState before, in BallState ball)
        {
            if ((ball.Touch & BallTouch.HighWall) != 0) Tell(MomentKind.WallBounced, PlaceOf(ball), DirectionOf(ball), SpeedOf(before));
            else if ((ball.Touch & BallTouch.LowWall) != 0) Tell(MomentKind.BooksBounced, PlaceOf(ball), DirectionOf(ball), SpeedOf(before));
            if (before.HoldTicks == 0 && ball.HoldTicks > 0) Tell(MomentKind.BellyEntered, PlaceOf(ball), Vector2.zero, SpeedOf(before));
            else if (before.HoldTicks > 0 && ball.HoldTicks == 0) Tell(MomentKind.BellyLeft, PlaceOf(ball), DirectionOf(ball), SpeedOf(ball));
            if ((ball.Touch & BallTouch.Nabi) != 0) Tell(MomentKind.NabiBatted, PlaceOf(ball), DirectionOf(ball), SpeedOf(ball));
            if ((ball.Touch & BallTouch.Kkami) != 0) Tell(MomentKind.KkamiPushed, PlaceOf(ball), DirectionOf(ball), SpeedOf(ball));
            if ((ball.Touch & BallTouch.Box) != 0)
            {
                Tell(MomentKind.BoxEntered, PlaceOf(before), DirectionOf(before), SpeedOf(before));
                Tell(MomentKind.BoxLeft, PlaceOf(ball), DirectionOf(ball), SpeedOf(ball));
            }

            if (!IsRollingOnSand(before) && IsRollingOnSand(ball)) Tell(MomentKind.SandEntered, PlaceOf(ball), DirectionOf(ball), SpeedOf(before));
        }

        private bool IsRollingOnSand(in BallState ball)
        {
            return ball.AirTicks == 0 && _play.Field.IsOn(ZoneKind.Sand, ball.X, ball.Y);
        }

        private void TellCat(in CatState before, in CatState cat)
        {
            if (cat.HasCatnip && !before.HasCatnip) Tell(MomentKind.CatnipStepped, PlaceOf(cat), Vector2.zero, 0f);
            if (cat.Mode == before.Mode) return;
            if (cat.Mode == CatMode.Napping) Tell(MomentKind.SunNapped, PlaceOf(cat), Vector2.zero, 0f);
            if (cat.Mode == CatMode.InBox) Tell(MomentKind.CatBoxed, PlaceOf(before), Vector2.zero, 0f);
            else if (before.Mode == CatMode.InBox) Tell(MomentKind.CatUnboxed, PlaceOf(cat), Vector2.zero, 0f);
        }

        private void Tell(MomentKind kind, Vector2 place, Vector2 direction, float power)
        {
            Happened?.Invoke(new GolfMoment(kind, place, direction, power));
        }

        private static Vector2 PlaceOf(in BallState ball)
        {
            return new Vector2((float)ball.X, (float)ball.Y);
        }

        private static Vector2 PlaceOf(in CatState cat)
        {
            return new Vector2((float)cat.X, (float)cat.Y);
        }

        private static Vector2 DirectionOf(in BallState ball)
        {
            return new Vector2((float)ball.VelocityX, (float)ball.VelocityY).normalized;
        }

        private static float SpeedOf(in BallState ball)
        {
            return new Vector2((float)ball.VelocityX, (float)ball.VelocityY).magnitude;
        }
    }
}
