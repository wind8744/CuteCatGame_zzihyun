using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 공과 그 위의 표시 (허브 §6.4). 앞발이 떨어뜨릴 공 하나에만 먹선 있는 고리가 붙고, 닿지만 이번은 아닌 공에는 옅은 점만 찍힌다.
    /// 흰 공이 떨어질 때는 고리 대신 가위표다: 점수가 아니라 차례를 잃는다. 돌아오는 흰 공은 삼킨 구멍에서 시작 점까지 굴러온다.
    /// </summary>
    internal sealed class BallsView
    {
        private const float ReachDot = 0.026f;
        private const float ReachAlpha = 0.55f;
        private const float DropRing = 1.5f;
        private const float LossRing = 1.45f;
        private const float LossCross = 0.075f;
        private const float FallSeconds = 0.22f;
        private const float ReturnSeconds = 0.55f;
        private const int Falls = 6;

        private readonly SpriteRenderer[] _balls;
        private readonly SpriteRenderer[] _shadows;
        private readonly SpriteRenderer[] _dots;
        private readonly SpriteRenderer[] _drops;
        private readonly SpriteRenderer _lossRing;
        private readonly SpriteRenderer _lossCross;
        private readonly SpriteRenderer _spot;
        private readonly SpriteRenderer[] _falls;
        private readonly Vector2[] _fallFrom = new Vector2[Falls];
        private readonly Vector2[] _fallTo = new Vector2[Falls];
        private readonly float[] _fallTime = new float[Falls];
        private readonly float _size;
        private int _nextFall;
        private Vector2 _cueHole;
        private float _return = 1f;

        public BallsView(SpritePen pen, PoolShapesAsset shapes, MatchSetup setup)
        {
            const float ShadowAlpha = 0.25f;
            Color shadow = PoolPalette.Ink;
            shadow.a = ShadowAlpha;
            _size = (float)setup.Tuning.BallRadius * 2f;
            _shadows = pen.AddMany("BallShadow", shapes.Disc, ViewOrder.BallShadow, shadow, setup.BallCount);
            _balls = pen.AddMany("Ball", shapes.Ball, ViewOrder.Ball, Color.white, setup.BallCount);
            for (int i = 0; i < _balls.Length; i++) _balls[i].color = PoolPalette.Ball(i);
            _dots = pen.AddMany("ReachDot", shapes.Disc, ViewOrder.BallMark, PoolPalette.Ink, setup.BallCount);
            _drops = pen.AddMany("DropRing", shapes.RingInk, ViewOrder.DropRing, Color.white, PoolMatch.Sides);
            for (int side = 0; side < PoolMatch.Sides; side++) _drops[side].color = PoolPalette.Of(side);
            _lossRing = pen.Add("LossRing", shapes.DashRing, ViewOrder.DropRing, PoolPalette.Loss);
            _lossCross = pen.Add("LossCross", shapes.Cross, ViewOrder.Loss, PoolPalette.Loss);
            _spot = pen.Add("CueSpot", shapes.DashRing, ViewOrder.DropRing, PoolPalette.Cue);
            _falls = pen.AddMany("Fall", shapes.Ball, ViewOrder.Falling, Color.white, Falls);
        }

        /// <summary>공 하나가 그 구멍으로 떨어진다.</summary>
        public void Drop(int ball, Vector2 from, Vector2 hole)
        {
            int i = _nextFall;
            _nextFall = (_nextFall + 1) % Falls;
            _falls[i].color = PoolPalette.Ball(ball);
            _fallFrom[i] = from;
            _fallTo[i] = hole;
            _fallTime[i] = 0f;
            SpritePen.Show(_falls[i], true);
            if (ball == BallSet.Cue) _cueHole = hole;
        }

        /// <summary>잃은 흰 공이 삼킨 구멍에서 나와 시작 점으로 간다. 규칙의 공은 이미 거기 있다.</summary>
        public void ReturnCue()
        {
            _return = 0f;
        }

        public void Draw(MatchPlay play, float pulse, float seconds)
        {
            int mine = play.DropOf(MatchPlay.Me);
            int theirs = play.DropOf(MatchPlay.Rival);

            // 겨눔선이 나오면 흰 공은 제자리에 있어야 한다
            _return = play.HasLine || play.Stage == PlayStage.Roll ? 1f : Mathf.Min(1f, _return + seconds / ReturnSeconds);
            for (int ball = 0; ball < _balls.Length; ball++)
            {
                bool isShown = play.IsBallShown(ball);
                SpritePen.Show(_balls[ball], isShown);
                SpritePen.Show(_shadows[ball], isShown);
                bool isDrop = ball == mine || ball == theirs;
                bool isDot = isShown && !isDrop && (play.IsInReach(MatchPlay.Me, ball) || play.IsInReach(MatchPlay.Rival, ball));
                SpritePen.Show(_dots[ball], isDot);
                if (!isShown) continue;
                play.BallAt(ball, out double x, out double y);
                var place = new Vector2((float)x, (float)y);
                if (isDot) SpritePen.Put(_dots[ball], place, ReachDot);
                if (isDot) SpritePen.Fade(_dots[ball], ReachAlpha);
                if (ball == BallSet.Cue) place = DrawReturn(place);
                SpritePen.Put(_balls[ball], place, _size);
                SpritePen.Put(_shadows[ball], place + new Vector2(0.006f, -0.01f), _size);
            }

            DrawRing(play, MatchPlay.Me, mine, mine == theirs, pulse);
            DrawRing(play, MatchPlay.Rival, theirs, false, pulse);
            DrawLoss(play, mine == BallSet.Cue || theirs == BallSet.Cue, pulse);
            for (int i = 0; i < Falls; i++) DrawFall(i, seconds);
        }

        private void DrawRing(MatchPlay play, int side, int ball, bool isShared, float pulse)
        {
            const float SharedMore = 1.3f;
            bool isShown = ball > BallSet.Cue && play.IsBallShown(ball);
            SpritePen.Show(_drops[side], isShown);
            if (!isShown) return;
            play.BallAt(ball, out double x, out double y);
            SpritePen.Put(_drops[side], new Vector2((float)x, (float)y), _size * (DropRing + 0.1f * pulse) * (isShared ? SharedMore : 1f));
        }

        private void DrawLoss(MatchPlay play, bool isLost, float pulse)
        {
            bool isShown = isLost && play.IsBallShown(BallSet.Cue) && _return >= 1f;
            SpritePen.Show(_lossRing, isShown);
            SpritePen.Show(_lossCross, isShown);
            if (!isShown) return;
            play.BallAt(BallSet.Cue, out double x, out double y);
            var place = new Vector2((float)x, (float)y);
            SpritePen.Put(_lossRing, place, _size * (LossRing + 0.1f * pulse));
            SpritePen.Put(_lossCross, place, LossCross);
        }

        // 시작 점에 빈자리를 보이고, 흰 공이 구멍에서 거기까지 간다
        private Vector2 DrawReturn(Vector2 spot)
        {
            const float SpotSize = 1.15f;
            bool isComing = _return < 1f;
            SpritePen.Show(_spot, isComing);
            if (!isComing) return spot;
            SpritePen.Put(_spot, spot, _size * SpotSize);
            return Vector2.Lerp(_cueHole, spot, Mathf.SmoothStep(0f, 1f, _return));
        }

        private void DrawFall(int i, float seconds)
        {
            if (!_falls[i].gameObject.activeSelf) return;
            _fallTime[i] += seconds;
            float share = _fallTime[i] / FallSeconds;
            if (share >= 1f)
            {
                SpritePen.Show(_falls[i], false);
                return;
            }

            SpritePen.Put(_falls[i], Vector2.Lerp(_fallFrom[i], _fallTo[i], share), _size * (1f - share * share));
        }
    }
}
