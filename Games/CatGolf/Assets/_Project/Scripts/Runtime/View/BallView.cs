using UnityEngine;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.View
{
    /// <summary>
    /// 공: 가는 쪽으로 구르고, 뜨면 그림자와 떨어지고, 컵에 떨어진다. 물에 빠지면 가라앉았다가 친 자리로 통통 돌아온다. 홀이 열리면 티로 굴러 들어오고 다시 하기면 온 길을 거꾸로 돌아온다 (허브 §12).
    /// 들어오기와 돌아오기, 되감기는 그림뿐이다: 그동안에도 겨눌 수 있고, 누르면 바로 제자리에 온다.
    /// </summary>
    internal sealed class BallView
    {
        /// <summary>가장 높이 떴을 때 그림이 올라가는 높이(u)와 커지는 정도.</summary>
        internal const float LiftHeight = 0.55f;
        internal const float LiftScale = 0.22f;

        private const float RollStep = 0.17f;
        private const float ShadowLiftScale = 0.6f;
        private const float EnterTime = 0.6f;
        private const float EnterDistance = 2.2f;
        private const float EnterHop = 0.8f;
        private const float RewindTime = 0.35f;
        private const float DrownTime = 0.25f;
        private const float ReturnTime = 0.45f;
        private const int ReturnHops = 2;
        private const float ReturnHop = 1.1f;
        private const float PathGap = 0.12f;
        private const int PathCapacity = 1024;
        private const float SinkTime = 0.28f;
        private const float SunkScale = 0.55f;
        private const float RimPush = 0.5f;
        private const float PressSquash = 0.14f;
        private const float SquashTime = 0.09f;
        private const float HitSquash = 0.4f;

        private readonly HolePlay _play;
        private readonly PlayArtAsset _art;
        private readonly SpriteRenderer _ball;
        private readonly SpriteRenderer _shadow;
        private readonly Vector2 _cup;
        private readonly float _cupRadius;
        private readonly Vector2[] _path = new Vector2[PathCapacity];
        private int _pathCount;
        private float _enterLeft = EnterTime;
        private float _rewindLeft;
        private float _splashLeft;
        private Vector2 _splash;
        private float _rolled;
        private float _sinceHoled;
        private float _hitSquash;
        private Vector2 _hitDirection;
        private Vector2 _lastGround;
        private bool _isPlaced;
        private BallKind _kind;

        public BallView(PlayArtAsset art, BallKind kind, Transform parent, HolePlay play)
        {
            _kind = kind;
            _play = play;
            _art = art;
            var pen = new SpritePen(parent, art.SpriteMaterial, "Ball");
            _shadow = pen.Add("Shadow", art.BallShadow, ViewOrder.BallShadow);
            _ball = pen.Add("Ball", art.GetBallRoll(kind, 0), ViewOrder.Ball);
            HoleData hole = play.Field.Hole;
            _cup = new Vector2((float)hole.CupX, (float)hole.CupY);
            _cupRadius = (float)play.Field.Tuning.CupRadius;
        }

        /// <summary>그려진 공 (뜬 만큼 위).</summary>
        public Vector2 Shown { get; private set; }

        /// <summary>그려진 공의 바닥 자리.</summary>
        public Vector2 Ground { get; private set; }

        public SpriteRenderer Renderer => _ball;

        /// <summary>어느 공의 그림인가. 굴러가는 성질은 모두 같다.</summary>
        public BallKind Kind
        {
            set
            {
                _kind = value;
                _ball.sprite = _art.GetBallRoll(value, Step);
            }
        }

        // 지금까지 구른 걸음의 수
        private int Step => (int)(_rolled / RollStep);

        /// <summary>들어오거나 되감는 중이다. 아직 규칙의 자리에 있지 않다.</summary>
        public bool IsArriving => _enterLeft > 0f || _rewindLeft > 0f || _splashLeft > 0f;

        public void Hear(in GolfMoment moment)
        {
            switch (moment.Kind)
            {
                case MomentKind.Restarted:
                    _enterLeft = 0f;
                    _splashLeft = 0f;
                    _rewindLeft = _pathCount > 1 ? RewindTime : 0f;
                    break;
                case MomentKind.Splashed:
                    _splashLeft = DrownTime + ReturnTime;
                    _splash = moment.Place;
                    break;
                case MomentKind.Tapped:
                case MomentKind.BallHit:
                case MomentKind.BellyHit:
                    _hitSquash = moment.Kind == MomentKind.Tapped ? HitSquash * moment.Power : HitSquash;
                    _hitDirection = moment.Direction;
                    break;
            }
        }

        public void Draw(in PlayPose pose, float seconds)
        {
            if (_play.IsHeld || _play.Session.IsRolling)
            {
                if (_rewindLeft > 0f) _pathCount = 0;
                _enterLeft = 0f;
                _rewindLeft = 0f;
                _splashLeft = 0f;
            }

            float lift = pose.BallLift;
            Vector2 ground = pose.Ball + RoundRim(pose);
            if (_enterLeft > 0f) ground = Enter(pose.Ball, seconds, out lift);
            else if (_rewindLeft > 0f) ground = Rewind(pose.Ball, seconds);
            else if (_splashLeft > 0f) ground = Return(pose.Ball, seconds, out lift);
            else Remember(ground);

            _sinceHoled = _play.Session.IsHoled ? _sinceHoled + seconds : 0f;
            float sink = Mathf.Clamp01(_sinceHoled / SinkTime);
            float drown = _splashLeft > ReturnTime ? 1f - (_splashLeft - ReturnTime) / DrownTime : 0f;
            if (_play.Session.IsHoled) ground = Vector2.Lerp(ground, _cup, sink);
            Roll(ground);
            float scale = (1f + lift * LiftScale) * Mathf.Lerp(1f, SunkScale, Mathf.Max(sink * sink, drown));
            Ground = ground;
            Shown = ground + Vector2.up * (lift * LiftHeight);
            SpritePen.Put(_ball.transform, Shown, scale);
            Squash(scale, seconds);
            SpritePen.Show(_ball, sink < 1f);
            SpritePen.Show(_shadow, sink <= 0f && drown <= 0f);
            SpritePen.Put(_shadow.transform, ground + new Vector2(0.03f, -0.13f), 1f + lift * ShadowLiftScale);
        }

        // 컵이 받기엔 빠른 공이다. 규칙의 길은 곧지만, 그림은 가까운 쪽 가장자리로 밀려 돌아 나간다.
        private Vector2 RoundRim(in PlayPose pose)
        {
            Stroke stroke = _play.Session.Stroke;
            if (!_play.Session.IsRolling || pose.BallLift > 0f) return Vector2.zero;
            Vector2 fromCup = pose.Ball - _cup;
            float inside = 1f - fromCup.magnitude / _cupRadius;
            if (inside <= 0f) return Vector2.zero;
            var along = new Vector2((float)stroke.Ball.VelocityX, (float)stroke.Ball.VelocityY).normalized;
            var across = new Vector2(-along.y, along.x);
            float side = Vector2.Dot(fromCup, across) >= 0f ? 1f : -1f;
            return across * (side * inside * _cupRadius * RimPush);
        }

        // 벽을 넘어 통 떨어진 뒤 티까지 구른다
        private Vector2 Enter(Vector2 tee, float seconds, out float lift)
        {
            const float HopPart = 0.55f;
            _enterLeft = Mathf.Max(0f, _enterLeft - seconds);
            float part = 1f - _enterLeft / EnterTime;
            float hop = Mathf.Clamp01(part / HopPart);
            lift = EnterHop * 4f * hop * (1f - hop);
            float left = (1f - part) * (1f - part);
            return tee + Vector2.down * (EnterDistance * left);
        }

        // 물에 잠겼다가 친 자리까지 두 번 튀어 돌아온다
        private Vector2 Return(Vector2 from, float seconds, out float lift)
        {
            _splashLeft = Mathf.Max(0f, _splashLeft - seconds);
            lift = 0f;
            if (_splashLeft > ReturnTime) return _splash;
            float part = 1f - _splashLeft / ReturnTime;
            float hop = part * ReturnHops % 1f;
            lift = part < 1f ? ReturnHop * 4f * hop * (1f - hop) * (1f - 0.5f * part) : 0f;
            return Vector2.Lerp(_splash, from, part);
        }

        private Vector2 Rewind(Vector2 tee, float seconds)
        {
            _rewindLeft = Mathf.Max(0f, _rewindLeft - seconds);
            float part = _rewindLeft / RewindTime;
            float at = part * part * (3f - 2f * part) * (_pathCount - 1);
            int index = Mathf.Min((int)at, _pathCount - 2);
            Vector2 place = Vector2.Lerp(_path[index], _path[index + 1], at - index);
            if (_rewindLeft > 0f) return place;
            _pathCount = 0;
            return tee;
        }

        // 그려진 길을 남긴다. 넘치면 하나 걸러 버려 성기게 한다.
        private void Remember(Vector2 ground)
        {
            if (_play.Session.Strokes == 0) _pathCount = 0;
            if (_pathCount > 0 && (ground - _path[_pathCount - 1]).sqrMagnitude < PathGap * PathGap) return;
            if (_pathCount == PathCapacity)
            {
                for (int i = 0; 2 * i < PathCapacity; i++) _path[i] = _path[2 * i];
                _pathCount = PathCapacity / 2;
            }

            _path[_pathCount++] = ground;
        }

        private void Roll(Vector2 ground)
        {
            const float RollsUp = -90f;
            if (!_isPlaced)
            {
                _isPlaced = true;
                _lastGround = ground;
            }

            Vector2 moved = ground - _lastGround;
            if (moved.sqrMagnitude < 1e-8f) return;
            _lastGround = ground;
            _rolled += moved.magnitude;
            _ball.sprite = _art.GetBallRoll(_kind, Step);
            SpritePen.Turn(_ball.transform, moved, RollsUp);
        }

        // 당기는 동안에는 살짝 눌리고, 맞은 순간에는 가는 쪽으로 납작했다가 튀어 나간다. 멈춘 동안에는 납작한 채다.
        private void Squash(float scale, float seconds)
        {
            if (_hitSquash > 0f)
            {
                SpritePen.Turn(_ball.transform, _hitDirection, -90f);
                _ball.transform.localScale = new Vector3(scale * (1f + _hitSquash * 0.5f), scale * (1f - _hitSquash), 1f);
                if (!_play.IsHitStopped) _hitSquash = Mathf.MoveTowards(_hitSquash, 0f, seconds / SquashTime * HitSquash);
                return;
            }

            if (_play.IsAiming && _play.HasShot) _ball.transform.localScale *= 1f - PressSquash * _play.Strength;
        }
    }
}
