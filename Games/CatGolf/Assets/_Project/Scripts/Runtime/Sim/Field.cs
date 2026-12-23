using System;

namespace CatGames.CatGolf.Sim
{
    /// <summary>
    /// 홀과 수치를 합친 판. 공의 한 틱(Step)과, 공·고양이가 지나갈 수 있는지를 답한다.
    /// 상태가 없어 미리보기, 본게임, 봇이 한 판을 함께 써도 된다. 사칙과 제곱근만 쓴다 (허브 §16.3).
    /// </summary>
    public sealed class Field
    {
        // 모찌 너머를 보는 셈에서 배의 가장자리는 눌린다 (반지름 제곱의 비율)
        private const double MochiSightScale = 0.8;

        // 이만큼도 못 벗어나면 떨며 낀 것이다. 가파른 비탈에서 되돌아 내려오는 공이 머무는 시간보다 짧게 걸리도록 작게 잡았다.
        private const double StuckDistance = 0.02;
        private const double Tiny = 1e-12;

        private readonly WallSegment[] _walls;
        private readonly ZoneData[] _zones;
        private readonly MochiData[] _mochis;
        private readonly PusherData[] _nabis;
        private readonly PusherData[] _kkamis;
        private readonly BoxData[] _boxes;
        private readonly ZoneData[] _forbidden;
        private readonly ZoneData[] _foils;
        private readonly double _cupX;
        private readonly double _cupY;
        private readonly double _cupRadiusSquared;
        private readonly double _cupSpeed;
        private readonly double _cupSpeedDrop;
        private readonly double _radius;
        private readonly double _wallReach;
        private readonly double _wallBounce;
        private readonly double _rollDrop;
        private readonly double _sandDrop;
        private readonly double _boxRadiusSquared;
        private readonly double _batMinSpeed;
        private readonly int _airTicks;
        private readonly int _holdTicks;
        private readonly int _nabiRestTicks;
        private readonly int _boxRestTicks;
        private readonly int _stuckTicks;

        public Field(HoleData hole, ShotTuning tuning)
        {
            Hole = hole;
            Tuning = tuning;
            _walls = hole.Walls;
            _zones = hole.Zones;
            _mochis = hole.Mochis;
            _nabis = hole.Nabis;
            _kkamis = hole.Kkamis;
            _boxes = hole.Boxes;
            _forbidden = Array.FindAll(hole.Zones, zone => zone.IsForbiddenToCat);
            _foils = Array.FindAll(hole.Zones, zone => zone.Kind == ZoneKind.Foil);
            _cupX = hole.CupX;
            _cupY = hole.CupY;
            _cupRadiusSquared = tuning.CupRadius * tuning.CupRadius;
            _cupSpeed = tuning.CupSpeed;
            _cupSpeedDrop = tuning.CupSpeed - tuning.CupEdgeSpeed;
            _radius = tuning.BallRadius;
            _wallReach = tuning.BallRadius + tuning.WallHalfThickness;
            _wallBounce = tuning.WallBounce;
            _rollDrop = tuning.RollDecel * SimClock.Dt;
            _sandDrop = tuning.SandDecel * SimClock.Dt;
            _boxRadiusSquared = tuning.BoxRadius * tuning.BoxRadius;
            _batMinSpeed = tuning.BatMinSpeed;
            _airTicks = SimClock.ToTicks(tuning.BatAirTime);
            _holdTicks = SimClock.ToTicks(tuning.MochiHoldTime);
            _nabiRestTicks = SimClock.ToTicks(tuning.NabiRestTime);
            _boxRestTicks = SimClock.ToTicks(tuning.BoxRestTime);
            _stuckTicks = SimClock.ToTicks(tuning.StuckTime);
        }

        public HoleData Hole { get; }
        public ShotTuning Tuning { get; }

        /// <summary>세기(곧은 바닥에서 굴러갈 거리)를 첫 빠르기로 바꾼다.</summary>
        public double SpeedForRange(double range)
        {
            return Math.Sqrt(2.0 * Tuning.RollDecel * range);
        }

        /// <summary>그 자리에서 톡 친 공.</summary>
        public BallState Tap(double x, double y, ShotInput shot)
        {
            shot.GetDirection(out double dx, out double dy);
            double speed = SpeedForRange(shot.Range);
            return BallState.At(x, y, dx * speed, dy * speed);
        }

