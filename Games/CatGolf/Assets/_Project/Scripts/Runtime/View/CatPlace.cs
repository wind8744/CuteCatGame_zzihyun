using UnityEngine;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.View
{
    /// <summary>
    /// 고양이를 그릴 자리. 공이 구르는 동안은 시뮬레이션의 고양이 그대로이고, 공이 서 있는 동안은 공 뒤로 걸어온다.
    /// 규칙의 고양이는 톡마다 공 뒤에서 새로 출발하므로, 멀리 있던 그림이 순간 이동하지 않게 둘 사이를 짧게 잇는다.
    /// </summary>
    public sealed class CatPlace
    {
        // 멀어도 이 시간 안에 온다 (허브 §4.1 의 멈춤)
        private const float ArriveTime = 0.6f;
        private const float CatchUpTime = 0.12f;
        private const float Near = 0.01f;

        private readonly HolePlay _play;
        private Vector2 _side = Vector2.down;
        private Vector2 _gap;
        private float _speed;
        private bool _wasRolling;
        private bool _isPlaced;

        public CatPlace(HolePlay play)
        {
            _play = play;
        }

        public Vector2 Position { get; private set; }

        /// <summary>프레임마다 한 번. seconds 는 실제 시간이다.</summary>
        public void Step(in PlayPose pose, float seconds)
        {
            bool isRolling = _play.Session.IsRolling || _play.Session.IsHoled;
            if (isRolling) Follow(pose.Cat, seconds);
            else Return(pose.Ball, seconds);
            _wasRolling = isRolling;
        }

        private void Follow(Vector2 cat, float seconds)
        {
            if (!_wasRolling) _gap = Position - cat;
            _gap = Vector2.MoveTowards(_gap, Vector2.zero, seconds / CatchUpTime * Mathf.Max(_gap.magnitude, Near));
            Position = cat + _gap;
        }

        private void Return(Vector2 ball, float seconds)
        {
            Vector2 target = _play.HasShot ? Stance(_play.Preview.CatAt(0)) : ball + _side * (float)_play.Field.Tuning.CatStanceDistance;
            if (!_isPlaced)
            {
                _isPlaced = true;
                Position = target;
                return;
            }

            // 공이 막 섰다. 온 쪽에 그대로 서는 것이 가장 가깝다. 다시 하기면 처음 자리다.
            if (_wasRolling)
            {
                _side = _play.Session.Strokes == 0 ? Vector2.down : SideToward(ball);
                target = ball + _side * (float)_play.Field.Tuning.CatStanceDistance;
            }

            float distance = Vector2.Distance(Position, target);
            if (_wasRolling || distance > _speed * ArriveTime) _speed = Mathf.Max((float)_play.Field.Tuning.CatSpeed, distance / ArriveTime);
            Position = Vector2.MoveTowards(Position, target, _speed * seconds);
        }

        private Vector2 SideToward(Vector2 ball)
        {
            Vector2 side = Position - ball;
            if (side.sqrMagnitude < Near) return Vector2.down;
            side.Normalize();
            Vector2 spot = ball + side * (float)_play.Field.Tuning.CatStanceDistance;
            return _play.Field.CanWalk(ball.x, ball.y, spot.x, spot.y) ? side : -side;
        }

        private static Vector2 Stance(CatState cat)
        {
            return new Vector2((float)cat.X, (float)cat.Y);
        }
    }
}
