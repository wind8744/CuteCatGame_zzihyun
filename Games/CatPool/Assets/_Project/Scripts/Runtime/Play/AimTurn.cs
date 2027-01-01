using System;
using UnityEngine;
using CatGames.CatPool.Data;

namespace CatGames.CatPool.Play
{
    /// <summary>
    /// 겨눔을 돌리는 손가락의 셈 (허브 §5): 내 공 둘레를 돈 각도의 몫만큼 선이 돈다. 떼기 직전에 밀린 만큼은 되돌린다.
    /// 어느 놀이의 손이든 이것을 쓴다. 자리는 화면 픽셀이고, 할당하지 않는다.
    /// </summary>
    public sealed class AimTurn
    {
        // 곱게 겨누면 선이 도는 몫이 이만큼이다 (허브 §16: 손가락의 4분의 1)
        private const double FineShare = 0.5;

        private readonly PoolFeelAsset _feel;
        private readonly TableLayout _layout;
        private readonly SlipGuard _slip = new SlipGuard();
        private double _fromX;
        private double _fromY;
        private double _turned;
        private Vector2 _lastArm;
        private bool _hasArm;

        public AimTurn(PoolFeelAsset feel, TableLayout layout)
        {
            _feel = feel;
            _layout = layout;
        }

        /// <summary>겨눔을 더 곱게 (허브 §16).</summary>
        public bool IsFine { get; set; }

        /// <summary>돌린 겨눔.</summary>
        public double X { get; private set; }
        public double Y { get; private set; }

        /// <summary>지금의 겨눔에서 돌리기 시작한다.</summary>
        public void Begin(double aimX, double aimY, double time)
        {
            _fromX = aimX;
            _fromY = aimY;
            _turned = 0.0;
            _hasArm = false;
            _slip.Clear();
            _slip.Keep(0.0, time);
        }

        /// <summary>손가락이 내 공 둘레를 돈 각도의 몫만큼 선을 돌린다. 공 바로 곁이라 돌릴 것이 없으면 false 다. 몫을 조각마다 곱해 더하므로 손가락이 가까워지거나 멀어지기만 하면 선은 그대로다.</summary>
        /// <param name="cue">내 공의 자리.</param>
        public bool TryTurn(Vector2 point, Vector2 cue, double time)
        {
            Vector2 arm = (point - cue) / _layout.PixelsPerPoint;
            if (arm.magnitude < _feel.LeastTurnRadius)
            {
                // 흰 공 바로 곁에서는 각도가 뜻이 없다. 벗어난 데서 다시 잰다.
                _hasArm = false;
                return false;
            }

            // 한 번에 흰 공 위를 가로질러 뛴 손가락은 어느 쪽으로 돌았는지 알 수 없다. 거기서도 다시 잰다.
            if (_hasArm && DistanceToPath(_lastArm, arm) >= _feel.LeastTurnRadius)
            {
                double step = Math.Atan2(_lastArm.x * arm.y - _lastArm.y * arm.x, _lastArm.x * arm.x + _lastArm.y * arm.y);
                _turned += step * (ShareAt(_lastArm.magnitude) + ShareAt(arm.magnitude)) * 0.5;
            }

            _hasArm = true;
            _lastArm = arm;
            _slip.Keep(_turned, time);
            TurnTo(_turned);
            return true;
        }

        /// <summary>손가락을 뗐다. 떨어지며 밀린 것이면 그만큼 되돌리고 true 다.</summary>
        public bool TrySettle(Vector2 point, Vector2 cue, double time)
        {
            double kept = _slip.ValueAt(time - _feel.SlipSeconds);
            double radius = (point - cue).magnitude / _layout.PixelsPerPoint;
            if (Math.Abs(kept - _turned) * radius > _feel.SlipDistance * ShareAt(radius)) return false;
            TurnTo(kept);
            return true;
        }

        /// <summary>
        /// 내 공에서 그만큼 (pt) 떨어진 손가락이 돈 각도 가운데 선이 도는 몫. 가까울수록 거리에 곧게 비례해 준다.
        /// 그래서 가까이 대도 떨리는 손가락이 선을 더 흔들지 않는다.
        /// </summary>
        internal double ShareAt(double points)
        {
            return _feel.TurnShare * (IsFine ? FineShare : 1.0) * Math.Min(1.0, points / _feel.FullTurnRadius);
        }

        // 흰 공(원점)에서 from 과 to 를 잇는 곧은 길까지
        private static float DistanceToPath(Vector2 from, Vector2 to)
        {
            Vector2 way = to - from;
            float squared = way.sqrMagnitude;
            if (squared <= 0f) return from.magnitude;
            return (from + way * Mathf.Clamp01(-Vector2.Dot(from, way) / squared)).magnitude;
        }

        private void TurnTo(double angle)
        {
            double cos = Math.Cos(angle);
            double sin = Math.Sin(angle);
            X = _fromX * cos - _fromY * sin;
            Y = _fromX * sin + _fromY * cos;
        }
    }
}