        /// <summary>공을 한 틱 굴린다.</summary>
        public BallEnd Step(ref BallState ball)
        {
            ball.Touch = BallTouch.None;
            if (ball.NabiRestTicks > 0) ball.NabiRestTicks--;
            if (ball.BoxRestTicks > 0) ball.BoxRestTicks--;
            if (ball.HoldTicks > 0)
            {
                ball.HoldTicks--;
                if (ball.HoldTicks > 0) return BallEnd.Rolling;
                ball.VelocityX = 0.0;
                ball.VelocityY = 0.0;
                ResetAnchor(ref ball);
            }

            bool isInAir = ball.AirTicks > 0;
            double drop = 0.0;
            double vx = ball.VelocityX;
            double vy = ball.VelocityY;
            if (isInAir)
            {
                ball.AirTicks--;
            }
            else if (!ReadGround(ball.X, ball.Y, ref vx, ref vy, out drop))
            {
                return BallEnd.Water;
            }

            double speed = Math.Sqrt(vx * vx + vy * vy);
            double slowed = speed - drop;
            if (!isInAir)
            {
                if (slowed <= 0.0) return StopOrPush(ref ball);
                double keep = slowed / speed;
                vx *= keep;
                vy *= keep;
            }

            double x = ball.X + vx * SimClock.Dt;
            double y = ball.Y + vy * SimClock.Dt;
            HitWalls(ref ball, isInAir, ref x, ref y, ref vx, ref vy);
            bool isHeld = HitMochis(ref ball, ref x, ref y, ref vx, ref vy);
            ball.X = x;
            ball.Y = y;
            ball.VelocityX = vx;
            ball.VelocityY = vy;
            if (isHeld) return BallEnd.Rolling;

            MeetNabi(ref ball);
            EnterBox(ref ball);
            if (FallsIntoCup(ball)) return BallEnd.Holed;
            return IsStuck(ref ball) ? StopOrPush(ref ball) : BallEnd.Rolling;
        }

        /// <summary>덮쳐 친 공. 빠르기는 그 순간 그대로이고 방향만 바뀐다. 뜬다.</summary>
        public BallState Bat(in BallState ball, double directionX, double directionY)
        {
            double speed = BatSpeed(Math.Sqrt(ball.VelocityX * ball.VelocityX + ball.VelocityY * ball.VelocityY));
            BallState hit = Release(ball, directionX * speed, directionY * speed);
            hit.AirTicks = _airTicks;
            return hit;
        }

        /// <summary>덮쳐 잡은 공. 그 자리에 선다.</summary>
        public BallState Catch(in BallState ball)
        {
            return Release(ball, 0.0, 0.0);
        }

        /// <summary>덮쳐 치면 나가는 빠르기.</summary>
        public double BatSpeed(double speed)
        {
            return speed > _batMinSpeed ? speed : _batMinSpeed;
        }

        /// <summary>공이 컵 위에 있는가. 여기서 잡으면 덩크다.</summary>
        public bool IsOverCup(double x, double y)
        {
            double dx = x - _cupX;
            double dy = y - _cupY;
            return dx * dx + dy * dy < _cupRadiusSquared;
        }

        /// <summary>그 자리에 그 종류의 바닥이 있는가.</summary>
        public bool IsOn(ZoneKind kind, double x, double y)
        {
            foreach (ref readonly ZoneData zone in _zones.AsSpan())
            {
                if (zone.Kind == kind && zone.Contains(x, y)) return true;
            }

            return false;
        }

        /// <summary>고양이가 달려서는 들어가지 않는 자리인가 (물, 은박지).</summary>
        public bool IsForbiddenToCat(double x, double y)
        {
            foreach (ref readonly ZoneData zone in _forbidden.AsSpan())
            {
                if (zone.Contains(x, y)) return true;
            }

            return false;
        }

        /// <summary>두 자리 사이를 높은 벽이나 모찌가 막는가.</summary>
        public bool IsBlockedByHigh(double ax, double ay, double bx, double by)
        {
            foreach (ref readonly WallSegment wall in _walls.AsSpan())
            {
                if (wall.IsHigh && Geometry.Intersects(ax, ay, bx, by, wall)) return true;
            }

            foreach (ref readonly MochiData mochi in _mochis.AsSpan())
            {
                if (Geometry.PointToSegmentSquared(mochi.X, mochi.Y, ax, ay, bx, by) < mochi.Radius * mochi.Radius * MochiSightScale) return true;
            }

            return false;
        }

