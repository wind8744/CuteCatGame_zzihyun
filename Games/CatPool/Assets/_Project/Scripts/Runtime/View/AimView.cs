using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 겨눔선, 흰 공 뒤에 선 앞발, 상대의 눈길. 선은 ShotPreview 가 준 점만 잇는다: 흰 공의 길, 유령 공, 갈라지는 두 짧은 선.
    /// 눈길은 다음에 칠 공과 넣을 구멍을 가리키는 떠 있는 세모다.
    /// </summary>
    internal sealed class AimView
    {
        private const float CueWidth = 0.009f;
        private const float ObjectWidth = 0.016f;
        private const float ArrowSize = 0.045f;
        private const float CuePawGap = 0.075f;
        private const float CuePawPull = 0.11f;
        private const float CuePawSize = 0.095f;
        private const float LookSize = 0.075f;
        private const float LookGap = 0.085f;

        private readonly MatchSetup _setup;
        private readonly SpriteRenderer _cueLine;
        private readonly SpriteRenderer _cueAfter;
        private readonly SpriteRenderer _objectLine;
        private readonly SpriteRenderer _objectArrow;
        private readonly SpriteRenderer _ghost;
        private readonly SpriteRenderer _cuePaw;
        private readonly SpriteRenderer _lookBall;
        private readonly SpriteRenderer _lookHole;
        private readonly Color _myPaw;
        private readonly Color _rivalPaw;

        public AimView(SpritePen pen, PoolShapesAsset shapes, MatchSetup setup, Color myPaw, Color rivalPaw)
        {
            _setup = setup;
            _myPaw = myPaw;
            _rivalPaw = rivalPaw;
            _cueLine = pen.Add("CueLine", shapes.Square, ViewOrder.Line, PoolPalette.Line);
            _cueAfter = pen.Add("CueAfter", shapes.Square, ViewOrder.Line, PoolPalette.Line);
            _objectLine = pen.Add("ObjectLine", shapes.Square, ViewOrder.Line, PoolPalette.Line);
            _objectArrow = pen.Add("ObjectArrow", shapes.Chevron, ViewOrder.Arrow, PoolPalette.Line);
            _ghost = pen.Add("Ghost", shapes.Ring, ViewOrder.Ghost, PoolPalette.Line);
            _cuePaw = pen.Add("CuePaw", shapes.Paw, ViewOrder.CuePaw, myPaw);
            _lookBall = pen.Add("LookBall", shapes.MarkOf(MatchPlay.Rival), ViewOrder.Look, PoolPalette.Of(MatchPlay.Rival));
            _lookHole = pen.Add("LookHole", shapes.MarkOf(MatchPlay.Rival), ViewOrder.Look, PoolPalette.Of(MatchPlay.Rival));
        }

        /// <param name="power">지금 당긴 세기 0–1.</param>
        /// <param name="isPulling">띠를 당기고 있다.</param>
        public void Draw(MatchPlay play, float power, bool isPulling, float pulse)
        {
            DrawLine(play);
            bool isRival = play.Stage == PlayStage.RivalAim;
            SpritePen.Show(_cuePaw, isRival || (play.Stage == PlayStage.Aim && isPulling));
            if (_cuePaw.gameObject.activeSelf)
            {
                const float RivalPull = 0.5f;
                BallSet balls = play.Match.Balls;
                var cue = new Vector2((float)balls.X(BallSet.Cue), (float)balls.Y(BallSet.Cue));
                var toward = new Vector2((float)play.AimX, (float)play.AimY);
                SpritePen.Put(_cuePaw, cue - toward * (CuePawGap + CuePawPull * (isRival ? RivalPull : power)), CuePawSize);
                SpritePen.Turn(_cuePaw, toward);
                _cuePaw.color = isRival ? _rivalPaw : _myPaw;
            }

            DrawLook(play, pulse);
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
            SpritePen.Show(_objectArrow, isBall);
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
            SpritePen.Put(_objectArrow, to + front, ArrowSize);
            SpritePen.Turn(_objectArrow, way);
            SpritePen.Tint(_objectLine, color, 1f);
            SpritePen.Tint(_objectArrow, color, 1f);
        }

        // 세모의 끝이 가리키는 데가 눈길이다: 공은 위에서, 구멍은 당구대 안쪽에서 가리킨다
        private void DrawLook(MatchPlay play, float pulse)
        {
            const float Upright = 90f;
            bool isKnown = play.TryGetLook(out int ball, out int pocket);
            SpritePen.Show(_lookBall, isKnown && ball != BallSet.None);
            SpritePen.Show(_lookHole, isKnown && pocket != BallSet.None);
            if (!isKnown || ball == BallSet.None) return;
            float gap = LookGap + 0.012f * pulse;
            BallSet balls = play.Match.Balls;
            var place = new Vector2((float)balls.X(ball), (float)balls.Y(ball));
            SpritePen.Put(_lookBall, place + Vector2.up * gap, LookSize);
            SpritePen.Turn(_lookBall, Vector2.down, -Upright);
            if (pocket == BallSet.None) return;
            ref readonly Pocket hole = ref _setup.Table.PocketAt(pocket);
            var at = new Vector2((float)hole.X, (float)hole.Y);
            Vector2 inward = (place - at).normalized;
            SpritePen.Put(_lookHole, at + inward * (gap + 0.03f), LookSize);
            SpritePen.Turn(_lookHole, -inward, -Upright);
        }
    }
}
