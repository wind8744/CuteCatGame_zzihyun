using UnityEngine;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.View
{
    /// <summary>
    /// "당겨라" 를 손으로 보일 때를 정한다. 처음 두 홀에서, 톡은 처음 칠 때까지, 덮치기는 처음 당겨서 칠 때까지다 (S1b 의 이해 시험에서 나온 것).
    /// 배운 것은 GameFlow 를 거쳐 저장에 남는다.
    /// </summary>
    internal sealed class GuideCoach
    {
        private const int LastTaughtHole = 2;
        private const float FirstWait = 0.8f;
        private const float PullLength = 1.5f;

        // 방의 아래 끝에서 시작해 빈 띠로 당긴다: 엄지가 닿는 곳이고, 얼굴과 길을 덮지 않는다
        private const float BelowRoom = 0.35f;
        private const float SideRoom = 0.6f;

        private readonly HolePlay _play;
        private readonly GameFlow _flow;
        private readonly bool _isTaughtHole;
        private readonly Rect _bounds;
        private readonly Vector2 _cup;
        private float _rest;

        public GuideCoach(HolePlay play, GameFlow flow, int holeNumber)
        {
            _play = play;
            _flow = flow;
            _isTaughtHole = holeNumber <= LastTaughtHole;
            HoleData hole = play.Field.Hole;
            _bounds = HoleFraming.BoundsOf(hole);
            _cup = new Vector2((float)hole.CupX, (float)hole.CupY);
        }

        public void Hear(in GolfMoment moment)
        {
            if (moment.Kind == MomentKind.Tapped) _flow.HasLearnedTap = true;
            else if (moment.Kind == MomentKind.BallHit || moment.Kind == MomentKind.BellyHit) _flow.HasLearnedPounce = true;
        }

        public PullGuide Read(Vector2 ball, float seconds)
        {
            if (!_isTaughtHole) return default;
            if (_play.Session.CanTap && !_flow.HasLearnedTap)
            {
                _rest += seconds;
                return _rest >= FirstWait ? At(ball) : default;
            }

            _rest = 0f;
            bool isPounceTime = _play.Session.IsRolling && (_play.Session.Stroke.CanPounce || _play.IsPouncing) && !_flow.HasLearnedPounce;
            if (!isPounceTime) return default;
            Vector2 contact = _play.HasPounceTrack ? new Vector2((float)_play.PounceTrack[0].X, (float)_play.PounceTrack[0].Y) : ball;
            return At(contact);
        }

        // 나갈 쪽(컵)의 반대로 당긴다. 당기는 방향을 바꿨으면 그쪽으로 당긴다.
        private PullGuide At(Vector2 ball)
        {
            Vector2 pull = (_play.IsPullForward ? _cup - ball : ball - _cup).normalized * PullLength;

            // 공보다 컵이 아래면 위로 당기게 된다. 그때도 방의 아래 끝에서 끝난다.
            var place = new Vector2(_bounds.center.x + SideRoom, _bounds.yMin - BelowRoom - Mathf.Max(0f, pull.y));
            return new PullGuide(place, pull);
        }
    }
}