        /// <summary>
        /// 고양이가 곧게 달려갈 수 있는가. 길 표를 잇는 검사도, 달리며 하는 검사도 이 함수 하나다:
        /// 둘이 조금만 달라도 고양이가 은박지 모서리에 영영 낀다 (허브 §16.3).
        /// </summary>
        public bool CanWalk(double ax, double ay, double bx, double by)
        {
            foreach (ref readonly ZoneData zone in _forbidden.AsSpan())
            {
                if (zone.Crosses(ax, ay, bx, by)) return false;
            }

            return !IsBlockedByHigh(ax, ay, bx, by);
        }

        /// <summary>고양이가 그 자리의 공으로 뛰어 덮칠 수 있는가. 높은 벽과 은박지 너머로는 뛰지 않는다.</summary>
        public bool CanLeap(double catX, double catY, double ballX, double ballY)
        {
            double dx = ballX - catX;
            double dy = ballY - catY;
            if (dx * dx + dy * dy > Tuning.PounceReach * Tuning.PounceReach) return false;
            foreach (ref readonly ZoneData foil in _foils.AsSpan())
            {
                if (foil.Crosses(catX, catY, ballX, ballY)) return false;
            }

            return !IsForbiddenToCat(ballX, ballY) && !IsBlockedByHigh(catX, catY, ballX, ballY);
        }

        // 바닥이 공에게 하는 일. 물에 빠지면 false 다.
        private bool ReadGround(double x, double y, ref double vx, ref double vy, out double drop)
        {
            drop = _rollDrop;
            foreach (ref readonly ZoneData zone in _zones.AsSpan())
            {
                switch (zone.Kind)
                {
                    case ZoneKind.Water:
                        if (zone.Contains(x, y)) return false;
                        break;
                    case ZoneKind.Sand:
                        if (zone.Contains(x, y)) drop = _sandDrop;
                        break;
                    case ZoneKind.Slope:
                        if (!zone.Contains(x, y)) break;
                        vx += zone.PullX * SimClock.Dt;
                        vy += zone.PullY * SimClock.Dt;
                        break;
                }
            }

            return true;
        }

        // 선 공. 까미 앞이면 까미가 한 타에 한 번 민다.
        private BallEnd StopOrPush(ref BallState ball)
        {
            ball.VelocityX = 0.0;
            ball.VelocityY = 0.0;
            if (ball.IsKkamiDone) return BallEnd.Stopped;
            foreach (ref readonly PusherData kkami in _kkamis.AsSpan())
            {
                if (!kkami.Touches(ball.X, ball.Y)) continue;
                ball.VelocityX = kkami.VelocityX;
                ball.VelocityY = kkami.VelocityY;
                ball.IsKkamiDone = true;
                ball.Touch |= BallTouch.Kkami;
                ResetAnchor(ref ball);
                return BallEnd.Rolling;
            }

            return BallEnd.Stopped;
        }

        private void HitWalls(ref BallState ball, bool isInAir, ref double x, ref double y, ref double vx, ref double vy)
        {
            foreach (ref readonly WallSegment wall in _walls.AsSpan())
            {
                if (isInAir && !wall.IsHigh) continue;
                double dx = wall.X2 - wall.X1;
                double dy = wall.Y2 - wall.Y1;
                double px = x - wall.X1;
                double py = y - wall.Y1;
                double lengthSquared = dx * dx + dy * dy;
                double u = lengthSquared > 0.0 ? (px * dx + py * dy) / lengthSquared : 0.0;
                if (u < 0.0) u = 0.0;
                else if (u > 1.0) u = 1.0;
                double qx = px - u * dx;
                double qy = py - u * dy;
                double distanceSquared = qx * qx + qy * qy;
                if (distanceSquared >= _wallReach * _wallReach) continue;

                double distance = Math.Sqrt(distanceSquared);
                double nx;
                double ny;
                if (distance < Tiny)
                {
                    double length = Math.Sqrt(lengthSquared);
                    nx = -dy / length;
                    ny = dx / length;
                }
                else
                {
                    nx = qx / distance;
                    ny = qy / distance;
                }

                x += nx * (_wallReach - distance);
                y += ny * (_wallReach - distance);
                double into = vx * nx + vy * ny;
                if (into >= 0.0) continue;
                vx -= (1.0 + _wallBounce) * into * nx;
                vy -= (1.0 + _wallBounce) * into * ny;
                ball.Bounces++;
                ball.Touch |= wall.IsHigh ? BallTouch.HighWall : BallTouch.LowWall;
            }
        }

