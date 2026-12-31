using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>공과 그 위의 편 표시. 앞발이 닿는 공에는 작은 표시, 지금 이대로면 떨어질 공에는 큰 표시와 둘레의 고리가 붙는다 (허브 §6.4).</summary>
    internal sealed class BallsView
    {
        private const float SmallMark = 0.03f;
        private const float BigMark = 0.054f;
        private const float DropRing = 1.42f;
        private const float FallSeconds = 0.22f;
        private const int Falls = 6;

        private readonly SpriteRenderer[] _balls;
        private readonly SpriteRenderer[] _shadows;
        private readonly SpriteRenderer[][] _marks = new SpriteRenderer[PoolMatch.Sides][];
        private readonly SpriteRenderer[] _drops;
        private readonly SpriteRenderer[] _falls;
        private readonly Vector2[] _fallFrom = new Vector2[Falls];
        private readonly Vector2[] _fallTo = new Vector2[Falls];
        private readonly float[] _fallTime = new float[Falls];
        private readonly float _size;
        private int _nextFall;

        public BallsView(SpritePen pen, PoolShapesAsset shapes, MatchSetup setup)
        {
            const float ShadowAlpha = 0.25f;
            Color shadow = PoolPalette.Ink;
            shadow.a = ShadowAlpha;
            _size = (float)setup.Tuning.BallRadius * 2f;
            _shadows = pen.AddMany("BallShadow", shapes.Disc, ViewOrder.BallShadow, shadow, setup.BallCount);
            _balls = pen.AddMany("Ball", shapes.Ball, ViewOrder.Ball, Color.white, setup.BallCount);
            for (int i = 0; i < _balls.Length; i++) _balls[i].color = PoolPalette.Ball(i);
            for (int side = 0; side < PoolMatch.Sides; side++)
            {
                _marks[side] = pen.AddMany("BallMark" + side + "_", shapes.MarkOf(side), ViewOrder.BallMark, PoolPalette.Of(side), setup.BallCount);
            }

            _drops = pen.AddMany("DropRing", shapes.Ring, ViewOrder.DropRing, Color.white, PoolMatch.Sides);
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
        }

        public void Draw(MatchPlay play, float pulse, float seconds)
        {
            int mine = play.DropOf(MatchPlay.Me);
            int theirs = play.DropOf(MatchPlay.Rival);
            for (int ball = 0; ball < _balls.Length; ball++)
            {
                bool isShown = play.IsBallShown(ball);
                SpritePen.Show(_balls[ball], isShown);
                SpritePen.Show(_shadows[ball], isShown);
                bool isMine = isShown && play.IsInReach(MatchPlay.Me, ball);
                bool isTheirs = isShown && play.IsInReach(MatchPlay.Rival, ball);
                SpritePen.Show(_marks[MatchPlay.Me][ball], isMine);
                SpritePen.Show(_marks[MatchPlay.Rival][ball], isTheirs);
                if (!isShown) continue;
                play.BallAt(ball, out double x, out double y);
                var place = new Vector2((float)x, (float)y);
                SpritePen.Put(_balls[ball], place, _size);
                SpritePen.Put(_shadows[ball], place + new Vector2(0.006f, -0.01f), _size);

                // 두 편이 다 닿는 공은 표시를 나란히 놓는다
                const float Apart = 0.024f;
                float aside = isMine && isTheirs ? Apart : 0f;
                if (isMine) SpritePen.Put(_marks[MatchPlay.Me][ball], place + Vector2.left * aside, ball == mine ? BigMark : SmallMark);
                if (isTheirs) SpritePen.Put(_marks[MatchPlay.Rival][ball], place + Vector2.right * aside, ball == theirs ? BigMark : SmallMark);
            }

            DrawRing(play, MatchPlay.Me, mine, mine == theirs, pulse);
            DrawRing(play, MatchPlay.Rival, theirs, false, pulse);
            for (int i = 0; i < Falls; i++) DrawFall(i, seconds);
        }

        private void DrawRing(MatchPlay play, int side, int ball, bool isShared, float pulse)
        {
            bool isShown = ball != BallSet.None && play.IsBallShown(ball);
            SpritePen.Show(_drops[side], isShown);
            if (!isShown) return;
            play.BallAt(ball, out double x, out double y);
            float size = _size * (DropRing + 0.12f * pulse) * (isShared ? 1.25f : 1f);
            SpritePen.Put(_drops[side], new Vector2((float)x, (float)y), size);
            _drops[side].color = PoolPalette.Of(side);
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
