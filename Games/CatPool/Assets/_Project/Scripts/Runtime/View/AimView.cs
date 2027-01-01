using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 겨눔선. 치는 고양이는 CueCat 이 그린다. 선은 ShotPreview 가 준 점만 잇는다: 흰 공의 길, 유령 공, 갈라지는 두 짧은 선.
    /// 짧은 선이 앉은 고양이에 닿으면 화살촉 대신 닿는 데에 가위표가 선다. 색은 어느 편의 것도 아니다: 구멍의 테나 찜 고리와 한 덩어리로 보이지 않는다. 흰 공이 구멍으로 곧장 가면 선이 구멍에서 끝난다.
    /// </summary>
    internal sealed class AimView
    {
        private const float CueWidth = 0.009f;
        private const float ObjectWidth = 0.016f;
        private const float ArrowSize = 0.045f;
        private const float BarSize = 0.085f;

        private readonly MatchSetup _setup;
        private readonly SpriteRenderer _cueLine;
        private readonly SpriteRenderer _cueAfter;
        private readonly SpriteRenderer _objectLine;
        private readonly SpriteRenderer _objectArrow;
        private readonly SpriteRenderer _ghost;
        private readonly SpriteRenderer _bar;

        public AimView(SpritePen pen, PoolShapesAsset shapes, MatchSetup setup)
        {
            _setup = setup;
            _cueLine = pen.Add("CueLine", shapes.Square, ViewOrder.Line, PoolPalette.Line);
            _cueAfter = pen.Add("CueAfter", shapes.Square, ViewOrder.Line, PoolPalette.Line);
            _objectLine = pen.Add("ObjectLine", shapes.Square, ViewOrder.Line, PoolPalette.Line);
            _objectArrow = pen.Add("ObjectArrow", shapes.Chevron, ViewOrder.Arrow, PoolPalette.Line);
            _ghost = pen.Add("Ghost", shapes.GhostRing, ViewOrder.Ghost, PoolPalette.Line);
            _bar = pen.Add("Bar", shapes.Cross, ViewOrder.Bar, PoolPalette.Chalk);
        }

        public void Draw(MatchPlay play)
        {
            ShotPreview preview = play.Preview;
            bool isShown = play.HasLine;
            bool isBall = isShown && preview.Hit == ShotEventKind.Ball;
            SpritePen.Show(_cueLine, isShown);
            SpritePen.Show(_cueAfter, isShown && preview.Hit != ShotEventKind.Pocketed);
            SpritePen.Show(_ghost, isShown);
            SpritePen.Show(_objectLine, isBall);
            bool isBarred = isShown && TryBar(play, preview);
            SpritePen.Show(_bar, isBarred);
            SpritePen.Show(_objectArrow, isBall && !isBarred);
            if (!isShown) return;

            Color color = play.Stage == PlayStage.Aim ? PoolPalette.Line : PoolPalette.Of(MatchPlay.Rival);
            BallSet balls = play.Match.Balls;
            var cue = new Vector2((float)balls.X(BallSet.Cue), (float)balls.Y(BallSet.Cue));
            var ghost = new Vector2((float)preview.GhostX, (float)preview.GhostY);
            const float AfterAlpha = 0.6f;
            SpritePen.Stretch(_cueLine, cue, ghost, CueWidth);
            SpritePen.Stretch(_cueAfter, ghost, new Vector2((float)preview.CueEndX, (float)preview.CueEndY), CueWidth);
            SpritePen.Put(_ghost, ghost, (float)_setup.Tuning.BallRadius * 2f);
            SpritePen.Tint(_cueLine, color, 1f);
            SpritePen.Tint(_cueAfter, color, AfterAlpha);
            SpritePen.Tint(_ghost, color, 1f);
            if (!isBall) return;
            var from = new Vector2((float)balls.X(preview.HitIndex), (float)balls.Y(preview.HitIndex));
            var to = new Vector2((float)preview.ObjectEndX, (float)preview.ObjectEndY);
            Vector2 way = to - from;

            // 공의 앞머리가 가는 길을 그린다. 한가운데에서 그리면 얇게 맞을 때의 짧은 선이 공에 가려 안 보인다.
            Vector2 front = way.normalized * (float)_setup.Tuning.BallRadius;
            SpritePen.Stretch(_objectLine, from + front, to + front, ObjectWidth);
            SpritePen.Tint(_objectLine, color, 1f);
            SpritePen.Put(_objectArrow, to + front, ArrowSize);
            SpritePen.Turn(_objectArrow, way);
            SpritePen.Tint(_objectArrow, color, 1f);
        }

        // 흰 공이, 또는 맞은 공의 짧은 선이 앉은 고양이의 배에 닿으면 닿은 데에 가위표를 놓는다
        private bool TryBar(MatchPlay play, ShotPreview preview)
        {
            const float Touching = 1e-3f;
            if (preview.Hit != ShotEventKind.Cat && preview.Hit != ShotEventKind.Ball) return false;
            Vector2 ball = preview.Hit == ShotEventKind.Cat
                ? new Vector2((float)preview.GhostX, (float)preview.GhostY)
                : new Vector2((float)preview.ObjectEndX, (float)preview.ObjectEndY);
            var belly = (float)_setup.Tuning.CatRadius;
            for (int side = 0; side < PoolMatch.Sides; side++)
            {
                ref readonly Pocket hole = ref _setup.Table.PocketAt(play.Match.SeatOf(side));
                var middle = new Vector2((float)hole.X, (float)hole.Y);
                Vector2 away = ball - middle;
                if (away.magnitude > belly + (float)_setup.Tuning.BallRadius + Touching) continue;
                SpritePen.Put(_bar, middle + away.normalized * belly, BarSize);
                return true;
            }

            return false;
        }
    }
}