        // 모찌의 배에 파묻히면 true. 빠르기는 들어온 그대로 품는다.
        private bool HitMochis(ref BallState ball, ref double x, ref double y, ref double vx, ref double vy)
        {
            foreach (ref readonly MochiData mochi in _mochis.AsSpan())
            {
                double reach = mochi.Radius + _radius;
                double qx = x - mochi.X;
                double qy = y - mochi.Y;
                double distanceSquared = qx * qx + qy * qy;
                if (distanceSquared >= reach * reach) continue;
                double distance = Math.Sqrt(distanceSquared) + Tiny;
                double nx = qx / distance;
                double ny = qy / distance;
                x += nx * (reach - distance);
                y += ny * (reach - distance);
                if (vx * nx + vy * ny >= 0.0) continue;
                ball.HoldTicks = _holdTicks;
                ball.AirTicks = 0;
                ball.Bounces++;
                ball.Touch |= BallTouch.Mochi;
                return true;
            }

            return false;
        }

        private void MeetNabi(ref BallState ball)
        {
            if (ball.NabiRestTicks > 0) return;
            foreach (ref readonly PusherData nabi in _nabis.AsSpan())
            {
                if (!nabi.Touches(ball.X, ball.Y)) continue;
                ball.VelocityX = nabi.VelocityX;
                ball.VelocityY = nabi.VelocityY;
                ball.NabiRestTicks = _nabiRestTicks;
                ball.Touch |= BallTouch.Nabi;
                return;
            }
        }

        private void EnterBox(ref BallState ball)
        {
            if (ball.BoxRestTicks > 0) return;
            foreach (ref readonly BoxData box in _boxes.AsSpan())
            {
                double dx = ball.X - box.InX;
                double dy = ball.Y - box.InY;
                if (dx * dx + dy * dy > _boxRadiusSquared) continue;
                double speed = Math.Sqrt(ball.VelocityX * ball.VelocityX + ball.VelocityY * ball.VelocityY);
                ball.X = box.BallOutX;
                ball.Y = box.BallOutY;
                ball.VelocityX = box.DirectionX * speed;
                ball.VelocityY = box.DirectionY * speed;
                ball.BoxRestTicks = _boxRestTicks;
                ball.Touch |= BallTouch.Box;
                return;
            }
        }

        // 가운데에 가까울수록 빠른 공도 떨어진다
        private bool FallsIntoCup(in BallState ball)
        {
            double dx = ball.X - _cupX;
            double dy = ball.Y - _cupY;
            double distanceSquared = dx * dx + dy * dy;
            if (distanceSquared >= _cupRadiusSquared) return false;
            double limit = _cupSpeed - _cupSpeedDrop * distanceSquared / _cupRadiusSquared;
            return Math.Sqrt(ball.VelocityX * ball.VelocityX + ball.VelocityY * ball.VelocityY) < limit;
        }

        // 가파른 비탈이 벽으로 미는 공은 빠르기가 0 이 되지 않는다. 자리를 못 벗어나면 선 것으로 친다.
        private bool IsStuck(ref BallState ball)
        {
            double dx = ball.X - ball.AnchorX;
            double dy = ball.Y - ball.AnchorY;
            if (dx * dx + dy * dy > StuckDistance * StuckDistance)
            {
                ResetAnchor(ref ball);
                return false;
            }

            return ++ball.StuckTicks >= _stuckTicks;
        }

        private static void ResetAnchor(ref BallState ball)
        {
            ball.AnchorX = ball.X;
            ball.AnchorY = ball.Y;
            ball.StuckTicks = 0;
        }

        // 덮친 자리에서 새로 나가는 공. 나비가 쉬는 시간과 까미의 "한 타에 한 번" 은 이어진다.
        private static BallState Release(in BallState ball, double vx, double vy)
        {
            BallState free = BallState.At(ball.X, ball.Y, vx, vy);
            free.NabiRestTicks = ball.NabiRestTicks;
            free.BoxRestTicks = ball.BoxRestTicks;
            free.IsKkamiDone = ball.IsKkamiDone;
            free.Touch = BallTouch.Paw;
            return free;
        }
    }
}
