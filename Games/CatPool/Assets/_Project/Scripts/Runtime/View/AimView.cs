using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 겨눔선과 흰 공 뒤에 선 앞다리. 고양이가 옆으로 돌아 섰으면 팔꿈치에서 꺾어, 발은 늘 치는 쪽을 가리킨다.
    /// 선은 ShotPreview 가 준 점만 잇는다: 흰 공의 길, 유령 공, 갈라지는 두 짧은 선.
    /// 짧은 선이 앉은 고양이에 닿으면 화살촉 대신 그 편의 색으로 가로막는 빗장이 선다. 흰 공이 구멍으로 곧장 가면 선이 구멍에서 끝난다.
    /// </summary>
    internal sealed class AimView
    {
        private const float CueWidth = 0.009f;
        private const float ObjectWidth = 0.016f;
        private const float ArrowSize = 0.045f;
        private const float LegUnit = 0.24f;
        private const float CuffWidth = 0.03f;
        private const float CuffLength = 0.06f;
        private const float BarWidth = 0.024f;
        private const float BarLength = 0.1f;

        private readonly MatchSetup _setup;
        private readonly SpriteRenderer _cueLine;
        private readonly SpriteRenderer _cueAfter;
        private readonly SpriteRenderer _objectLine;
        private readonly SpriteRenderer _objectArrow;
        private readonly SpriteRenderer _ghost;
        private readonly SpriteRenderer _leg;
        private readonly SpriteRenderer _upper;
        private readonly SpriteRenderer _cuff;
        private readonly SpriteRenderer _bar;
        private readonly CatLooksAsset.Look _mine;
        private readonly CatLooksAsset.Look _rival;

        public AimView(SpritePen pen, PoolShapesAsset shapes, MatchSetup setup, CatLooksAsset.Look mine, CatLooksAsset.Look rival)
        {
            _setup = setup;
            _mine = mine;
            _rival = rival;
            _cueLine = pen.Add("CueLine", shapes.Square, ViewOrder.Line, PoolPalette.Line);
            _cueAfter = pen.Add("CueAfter", shapes.Square, ViewOrder.Line, PoolPalette.Line);
            _objectLine = pen.Add("ObjectLine", shapes.Square, ViewOrder.Line, PoolPalette.Line);
            _objectArrow = pen.Add("ObjectArrow", shapes.Chevron, ViewOrder.Arrow, PoolPalette.Line);
            _ghost = pen.Add("Ghost", shapes.GhostRing, ViewOrder.Ghost, PoolPalette.Line);
            _leg = pen.AddPanel("CueLeg", mine.Leg, ViewOrder.CueLeg, mine.Tint);
            _upper = pen.AddPanel("CueUpperLeg", mine.Leg, ViewOrder.CueUpperLeg, mine.Tint);
            _cuff = pen.AddPanel("CueCuff", shapes.Arm, ViewOrder.CueCuff, PoolPalette.Of(MatchPlay.Me));
            _bar = pen.AddPanel("Bar", shapes.Arm, ViewOrder.Arrow, Color.white);
        }

        /// <param name="isPulling">띠를 당기고 있다.</param>
        /// <param name="stance">치러 나온 고양이의 앞다리.</param>
        /// <param name="isCatThere">고양이가 흰 공 뒤에 닿았다. 뛰어오는 동안 다리만 먼저 서 있지 않는다.</param>
        public void Draw(MatchPlay play, bool isPulling, in CueStance stance, bool isCatThere)
        {
            DrawLine(play);
            bool isRival = play.Turn == MatchPlay.Rival;
            bool isShown = isCatThere && (play.Stage == PlayStage.RivalAim || (play.Stage == PlayStage.Aim && isPulling));
            SpritePen.Show(_leg, isShown);
            SpritePen.Show(_cuff, isShown);
            bool isBent = isShown && stance.IsBent;
            SpritePen.Show(_upper, isBent);
            if (!isShown) return;

            float share = stance.Length / CueStance.FullLeg;
            Vector2 paw = stance.Paw;
            Vector2 elbow = stance.Elbow;
            SpritePen.PutLeg(_leg, stance.Tip, paw, (stance.Tip - elbow).magnitude, LegUnit * share);
            CatLooksAsset.Look look = isRival ? _rival : _mine;
            if (_leg.sprite != look.Leg) _leg.sprite = look.Leg;
            _leg.color = look.Tint;

            // 같은 그림을 거꾸로 놓는다: 발은 몸 뒤에 숨고 다리만 어깨에서 팔꿈치까지 보인다
            if (isBent)
            {
                const float Overlap = 0.012f;
                Vector2 shoulder = stance.Body;
                Vector2 toBody = (shoulder - elbow).normalized;
                if (_upper.sprite != look.Leg) _upper.sprite = look.Leg;
                _upper.color = look.Tint;
                SpritePen.PutLeg(_upper, shoulder, toBody, (shoulder - elbow).magnitude + Overlap, LegUnit * share);
            }

            // 다리 끝의 띠가 누구의 앞발인지 말한다
            SpritePen.Resize(_cuff, elbow + paw * (CuffWidth * 0.5f), new Vector2(CuffWidth, CuffLength * share), CuffWidth);
            SpritePen.Turn(_cuff, paw);
            _cuff.color = PoolPalette.Of(isRival ? MatchPlay.Rival : MatchPlay.Me);
        }

        private void DrawLine(MatchPlay play)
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

        // 흰 공이, 또는 맞은 공의 짧은 선이 앉은 고양이의 배에 닿으면 닿은 데에 빗장을 놓는다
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
                SpritePen.Resize(_bar, middle + away.normalized * (belly + BarWidth * 0.5f), new Vector2(BarWidth, BarLength), BarWidth);
                SpritePen.Turn(_bar, away);
                _bar.color = PoolPalette.Of(side);
                return true;
            }

            return false;
        }
    }
}
