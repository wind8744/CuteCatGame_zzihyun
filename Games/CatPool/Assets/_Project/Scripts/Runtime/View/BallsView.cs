using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 공과 그 위의 표시 (허브 §6.4). 앞발이 떨어뜨릴 공 하나에만 먹선 있는 고리가 붙는다. 닿지만 이번은 아닌 공에는 아무것도 없다: 호가 이미 말한다.
    /// 흰 공이 떨어질 때는 고리 대신 끊긴 테다: 점수가 아니다. 바로 넣어 번 한 번 더까지 잃을 때만 붉어지고 가위표가 선다. 돌아오는 흰 공은 삼킨 구멍에서 시작 점까지 굴러온다.
    /// </summary>
    internal sealed class BallsView
    {
        private const float DropRing = 1.5f;
        private const float CueDropRing = 1.45f;
        private const float LossCross = 0.075f;
        private const float FallSeconds = 0.22f;
        private const float ReturnSeconds = 0.55f;
        private const int Falls = 6;

        private readonly TableArtAsset _art;
        private readonly SpriteRenderer[] _balls;
        private readonly SpriteRenderer[] _shadows;
        private readonly SpriteRenderer[] _drops;
        private readonly SpriteRenderer _cueDrop;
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

        public BallsView(SpritePen pen, PoolShapesAsset shapes, TableArtAsset art, MatchSetup setup)
        {
            const float ShadowAlpha = 0.25f;
            _art = art;
            Color shadow = PoolPalette.Ink;
            shadow.a = ShadowAlpha;
            _size = (float)setup.Tuning.BallRadius * 2f;
            _shadows = pen.AddMany("BallShadow", shapes.Disc, ViewOrder.BallShadow, shadow, setup.BallCount);
            _balls = pen.AddMany("Ball", art.Ball(BallSet.Cue), ViewOrder.Ball, Color.white, setup.BallCount);
            for (int i = 0; i < _balls.Length; i++) _balls[i].sprite = art.Ball(i);
            _drops = pen.AddMany("DropRing", shapes.RingInk, ViewOrder.DropRing, Color.white, PoolMatch.Sides);
            for (int side = 0; side < PoolMatch.Sides; side++) _drops[side].color = PoolPalette.Of(side);
            _cueDrop = pen.Add("CueDropRing", shapes.DashRing, ViewOrder.DropRing, PoolPalette.Loss);
            _lossCross = pen.Add("LossCross", shapes.Cross, ViewOrder.Loss, PoolPalette.Loss);
            _spot = pen.Add("CueSpot", shapes.DashRing, ViewOrder.DropRing, PoolPalette.Cue);
            _falls = pen.AddMany("Fall", art.Ball(BallSet.Cue), ViewOrder.Falling, Color.white, Falls);
        }

        /// <summary>공 하나가 그 구멍으로 떨어진다.</summary>
        public void Drop(int ball, Vector2 from, Vector2 hole)
        {
            int i = _nextFall;
            _nextFall = (_nextFall + 1) % Falls;
            _falls[i].sprite = _art.Ball(ball);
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
                if (!isShown) continue;
                play.BallAt(ball, out double x, out double y);
                var place = new Vector2((float)x, (float)y);
                if (ball == BallSet.Cue) place = DrawReturn(place);
                SpritePen.Put(_balls[ball], place, _size);
                SpritePen.Put(_shadows[ball], place + new Vector2(0.006f, -0.01f), _size);
            }

            DrawRing(play, MatchPlay.Me, mine, mine == theirs, pulse);
            DrawRing(play, MatchPlay.Rival, theirs, false, pulse);
            DrawCueDrop(play, mine == BallSet.Cue || theirs == BallSet.Cue, pulse);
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

        private void DrawCueDrop(MatchPlay play, bool isDropped, float pulse)
        {
            bool isShown = isDropped && play.IsBallShown(BallSet.Cue) && _return >= 1f;
            SpritePen.Show(_cueDrop, isShown);
            SpritePen.Show(_lossCross, isShown && play.IsAgainAtStake);
            if (!isShown) return;
            play.BallAt(BallSet.Cue, out double x, out double y);
            var place = new Vector2((float)x, (float)y);
            SpritePen.Put(_cueDrop, place, _size * (CueDropRing + 0.1f * pulse));
            _cueDrop.color = play.IsAgainAtStake ? PoolPalette.Loss : PoolPalette.Cue;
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

            // 테를 스치며 돌아 떨어진다
            const float Skirt = 0.014f;
            const float Turns = 300f;
            Vector2 way = _fallTo[i] - _fallFrom[i];
            Vector2 aside = Vector2.Perpendicular(way.normalized) * (Skirt * Mathf.Sin(share * Mathf.PI));
            SpritePen.Put(_falls[i], Vector2.Lerp(_fallFrom[i], _fallTo[i], share) + aside, _size * (1f - share * share));
            _falls[i].transform.localRotation = Quaternion.Euler(0f, 0f, share * Turns);
        }
    }
}
