using UnityEngine;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.View
{
    /// <summary>
    /// 손으로 가르칠 때를 정한다. 톡은 처음 두 홀에서 처음 칠 때까지, 당겨 덮치기는 거실에서 처음 당겨서 칠 때까지다 (S1b 의 이해 시험에서 나온 것).
    /// "놓아주기" 홀에서는 첫 타를 놓친 다음부터, 덮쳐서 당기지 않고 떼는 것을 보인다.
    /// 배운 것은 이미 있는 저장에서 안다: 앞의 둘은 규칙서의 섹션(GameFlow), 놓아주기는 그 홀의 발바닥 도장이다. 받으면 다시 나오지 않는다.
    /// </summary>
    internal sealed class GuideCoach
    {
        private const int LastTapHole = 2;

        // 거실의 끝. 둘째 홀을 덮치지 않고 넘긴 사람에게도 한 번은 보인다.
        private const int LastPounceHole = HoleNumbers.CourseLength;
        private const float FirstWait = 0.8f;
        private const float PullLength = 1.5f;

        // 방의 아래 끝에서 시작해 빈 띠로 당긴다: 엄지가 닿는 곳이고, 얼굴과 길을 덮지 않는다
        private const float BelowRoom = 0.35f;
        private const float SideRoom = 0.6f;

        private readonly HolePlay _play;
        private readonly GameFlow _flow;
        private readonly int _number;
        private readonly Rect _bounds;
        private readonly Vector2 _cup;
        private float _rest;

        public GuideCoach(HolePlay play, GameFlow flow, int holeNumber)
        {
            _play = play;
            _flow = flow;
            _number = holeNumber;
            HoleData hole = play.Field.Hole;
            _bounds = HoleFraming.BoundsOf(hole);
            _cup = new Vector2((float)hole.CupX, (float)hole.CupY);
        }

        private bool IsTapTaught => _number <= LastTapHole && !_flow.HasLearnedTap;
        private bool IsPullTaught => _number <= LastPounceHole && !_flow.HasLearnedPounce;

        // 첫 타는 스스로 해 보게 둔다. 오늘의 홀에는 발바닥 도장이 없으므로 가르치지 않는다.
        private bool IsCatchTaught => HoleNumbers.AsksForCatch(_number) && !_flow.IsDaily && _play.TotalStrokes > 1 && !_flow.HasTrick(_number);

        public void Hear(in GolfMoment moment)
        {
            if (moment.Kind == MomentKind.Tapped) _flow.HasLearnedTap = true;
            else if (moment.Kind == MomentKind.BallHit || moment.Kind == MomentKind.BellyHit) _flow.HasLearnedPounce = true;
        }

        public PullGuide Read(Vector2 ball, float seconds)
        {
            if (_play.Session.CanTap && IsTapTaught)
            {
                _rest += seconds;
                return _rest >= FirstWait ? At(PullFrom(ball)) : default;
            }

            _rest = 0f;
            bool isPounceTime = _play.Session.IsRolling && (_play.Session.Stroke.CanPounce || _play.IsPouncing);
            if (!isPounceTime) return default;
            if (IsCatchTaught) return At(Vector2.zero);
            if (!IsPullTaught) return default;
            return At(PullFrom(_play.HasPounceTrack ? new Vector2((float)_play.PounceTrack[0].X, (float)_play.PounceTrack[0].Y) : ball));
        }

        // 나갈 쪽(컵)의 반대로 당긴다. 당기는 방향을 바꿨으면 그쪽으로 당긴다.
        private Vector2 PullFrom(Vector2 ball)
        {
            return (_play.IsPullForward ? _cup - ball : ball - _cup).normalized * PullLength;
        }

        // 공보다 컵이 아래면 위로 당기게 된다. 그때도 방의 아래 끝에서 끝난다.
        private PullGuide At(Vector2 pull)
        {
            return new PullGuide(new Vector2(_bounds.center.x + SideRoom, _bounds.yMin - BelowRoom - Mathf.Max(0f, pull.y)), pull);
        }
    }
}
